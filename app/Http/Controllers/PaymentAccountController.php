<?php
namespace App\Http\Controllers;
use App\Models\Buyer;
use App\Models\PaymentAuditLog;
use App\Models\Location;
use App\Models\PaymentAccount;
use App\Models\PropertyProject;
use App\Services\AccountLedger;
use App\Services\ScheduleBuilder;
use App\Services\Money;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\DB;
use Illuminate\Support\Str;
use Illuminate\Validation\Rule;

class PaymentAccountController extends Controller {
 public function index(Request $request,AccountLedger $ledger){
  // Payment Accounts landing page is a property-development directory, not a flat lot table.
  $buyerOnly=$request->user()->role==='buyer';
  $scope=PaymentAccount::forToril()->with(['buyer','propertyProject','schedules.allocations.payment','payments'])
    ->when($buyerOnly,fn($q)=>$q->whereHas('buyer',fn($b)=>$b->where('user_id',$request->user()->id)))
    ->get();
  $overview=[];
  foreach($scope as $account){
   $key=$account->property_project_id ?? 'unassigned';
   if(!isset($overview[$key]))$overview[$key]=['count'=>0,'paid_cents'=>0,'outstanding_cents'=>0,'overdue'=>0];
   $snapshot=$ledger->snapshot($account);
   $overview[$key]['count']++;
   $overview[$key]['paid_cents']+=$snapshot['paid_cents'];
   $overview[$key]['outstanding_cents']+=$snapshot['outstanding_cents'];
   if($snapshot['overdue'])$overview[$key]['overdue']++;
  }
  $projects=PropertyProject::forToril()->orderBy('name')->get();
  if($buyerOnly)$projects=$projects->filter(fn($project)=>isset($overview[$project->id]));
  if($request->filled('q')){
   $keyword=strtolower(trim((string)$request->query('q')));
   $projects=$projects->filter(fn($project)=>str_contains(strtolower($project->name),$keyword));
  }
  $unassigned=$overview['unassigned']??null;
  return view('accounts.index',compact('projects','overview','unassigned'));
 }
 public function create(Request $request){
  $projects=PropertyProject::forToril()->where('active',true)->withCount('accounts')->withSum('accounts','lot_area')->orderBy('name')->get();
  return view('accounts.create',['buyers'=>Buyer::orderBy('full_name')->get(),
   'buyerId'=>$request->query('buyer_id'),'propertyId'=>$request->query('property_project_id'),
   'projects'=>$projects,'inventory'=>DB::table('property_lots')->whereIn('property_project_id',$projects->pluck('id'))->get()->filter(fn($l)=>!PaymentAccount::where('property_project_id',$l->property_project_id)->where('lot_number',(string)$l->plot)->when($l->block,fn($q)=>$q->where('block_number',(string)$l->block))->exists())->values()]);
 }
 public function store(Request $request,ScheduleBuilder $builder){
  $data=$request->validate([
   'buyer_id'=>'required|exists:buyers,id',
   'property_project_id'=>'required|integer|exists:property_projects,id',
   'phase'=>'nullable|string|max:60','block_number'=>'nullable|string|max:60','lot_number'=>'required|string|max:60',
   'lot_area'=>'nullable|numeric|min:0|max:9999999','street_name'=>'nullable|string|max:100','barangay'=>'nullable|string|max:100','property_description'=>'nullable|string|max:2000',
   'contract_reference'=>'nullable|string|max:190|unique:payment_accounts,contract_reference','agreement_date'=>'required|date_format:Y-m-d|after_or_equal:1900-01-01|before_or_equal:2100-12-31',
   'contract_amount'=>'required|numeric|gt:0|decimal:0,2|max:999999999999',
   'payment_type'=>['required',Rule::in(['spot_cash','installment'])],
   'down_payment'=>'nullable|numeric|min:0|decimal:0,2','down_payment_due_date'=>'nullable|date_format:Y-m-d|after_or_equal:1900-01-01|before_or_equal:2100-12-31',
   'installment_months'=>'nullable|integer|min:1|max:600','first_due_date'=>'required|date_format:Y-m-d|after_or_equal:1900-01-01|before_or_equal:2100-12-31|after_or_equal:agreement_date','notes'=>'nullable|string|max:2000',
  ],['first_due_date.after_or_equal'=>'The first due date must be on or after the purchase agreement date.']);
  
  $project=PropertyProject::forToril()->where('active',true)->findOrFail($data['property_project_id']);
  $data['project_name']=$project->name; // Compatibility with existing account data; project FK is authoritative.
  // A company-issued agreement/document number may not exist.
  $data['contract_amount']=Money::decimal(Money::cents((string)$data['contract_amount']));
  $data['contract_reference']=trim((string)($data['contract_reference']??'')) ?: null;
  $data['down_payment']=Money::decimal(Money::cents((string)($data['down_payment']??'0')));
  if($data['payment_type']==='installment'){
   $request->validate(['installment_months'=>'required|integer|min:1|max:600']);
   if(($data['down_payment']??0)>0)$request->validate(['down_payment_due_date'=>'required|date_format:Y-m-d|after_or_equal:1900-01-01|before_or_equal:2100-12-31']);
  }else{$data['down_payment']='0.00';$data['down_payment_due_date']=null;$data['installment_months']=null;}
  if(Money::cents((string)($data['down_payment']??'0'))>=Money::cents((string)$data['contract_amount']))return back()->withErrors(['down_payment'=>'Down payment must be less than contract price.'])->withInput();
  // Every newly registered obligation is for SGRE Marketing's Toril branch only.
  $data['location_id']=Location::firstOrCreate(['name'=>'Toril'],['active'=>true])->id;
  $account=DB::transaction(function()use($data,$request,$builder,$project){
   $locked=PropertyProject::lockForUpdate()->findOrFail($project->id);
   abort_unless($locked->active,422);
   if(!$locked->property_type){$data=array_replace($data,$request->validate(['block_number'=>'required|string|max:60','street_name'=>'required|string|max:100','barangay'=>'required|string|max:100']));$data['city']='Davao City';$data['property_description']=implode(', ',array_filter([$data['street_name'],$data['barangay'],$data['city'],$data['property_description']??null]));}
   if($locked->property_type){
    $data=\App\Services\PropertyCapacity::coordinates($locked,$data);
    $lot=DB::table('property_lots')->where('property_project_id',$locked->id)->where('block',$locked->property_type==='single_lot'?0:(int)($data['block_number']??0))->where('plot',(int)$data['lot_number'])->first();
    if(!$lot)throw \Illuminate\Validation\ValidationException::withMessages(['lot_number'=>'Configure this lot in the property inventory first.']);
    $data['lot_area']=$lot->area;
    if(Money::cents($data['contract_amount'])!==Money::cents($lot->price)&&$request->user()->role!=='owner')throw \Illuminate\Validation\ValidationException::withMessages(['contract_amount'=>'Only the Owner can authorize a different contract price.']);
   }
   $data=\App\Services\PropertyCapacity::check($locked,$data);
   $account=PaymentAccount::create([...$data,'account_code'=>'ACC-'.Str::upper(Str::random(10)),'activated_at'=>today(),'created_by'=>$request->user()->id]);
   $builder->build($account);
   PaymentAuditLog::create(['payment_account_id'=>$account->id,'actor_id'=>$request->user()->id,'action'=>'account_created','details'=>['contract_amount'=>$account->contract_amount,'contract_reference'=>$account->contract_reference,'payment_type'=>$account->payment_type]]);
   return $account;
  });
  return redirect()->route('accounts.show',$account)->with('success','Payment account and obligation schedule created. No payment is considered collected yet.');
 }
 public function show(Request $request,PaymentAccount $account,AccountLedger $ledger){
  abort_unless($account->location->name==='Toril',404);
  if($request->user()->role==='buyer')abort_unless($account->buyer()->where('user_id',$request->user()->id)->exists(),403);
  $account->load(['buyer','location','propertyProject','schedules.allocations.payment.reversalRequests','payments.cashier','payments.reversalRequests','payments.replacement','payments.original']);
  $projects=PropertyProject::forToril()->where('active',true)->orderBy('name')->get();
  $snapshot=$ledger->snapshot($account);$payments=$account->payments->sortByDesc(fn($p)=>$p->paid_at->format('Y-m-d').' '.$p->id);
  return view('accounts.show',compact('account','snapshot','payments','projects'));
 }
}
