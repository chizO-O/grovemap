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
  $payments=Payment::whereHas('account',fn($q)=>$q->forToril())->with(['account.buyer','account.location','account.propertyProject','cashier'])
   ->when($request->user()->role==='buyer',fn($q)=>$q->whereHas('account.buyer',fn($b)=>$b->where('user_id',$request->user()->id)))
   ->orderByDesc('paid_at')->orderByDesc('id')->paginate(20);
  return view('payments.index',compact('payments'));
 }
 public function create(Request $request,PaymentAccount $account,AccountLedger $ledger){
  abort_unless($account->location->name==='Toril',404);
  $account->load(['propertyProject','buyer','location','schedules.allocations.payment','payments']);
  $snapshot=$ledger->snapshot($account);
  return view('payments.create',['account'=>$account,'snapshot'=>$snapshot,'key'=>(string)Str::uuid(),'historical'=>$request->user()->role==='owner']);
 }
 public function store(Request $request,PaymentAccount $account,AccountLedger $ledger){
  abort_unless($account->location->name==='Toril',404);
  $historical=$request->user()->role==='owner';
  $data=$request->validate(['paid_at'=>'required|date|before_or_equal:today','amount'=>'required|numeric|gt:0|decimal:0,2',
   'method'=>['required',Rule::in(['Cash','Bank Transfer','GCash','Check','Other'])],
   'reference_number'=>'required|string|max:190','notes'=>'nullable|string|max:2000',
   'idempotency_key'=>'required|uuid','entry_type'=>['required',Rule::in($historical?['historical','opening_balance']:['regular'])]]);
  $payment=$ledger->record($account,$data,$request->user()->id);
  return redirect()->route('accounts.show',$account)->with('success','Payment #'.$payment->id.' recorded and allocated successfully.');
 }
}
