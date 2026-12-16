<?php
namespace App\Http\Controllers;
use App\Models\Payment;
use App\Models\PaymentAccount;
use App\Services\AccountLedger;
use Illuminate\Http\Request;
use Illuminate\Support\Str;
use Illuminate\Validation\Rule;
class PaymentController extends Controller {
 public function index(Request $request){
  $filters=$request->validate(['status'=>'nullable|in:posted,reversed','entry_type'=>'nullable|in:regular,historical,opening_balance','from'=>'nullable|date_format:Y-m-d','to'=>'nullable|date_format:Y-m-d']);
  $payments=Payment::whereHas('account',fn($q)=>$q->forToril())->with(['account.buyer','account.location','account.propertyProject','cashier','reversalRequests','original','replacement'])
   ->when($request->user()->role==='buyer',fn($q)=>$q->whereHas('account.buyer',fn($b)=>$b->where('user_id',$request->user()->id)))
   ->when(!empty($filters['status']),fn($q)=>$q->where('status',$filters['status']))->when(!empty($filters['entry_type']),fn($q)=>$q->where('entry_type',$filters['entry_type']))->when(!empty($filters['from']),fn($q)=>$q->whereDate('paid_at','>=',$filters['from']))->when(!empty($filters['to']),fn($q)=>$q->whereDate('paid_at','<=',$filters['to']))
   ->orderByDesc('paid_at')->orderByDesc('id')->paginate(in_array((int)request('per_page'),[10,25,50],true)?(int)request('per_page'):10)->withQueryString();
  return view('payments.index',compact('payments'));
 }
 public function create(Request $request,PaymentAccount $account,AccountLedger $ledger){
  abort_unless($account->location->name==='Toril',404);
  $account->load(['propertyProject','buyer','location','schedules.allocations.payment','payments']);
  $snapshot=$ledger->snapshot($account);
  return view('payments.create',['account'=>$account,'snapshot'=>$snapshot,'key'=>(string)Str::uuid(),'historical'=>$request->user()->role==='owner','suggested'=>\App\Services\Money::decimal($snapshot['overdue_cents'] ?: (collect($snapshot['installments'])->first(fn($r)=>$r['due_cents']>0)['due_cents']??$snapshot['outstanding_cents']))]);
 }
 public function correct(Payment $payment,AccountLedger $ledger){
  $this->eligible($payment);$account=$payment->account;$snapshot=$ledger->snapshot($account);
  return view('payments.correct',['payment'=>$payment,'account'=>$account,'snapshot'=>$snapshot,'key'=>(string)Str::uuid()]);
 }
 public function storeCorrection(Request $request,Payment $payment,AccountLedger $ledger){
  $this->eligible($payment,false);
  $data=$request->validate(['amount'=>'required|numeric|gt:0|decimal:0,2','reference_number'=>'required|string|max:190','idempotency_key'=>'required|uuid']);
  $ledger->record($payment->account,[...$data,'replaces_payment_id'=>$payment->id,'paid_at'=>$payment->paid_at->toDateString(),'method'=>$payment->method,'entry_type'=>$payment->entry_type,'notes'=>$payment->notes],$request->user()->id);
  return redirect()->route('accounts.show',$payment->account)->with('success','Corrected payment posted with a new receipt.');
 }
 private function eligible(Payment $payment,bool $checkReplacement=true):void {
  abort_unless($payment->account->location->name==='Toril',404);
  abort_unless($payment->status==='reversed' && $payment->source!=='online' && $payment->reversalRequests()->where('status','approved')->exists(),403);
  if($checkReplacement && $payment->replacement()->exists())abort(409,'A correction already exists.');
 }
 public function store(Request $request,PaymentAccount $account,AccountLedger $ledger){
  abort_unless($account->location->name==='Toril',404);
  $historical=$request->user()->role==='owner';
  $data=$request->validate(['paid_at'=>'required|date_format:Y-m-d|after_or_equal:1900-01-01|before_or_equal:today','amount'=>'required|numeric|gt:0|decimal:0,2',
   'method'=>['required',Rule::in(['Cash','Bank Transfer','GCash','Check','Other'])],
   'reference_number'=>'required|string|max:190','notes'=>'nullable|string|max:2000',
   'idempotency_key'=>'required|uuid','entry_type'=>['required',Rule::in($historical?['historical','opening_balance']:['regular'])]],[],['paid_at'=>'Payment Date','reference_number'=>'Receipt / transaction reference']);
  $payment=$ledger->record($account,$data,$request->user()->id);
  return redirect()->route('accounts.show',$account)->with('success','Payment #'.$payment->id.' recorded and allocated successfully.');
 }
}
