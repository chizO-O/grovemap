<?php
namespace App\Services;
use App\Models\OnlinePaymentAttempt;
use App\Models\PaymentAccount;
use App\Models\PaymentAuditLog;
use App\Models\User;
use App\Services\Xendit\XenditCallback;
use App\Services\Xendit\XenditClient;
use Illuminate\Support\Arr;
use Illuminate\Support\Facades\DB;
use Illuminate\Support\Facades\Log;
use Illuminate\Support\Str;
use Illuminate\Validation\ValidationException;
use RuntimeException;
use Throwable;

/**
 * Online payment flow (Xendit Invoice):
 *   1. startCheckout()          buyer clicks Pay -> we create a pending attempt + a Xendit invoice (hosted payment page).
 *   2. (buyer pays on Xendit's page: GCash / Maya / card ...)
 *   3. confirmFromCallback()    Xendit calls our webhook -> we re-check the invoice with Xendit's API, then post the
 *                               payment through AccountLedger (earliest unpaid installment first, with audit log).
 * The redirect back to our site NEVER credits anything; only the verified callback does.
 * Table columns are gateway-neutral: checkout_session_id stores the Xendit invoice id, gateway_payment_id the payment id.
 */
class OnlinePayments {
 public function __construct(private AccountLedger $ledger,private XenditClient $gateway) {}

 public function startCheckout(PaymentAccount $account,User $buyerUser,string $amount):OnlinePaymentAttempt {
  $cents=Money::cents($amount);
  $outstanding=$this->ledger->snapshot($account)['outstanding_cents'];
  $min=(int)config('xendit.min_amount_cents');
  if($cents<$min)throw ValidationException::withMessages(['amount'=>'Online payments must be at least '.Money::peso($min).($outstanding<$min?'. Your remaining balance is below that, so please settle it at the office.':'.')]);
  if($cents>$outstanding)throw ValidationException::withMessages(['amount'=>'Amount cannot exceed your outstanding balance of '.Money::peso($outstanding).'.']);

  // Double-click / refresh protection: reuse a recent, still-open payment page for the same amount.
  $recent=OnlinePaymentAttempt::where('payment_account_id',$account->id)->where('initiated_by',$buyerUser->id)
   ->where('status','pending')->where('amount',Money::decimal($cents))->whereNotNull('checkout_url')
   ->where('created_at','>=',now()->subMinutes((int)config('xendit.reuse_minutes')))->latest('id')->first();
  if($recent)return $recent;

  $attempt=OnlinePaymentAttempt::create(['payment_account_id'=>$account->id,'initiated_by'=>$buyerUser->id,
   'reference_number'=>'GM-'.strtoupper(Str::random(14)),'amount'=>Money::decimal($cents),'status'=>'pending','idempotency_key'=>(string)Str::uuid()]);

  $buyer=$account->buyer;
  $payload=[
   'external_id'=>$attempt->reference_number,                       // comes back in the callback
   'amount'=>round($cents/100,2),                                   // JSON number in pesos (serialisation only; the ledger stays in cents)
   'currency'=>config('xendit.currency'),
   'description'=>'Installment payment - '.$account->account_code.' (Block '.$account->block_number.', Lot '.$account->lot_number.')',
   'invoice_duration'=>(int)config('xendit.invoice_duration'),
   'success_redirect_url'=>route('online-payments.result',['reference'=>$attempt->reference_number]),
   'failure_redirect_url'=>route('online-payments.result',['reference'=>$attempt->reference_number,'cancelled'=>1]),
  ];
  if($buyer?->email){$payload['payer_email']=$buyer->email;$payload['should_send_email']=true;}
  if(config('xendit.payment_methods'))$payload['payment_methods']=config('xendit.payment_methods');

  try{
   $invoice=$this->gateway->createInvoice($payload);
  }catch(Throwable $e){
   $attempt->update(['status'=>'failed','review_reason'=>Str::limit($e->getMessage(),500)]);
   throw $e;
  }
  $attempt->update(['checkout_session_id'=>$invoice['id'],'checkout_url'=>$invoice['invoice_url']]);
  return $attempt;
 }

 /** @return string posted | duplicate | needs_review | expired | ignored */
 public function confirmFromCallback(XenditCallback $callback):string {
  $attempt=null;
  if($callback->externalId)$attempt=OnlinePaymentAttempt::where('reference_number',$callback->externalId)->first();
  if(!$attempt)$attempt=OnlinePaymentAttempt::where('checkout_session_id',$callback->invoiceId)->first();
  if(!$attempt){Log::warning('Xendit callback for unknown invoice ignored.',['external_id'=>$callback->externalId,'invoice'=>$callback->invoiceId]);return 'ignored';}

  if($callback->isExpired()){
   // The payment page timed out unpaid. Nothing was charged; just close the attempt so it is not reused.
   return OnlinePaymentAttempt::where('id',$attempt->id)->where('status','pending')->update(['status'=>'expired'])?'expired':'duplicate';
  }
  if(!$callback->isPaid())return 'ignored';
  if(in_array($attempt->status,['paid','needs_review'],true))return 'duplicate';   // cheap early exit; re-checked under lock below

  // Xendit callbacks are only protected by a shared token, so ask Xendit itself before moving money.
  $facts=$callback;
  if(config('xendit.verify_with_api')){
   $facts=XenditCallback::fromInvoice($this->gateway->getInvoice($callback->invoiceId));
   if(!$facts || !$facts->isPaid())
    throw new RuntimeException('Xendit callback claimed PAID but the invoice is not paid according to Xendit ('.$callback->invoiceId.').');
  }

  return DB::transaction(function()use($attempt,$facts){
   // Row lock: two simultaneous deliveries of the same callback cannot both post.
   $attempt=OnlinePaymentAttempt::query()->lockForUpdate()->findOrFail($attempt->id);
   if(in_array($attempt->status,['paid','needs_review'],true))return 'duplicate';

   $paymentId=$facts->paymentId ?? $facts->invoiceId;
   if($facts->externalId!==null && $facts->externalId!==$attempt->reference_number)
    return $this->flag($attempt,'Invoice reference "'.$facts->externalId.'" does not match the checkout we created.',$paymentId);
   if($attempt->checkout_session_id && $attempt->checkout_session_id!==$facts->invoiceId)
    return $this->flag($attempt,'Invoice id in the callback does not match the one we created.',$paymentId);
   if($facts->currency!==null && strtoupper($facts->currency)!==strtoupper((string)config('xendit.currency')))
    return $this->flag($attempt,'Unexpected currency '.$facts->currency.'.',$paymentId);

   $expected=Money::cents($attempt->amount);$paid=$facts->paidAmountCents ?? $facts->amountCents;
   // An invoice amount is fixed when we create it, so "paid" normally equals it. Never accept less.
   if($paid!==null && $paid<$expected)
    return $this->flag($attempt,'Xendit reports '.Money::peso($paid).' paid but '.Money::peso($expected).' was expected.',$paymentId);

   $method=$this->methodLabel($facts->paymentChannel,$facts->paymentMethod);
   $account=PaymentAccount::findOrFail($attempt->payment_account_id);
   try{
    $payment=$this->ledger->record($account,[
     'paid_at'=>now()->toDateString(),'amount'=>$attempt->amount,'method'=>$method,'reference_number'=>$paymentId,
     'entry_type'=>'regular','idempotency_key'=>$attempt->idempotency_key,
     'notes'=>'Online payment via Xendit. Checkout ref '.$attempt->reference_number.'.',
     'source'=>'online','gateway_payment_id'=>$paymentId,
    ],$attempt->initiated_by);
   }catch(ValidationException $e){
    // Money was taken but the ledger refused it (e.g. balance already settled at the office meanwhile).
    // Never drop it silently: park it for staff review (refund or manual posting).
    return $this->flag($attempt,'Paid at gateway but could not be posted: '.implode(' ',Arr::flatten($e->errors())),$paymentId,$method);
   }

   $attempt->update(['status'=>'paid','payment_id'=>$payment->id,'gateway_payment_id'=>$paymentId,'method'=>$method,'paid_at'=>now()]);
   PaymentAuditLog::create(['payment_account_id'=>$account->id,'payment_id'=>$payment->id,'actor_id'=>$attempt->initiated_by,'action'=>'online_payment_confirmed',
    'details'=>['gateway'=>'xendit','gateway_payment_id'=>$paymentId,'invoice_id'=>$facts->invoiceId,'attempt_reference'=>$attempt->reference_number,'paid_cents'=>$paid,'credited_cents'=>$expected,'verified_with_api'=>(bool)config('xendit.verify_with_api')]]);
   return 'posted';
  },3);
 }

 private function flag(OnlinePaymentAttempt $attempt,string $reason,?string $gatewayPaymentId=null,?string $method=null):string {
  $attempt->update(['status'=>'needs_review','review_reason'=>Str::limit($reason,900),'gateway_payment_id'=>$gatewayPaymentId,'method'=>$method]);
  PaymentAuditLog::create(['payment_account_id'=>$attempt->payment_account_id,'payment_id'=>null,'actor_id'=>$attempt->initiated_by,'action'=>'online_payment_needs_review',
   'details'=>['attempt_reference'=>$attempt->reference_number,'gateway_payment_id'=>$gatewayPaymentId,'reason'=>$reason]]);
  Log::error('Online payment needs manual review.',['attempt'=>$attempt->reference_number,'reason'=>$reason]);
  return 'needs_review';
 }

 private function methodLabel(?string $channel,?string $method):string {
  $c=strtoupper((string)$channel);$m=strtoupper((string)$method);
  return match(true){
   $c==='GCASH'=>'GCash', in_array($c,['PAYMAYA','MAYA'],true)=>'Maya', $c==='GRABPAY'=>'GrabPay', $c==='SHOPEEPAY'=>'ShopeePay',
   $c==='QRPH' || $m==='QR_CODE'=>'QR Ph', $m==='CREDIT_CARD' || $c==='CARD'=>'Card',
   default=>'Online (Xendit)'};
 }
}
