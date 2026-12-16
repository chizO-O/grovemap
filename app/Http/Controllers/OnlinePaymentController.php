<?php
namespace App\Http\Controllers;
use App\Models\OnlinePaymentAttempt;
use App\Models\PaymentAccount;
use App\Services\AccountLedger;
use App\Services\Money;
use App\Services\OnlinePayments;
use App\Services\Xendit\XenditCallback;
use App\Services\Xendit\XenditCallbackToken;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\Log;
use Illuminate\Validation\ValidationException;
use RuntimeException;
use Throwable;

class OnlinePaymentController extends Controller {
 /** Buyers may only pay their own accounts. */
 private function ownAccount(Request $request,PaymentAccount $account):void {
  abort_unless($account->location->name==='Toril',404);
  abort_unless($account->buyer()->where('user_id',$request->user()->id)->exists(),403);
 }

 public function create(Request $request,PaymentAccount $account,AccountLedger $ledger){
  $this->ownAccount($request,$account);
  $account->load(['buyer','location','propertyProject','schedules.allocations.payment','payments']);
  $snapshot=$ledger->snapshot($account);
  abort_if($snapshot['outstanding_cents']<=0,404);
  // Suggest what is actually due: the overdue amount if any, otherwise the next unpaid installment.
  $nextRow=collect($snapshot['installments'])->first(fn($r)=>$r['due_cents']>0);
  $suggested=$snapshot['overdue_cents']>0?$snapshot['overdue_cents']:($nextRow['due_cents'] ?? $snapshot['outstanding_cents']);
  $suggested=max(min($suggested,$snapshot['outstanding_cents']),min((int)config('xendit.min_amount_cents'),$snapshot['outstanding_cents']));
  return view('online-payments.create',['account'=>$account,'snapshot'=>$snapshot,'suggested'=>Money::decimal($suggested),'suggestedCents'=>$suggested,'min'=>(int)config('xendit.min_amount_cents'),'nextDue'=>$nextRow['entry']->due_date ?? null]);
 }

 public function store(Request $request,PaymentAccount $account,OnlinePayments $online){
  $this->ownAccount($request,$account);
  $data=$request->validate(['amount'=>['required','regex:/^\d{1,13}(\.\d{1,2})?$/']],['amount.regex'=>'Enter a valid peso amount (up to 2 decimals).']);
  try{
   $attempt=$online->startCheckout($account,$request->user(),$data['amount']);
  }catch(ValidationException $e){
   throw $e;
  }catch(RuntimeException $e){
   Log::error('Could not start Xendit checkout.',['account'=>$account->id,'error'=>$e->getMessage()]);
   return back()->withInput()->withErrors(['amount'=>'We could not start the online payment right now. Please try again in a moment, or pay at the office.']);
  }
  return redirect()->away($attempt->checkout_url);
 }

 /** Where Xendit sends the buyer back. Informational only: crediting happens in webhook(). */
 public function result(Request $request,string $reference){
  $attempt=OnlinePaymentAttempt::with(['account.buyer','payment'])->where('reference_number',$reference)->firstOrFail();
  abort_unless($request->user()->hasRole('owner','admin','cashier') || $attempt->initiated_by===$request->user()->id,403);
  return view('online-payments.result',['attempt'=>$attempt,'cancelled'=>$request->boolean('cancelled')]);
 }

 /** Staff monitoring list; "needs review" rows are payments Xendit collected that the ledger could not post. */
 public function index(Request $request){
  $attempts=OnlinePaymentAttempt::with(['account.buyer','account.propertyProject','initiator'])->latest('id')->paginate(in_array((int)request('per_page'),[10,25,50],true)?(int)request('per_page'):10)->withQueryString();
  $review=OnlinePaymentAttempt::where('status','needs_review')->count();
  return view('online-payments.index',compact('attempts','review'));
 }

 /** Public endpoint called by Xendit. Authenticity = shared verification token + a re-check with Xendit's API (see OnlinePayments). */
 public function webhook(Request $request,OnlinePayments $online){
  if(!XenditCallbackToken::valid($request->header('x-callback-token'),(string)config('xendit.callback_token'))){
   Log::warning('Xendit webhook rejected: invalid callback token.',['ip'=>$request->ip()]);
   return response()->json(['error'=>'invalid callback token'],401);
  }
  $payload=json_decode($request->getContent(),true);
  $callback=is_array($payload)?XenditCallback::fromPayload($payload):null;
  // Anything that is not an invoice callback is acknowledged with 200 so Xendit does not keep retrying it.
  if(!$callback)return response()->json(['received'=>true,'handled'=>false]);
  try{
   $outcome=$online->confirmFromCallback($callback);
  }catch(Throwable $e){
   report($e);
   return response()->json(['error'=>'processing failed'],500); // non-2xx => Xendit retries later; the flow is idempotent
  }
  return response()->json(['received'=>true,'handled'=>true,'outcome'=>$outcome]);
 }
}
