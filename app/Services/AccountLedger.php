<?php
namespace App\Services;
use App\Models\Payment;
use App\Models\PaymentAccount;
use App\Models\PaymentAuditLog;
use App\Models\PaymentReversalRequest;
use Illuminate\Support\Facades\DB;
use Illuminate\Validation\ValidationException;

class AccountLedger {
 public function snapshot(PaymentAccount $account,?string $asOf=null):array {
  $account->loadMissing(['schedules.allocations.payment','payments']);
  $total=Money::cents($account->contract_amount);$paid=0;
  foreach($account->payments as $payment){if($payment->status==='posted')$paid+=Money::cents($payment->amount);}
  $dueSoon=null;$overdue=0;$overdueCount=0;$items=[];
  $today=$asOf??now()->toDateString();
  foreach($account->schedules as $entry){
   $settled=0;$late=false;
   foreach($entry->allocations as $allocation)if($allocation->payment && $allocation->payment->status==='posted'){$settled+=Money::cents($allocation->amount);if($allocation->payment->paid_at->gt($entry->due_date))$late=true;}
   $expected=Money::cents($entry->amount);$unpaid=max(0,$expected-$settled);
   if($unpaid>0 && $entry->due_date->toDateString()<$today){$overdue+=$unpaid;$overdueCount++;}
   if($unpaid>0 && ($dueSoon===null || $entry->due_date->toDateString()<$dueSoon))$dueSoon=$entry->due_date->toDateString();
   $items[]=['entry'=>$entry,'paid_cents'=>$settled,'due_cents'=>$unpaid,'paid_late'=>$unpaid===0 && $late,'state'=>$unpaid===0?($late?'Paid Overdue':'Paid'):($entry->due_date->toDateString()<$today?'Overdue':($settled>0?'Partially Paid':'Upcoming'))];
  }
  $outstanding=max(0,$total-$paid);
  return ['total_cents'=>$total,'paid_cents'=>$paid,'outstanding_cents'=>$outstanding,'progress'=>($total>0?round(100*$paid/$total,1):0),
   'status'=>$paid===0?'Unpaid':($outstanding===0?'Fully Paid':'Partially Paid'),
   'overdue'=>$overdue>0,'overdue_cents'=>$overdue,'overdue_count'=>$overdueCount,'next_due'=>$dueSoon,'installments'=>$items];
 }

 public function record(PaymentAccount $account,array $values,int $cashierId):Payment {
  try { return DB::transaction(function()use($account,$values,$cashierId){
   $account=PaymentAccount::query()->lockForUpdate()->findOrFail($account->id);
   $existing=Payment::where('idempotency_key',$values['idempotency_key'])->first();
   if($existing){
    if($existing->payment_account_id!==$account->id || Money::cents($existing->amount)!==Money::cents($values['amount']) || $existing->reference_number!==$values['reference_number'] || $existing->method!==$values['method'] || $existing->paid_at->toDateString()!==$values['paid_at'] || $existing->entry_type!==$values['entry_type'] || (int)$existing->replaces_payment_id!==(int)($values['replaces_payment_id']??0))throw ValidationException::withMessages(['idempotency_key'=>'This submission key was already used for a different transaction.']);
    return $existing;
   }
   if(!empty($values['replaces_payment_id'])){
    $original=Payment::where('payment_account_id',$account->id)->findOrFail($values['replaces_payment_id']);
    if($original->status!=='reversed'||$original->source==='online'||!$original->reversalRequests()->where('status','approved')->exists()||Payment::where('replaces_payment_id',$original->id)->exists())throw ValidationException::withMessages(['reference_number'=>'This receipt is not eligible for correction or has already been replaced.']);
    foreach(['paid_at','method','entry_type','notes'] as $field){$expected=$field==='paid_at'?$original->paid_at->toDateString():$original->{$field};if(($values[$field]??null)!==$expected)throw ValidationException::withMessages(['amount'=>'A correction may change only the amount and receipt number.']);}
   }
   $normalized=($values['source']??'manual')==='online'?null:ReceiptReference::normalize($values['reference_number']);
   if($normalized!==null && ($normalized==='' || Payment::where('normalized_or',$normalized)->exists()))throw ValidationException::withMessages(['reference_number'=>'This OR number is invalid or already recorded, including reversed payments.']);
   $paidCents=0;
   foreach(Payment::where('payment_account_id',$account->id)->where('status','posted')->get(['amount']) as $row)$paidCents+=Money::cents($row->amount);
   $amount=Money::cents($values['amount']);$remaining=Money::cents($account->contract_amount)-$paidCents;
   if($amount<=0)throw ValidationException::withMessages(['amount'=>'Payment amount must be greater than zero.']);
   if($amount>$remaining)throw ValidationException::withMessages(['amount'=>'The payment amount cannot exceed the outstanding balance of '.Money::peso(max(0,$remaining)).'.']);
   $payment=Payment::create([...$values,'payment_account_id'=>$account->id,'recorded_by'=>$cashierId,'status'=>'posted','normalized_or'=>$normalized,'posted_at'=>now()]);
   $payment->update(['transaction_number'=>'TXN-'.now()->format('Y').'-'.str_pad((string)$payment->id,6,'0',STR_PAD_LEFT)]);
   $unallocated=$amount;
   $schedules=$account->schedules()->orderBy('sequence')->get();
   foreach($schedules as $schedule){
    $already=0;
    foreach($schedule->allocations()->whereHas('payment',fn($query)=>$query->where('status','posted'))->get(['amount']) as $allocation)$already+=Money::cents($allocation->amount);
    $left=max(0,Money::cents($schedule->amount)-$already);
    $applied=min($unallocated,$left);
    if($applied>0){$payment->allocations()->create(['installment_schedule_id'=>$schedule->id,'amount'=>Money::decimal($applied)]);$unallocated-=$applied;}
    if($unallocated===0)break;
   }
   if($unallocated!==0)throw ValidationException::withMessages(['amount'=>'Payment allocation did not reconcile.']);
   PaymentAuditLog::create(['payment_account_id'=>$account->id,'payment_id'=>$payment->id,'actor_id'=>$cashierId,'action'=>'payment_recorded','details'=>['amount'=>$payment->amount,'entry_type'=>$payment->entry_type,'reference'=>$payment->reference_number,'replaces_payment_id'=>$payment->replaces_payment_id]]);
   return $payment;
  },3); } catch (\Illuminate\Database\QueryException $e) {
   if(in_array((string)$e->getCode(),['23000','23505'],true) && str_contains(strtolower($e->getMessage()),'normalized_or')) throw ValidationException::withMessages(['reference_number'=>'This OR number is already recorded, including reversed payments.']);
   throw $e;
  }
 }
 public function decideReversal(PaymentReversalRequest $request,int $ownerId,bool $approve,?string $notes=null):void {
  DB::transaction(function()use($request,$ownerId,$approve,$notes){
   PaymentAccount::query()->lockForUpdate()->findOrFail($request->payment->payment_account_id);
   $review=PaymentReversalRequest::query()->lockForUpdate()->findOrFail($request->id);
   if($review->status!=='pending')throw ValidationException::withMessages(['review'=>'This request has already been reviewed.']);
   $payment=Payment::query()->lockForUpdate()->findOrFail($review->payment_id);
   if($payment->status!=='posted')throw ValidationException::withMessages(['review'=>'Payment is no longer posted.']);
   $review->update(['status'=>$approve?'approved':'rejected','reviewed_by'=>$ownerId,'reviewed_at'=>now(),'review_notes'=>$notes]);
   if($approve){
    PaymentAccount::query()->lockForUpdate()->findOrFail($payment->payment_account_id);
    $payment->update(['status'=>'reversed','reversed_at'=>now(),'reversed_by'=>$ownerId,'reversal_reason'=>$review->reason]);
    $this->reallocatePostedPayments($payment->payment_account_id);
   }
   PaymentAuditLog::create(['payment_account_id'=>$payment->payment_account_id,'payment_id'=>$payment->id,'actor_id'=>$ownerId,'action'=>$approve?'payment_reversed':'reversal_rejected','details'=>['request_id'=>$review->id,'reason'=>$review->reason,'review_notes'=>$notes,'amount'=>$payment->amount,'reference'=>$payment->reference_number,'requested_by'=>$review->requested_by,'requested_at'=>$review->created_at->toIso8601String(),'reviewed_by'=>$ownerId,'reviewed_at'=>$review->reviewed_at->toIso8601String()]]);
  },3);
 }

 private function reallocatePostedPayments(int $accountId):void {
  // After reversing an earlier receipt, surviving posted receipts must flow to the earliest unpaid obligations again.
  $account=PaymentAccount::with('schedules')->findOrFail($accountId);
  $payments=Payment::where('payment_account_id',$accountId)->where('status','posted')->orderBy('id')->get();
  if($payments->isNotEmpty())\App\Models\PaymentAllocation::whereIn('payment_id',$payments->pluck('id'))->delete();
  $capacity=[];
  foreach($account->schedules as $schedule)$capacity[$schedule->id]=Money::cents($schedule->amount);
  foreach($payments as $posted){
   $remain=Money::cents($posted->amount);
   foreach($account->schedules as $schedule){
    if($remain===0)break;
    $used=min($remain,$capacity[$schedule->id]);
    if($used>0){$posted->allocations()->create(['installment_schedule_id'=>$schedule->id,'amount'=>Money::decimal($used)]);$capacity[$schedule->id]-=$used;$remain-=$used;}
   }
   if($remain!==0)throw new \RuntimeException('Cannot reconcile posted payment allocations.');
  }
 }

}
