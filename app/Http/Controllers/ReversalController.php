<?php
namespace App\Http\Controllers;
use App\Models\Payment;
use App\Models\PaymentAuditLog;
use App\Models\PaymentReversalRequest;
use App\Services\AccountLedger;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\DB;
class ReversalController extends Controller {
 public function index(Request $request){return view('reversals.index',['requests'=>PaymentReversalRequest::whereHas('payment.account',fn($q)=>$q->forToril())->when($request->user()->role==='cashier',fn($q)=>$q->where('requested_by',$request->user()->id))->when(in_array($request->query('status'),['pending','approved','rejected'],true),fn($q)=>$q->where('status',$request->query('status')))->with(['payment.account.buyer','payment.replacement','requester','reviewer'])->latest()->paginate(in_array((int)request('per_page'),[10,25,50],true)?(int)request('per_page'):10)->withQueryString()]);}
 public const REASONS=['Wrong payment amount','Wrong account or buyer','Duplicate payment entry','Incorrect receipt number','Incorrect payment method','Bounced check','Other'];
 public function create(Payment $payment){
  abort_unless($payment->account->location->name==='Toril',404);
  abort_unless($payment->status==='posted'&&!$payment->reversalRequests()->where('status','pending')->exists(),409);
  return view('reversals.create',['payment'=>$payment,'reasons'=>self::REASONS]);
 }
 public function request(Request $request,Payment $payment){
  abort_unless($payment->account->location->name==='Toril',404);
  $data=$request->validate(['reason'=>'required|string|min:10|max:1000','reason_category'=>['required',\Illuminate\Validation\Rule::in(self::REASONS)]]);
  $data['reason']=isset($data['reason_category'])?$data['reason_category'].': '.$data['reason']:$data['reason'];
  abort_unless($payment->status==='posted',422);
  DB::transaction(function()use($request,$payment,$data){
   \App\Models\PaymentAccount::query()->lockForUpdate()->findOrFail($payment->payment_account_id);
   $payment=Payment::query()->lockForUpdate()->findOrFail($payment->id);
   if($payment->status!=='posted')throw \Illuminate\Validation\ValidationException::withMessages(['reason'=>'This payment has already been reversed.']);
   $pending=PaymentReversalRequest::where('payment_id',$payment->id)->where('status','pending')->lockForUpdate()->exists();
   if($pending)throw \Illuminate\Validation\ValidationException::withMessages(['reason'=>'A reversal request already exists for this payment.']);
   $review=PaymentReversalRequest::create(['payment_id'=>$payment->id,'requested_by'=>$request->user()->id,'reason'=>$data['reason']]);
   PaymentAuditLog::create(['payment_account_id'=>$payment->payment_account_id,'payment_id'=>$payment->id,'actor_id'=>$request->user()->id,'action'=>'reversal_requested','details'=>['request_id'=>$review->id,'reason'=>$data['reason'],'amount'=>$payment->amount,'reference'=>$payment->reference_number]]);
  });
  return redirect()->route('accounts.show',$payment->account)->with('success','Reversal requested. Administrator approval is required.');
 }
 public function review(Request $request,PaymentReversalRequest $reversal,AccountLedger $ledger){
  abort_unless($reversal->payment->account->location->name==='Toril',404);
  $data=$request->validate(['decision'=>'required|in:approve,reject','review_notes'=>'required|string|max:1000']);
  $ledger->decideReversal($reversal,$request->user()->id,$data['decision']==='approve',$data['review_notes']??null);
  return redirect()->route('reversals.index')->with('success','Reversal request reviewed and audit record saved.');
 }
}
