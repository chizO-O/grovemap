<?php
namespace App\Http\Controllers;
use App\Models\Payment;
use App\Models\PaymentAuditLog;
use App\Models\PaymentReversalRequest;
use App\Services\AccountLedger;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\DB;
class ReversalController extends Controller {
 public function index(){return view('reversals.index',['requests'=>PaymentReversalRequest::whereHas('payment.account',fn($q)=>$q->forToril())->with(['payment.account.buyer','requester'])->latest()->paginate(20)]);}
 public function request(Request $request,Payment $payment){
  abort_unless($payment->account->location->name==='Toril',404);
  $data=$request->validate(['reason'=>'required|string|min:10|max:1000']);
  abort_unless($payment->status==='posted',422);
  DB::transaction(function()use($request,$payment,$data){
   $pending=PaymentReversalRequest::where('payment_id',$payment->id)->where('status','pending')->lockForUpdate()->exists();
   if($pending)abort(422,'A reversal request already exists for this payment.');
   PaymentReversalRequest::create(['payment_id'=>$payment->id,'requested_by'=>$request->user()->id,'reason'=>$data['reason']]);
   PaymentAuditLog::create(['payment_account_id'=>$payment->payment_account_id,'payment_id'=>$payment->id,'actor_id'=>$request->user()->id,'action'=>'reversal_requested','details'=>['reason'=>$data['reason']]]);
  });
  return back()->with('success','Reversal requested. Owner approval is required.');
 }
 public function review(Request $request,PaymentReversalRequest $reversal,AccountLedger $ledger){
  abort_unless($reversal->payment->account->location->name==='Toril',404);
  $data=$request->validate(['decision'=>'required|in:approve,reject','review_notes'=>'nullable|string|max:1000']);
  $ledger->decideReversal($reversal,$request->user()->id,$data['decision']==='approve',$data['review_notes']??null);
  return redirect()->route('reversals.index')->with('success','Reversal request reviewed and audit record saved.');
 }
}
