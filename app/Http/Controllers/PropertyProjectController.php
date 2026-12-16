<?php
namespace App\Http\Controllers;

use App\Models\Location;
use App\Models\PaymentAccount;
use App\Models\PropertyProject;
use App\Models\PaymentAuditLog;
use App\Services\AccountLedger;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\DB;
use Illuminate\Validation\ValidationException;

class PropertyProjectController extends Controller {
 public function create(){return view('properties.form',['property'=>null]);}
 public function store(Request $request){
  $data=$this->validated($request);
  $data['name']=trim($data['name']);
  $data['location_id']=Location::firstOrCreate(['name'=>'Toril'],['active'=>true])->id;
  $data['created_by']=$request->user()->id;
  $this->ensureUnique($data['name'],$data['location_id']);
  $property=PropertyProject::create($data);
  if($request->boolean('from_account'))return redirect()->route('accounts.create',['property_project_id'=>$property->id,'restore_draft'=>1])->with('success','Property added. Continue creating the payment account.');
  return redirect()->route('accounts.index')->with('success','Property added to Toril. You may now assign buyer payment accounts to it.');
 }
 public function edit(PropertyProject $property){$this->assertToril($property);return view('properties.form',compact('property'));}
 public function update(Request $request,PropertyProject $property){
  $this->assertToril($property);
  $data=$this->validated($request);
  $this->ensureUnique($data['name'],$property->location_id,$property->id);
  $data['name']=trim($data['name']);
  DB::transaction(function()use($property,$data){
   $property=PropertyProject::lockForUpdate()->findOrFail($property->id);
   $property->fill($data);
   foreach($property->accounts()->get() as $existing){\App\Services\PropertyCapacity::check($property,array_merge($existing->getAttributes(),['lot_area'=>$existing->lot_area]),$existing->id);}
   $property->save();
   $property->accounts()->update(['project_name'=>$data['name']]);
  });
  return redirect()->route('properties.show',$property)->with('success','Property information updated. Linked accounts were retained.');
 }
 public function show(Request $request,PropertyProject $property,AccountLedger $ledger){
  $this->assertToril($property);
  $query=$property->accounts()->forToril()->with(['buyer','location','propertyProject','schedules.allocations.payment','payments'])->latest();
  if($request->user()->role==='buyer'){
   $query->whereHas('buyer',fn($q)=>$q->where('user_id',$request->user()->id));
   // Property names and portfolio data are not public across buyers.
   abort_unless((clone $query)->exists(),403);
  }
  if($request->filled('q')){
   $like='%'.trim((string)$request->query('q')).'%';
   $query->where(fn($q)=>$q->whereRaw('LOWER(account_code) LIKE LOWER(?)',[$like])
    ->orWhereRaw('LOWER(block_number) LIKE LOWER(?)',[$like])
    ->orWhereRaw('LOWER(lot_number) LIKE LOWER(?)',[$like])
    ->orWhereHas('buyer',fn($b)=>$b->whereRaw('LOWER(full_name) LIKE LOWER(?)',[$like])));
  }
  $accounts=$query->paginate(in_array((int)request('per_page'),[10,25,50],true)?(int)request('per_page'):10)->withQueryString();
  $snapshots=[];foreach($accounts as $account)$snapshots[$account->id]=$ledger->snapshot($account);
  return view('accounts.list',compact('accounts','snapshots','property'));
 }
 public function unassigned(Request $request,AccountLedger $ledger){
  $query=PaymentAccount::forToril()->whereNull('property_project_id')
   ->with(['buyer','location','propertyProject','schedules.allocations.payment','payments'])->latest();
  if($request->user()->role==='buyer')$query->whereHas('buyer',fn($q)=>$q->where('user_id',$request->user()->id));
  if($request->filled('q')){
   $like='%'.trim((string)$request->query('q')).'%';
   $query->where(fn($q)=>$q->whereRaw('LOWER(account_code) LIKE LOWER(?)',[$like])
    ->orWhereHas('buyer',fn($b)=>$b->whereRaw('LOWER(full_name) LIKE LOWER(?)',[$like])));
  }
  $accounts=$query->paginate(in_array((int)request('per_page'),[10,25,50],true)?(int)request('per_page'):10)->withQueryString();
  $snapshots=[];foreach($accounts as $account)$snapshots[$account->id]=$ledger->snapshot($account);
  $property=null;
  return view('accounts.list',compact('accounts','snapshots','property'));
 }
 public function assign(Request $request,PaymentAccount $account){
  abort_unless($account->location->name==='Toril',404);
  $data=$request->validate(['property_project_id'=>'required|integer|exists:property_projects,id']);
  $property=PropertyProject::forToril()->where('active',true)->findOrFail($data['property_project_id']);
  DB::transaction(function()use($request,$account,$property){
   $property=PropertyProject::lockForUpdate()->findOrFail($property->id);
   $locked=PaymentAccount::lockForUpdate()->findOrFail($account->id);
   $before=$locked->property_project_id;
   $fields=\App\Services\PropertyCapacity::check($property,array_merge($locked->getAttributes(),['lot_area'=>$locked->lot_area]),$locked->id);
   $locked->update(array_intersect_key($fields,array_flip(['block_number','lot_number','street_name','barangay','city','property_description']))+['property_project_id'=>$property->id,'project_name'=>$property->name]);
   PaymentAuditLog::create(['payment_account_id'=>$locked->id,'actor_id'=>$request->user()->id,
    'action'=>'property_assigned','details'=>['from_property_id'=>$before,'to_property_id'=>$property->id,'property_name'=>$property->name]]);
  });
  return redirect()->route('accounts.show',$account)->with('success','The account is now grouped under '.$property->name.'. Payment history and balances were not changed.');
 }
 private function validated(Request $request):array {
  $data=$request->validate(['name'=>'required|string|max:190','property_type'=>'required|in:subdivision,single_lot','block_count'=>'required_if:property_type,subdivision|nullable|integer|min:1|max:100000','lots_per_block'=>'required_if:property_type,subdivision|nullable|integer|min:1|max:100000','lot_count'=>'required_if:property_type,single_lot|nullable|integer|min:1|max:100000','total_area'=>'required|numeric|gt:0|decimal:0,2|max:9999999999.99','district'=>'required|string|max:100','street_name'=>'nullable|string|max:100','barangay'=>'required|string|max:100','description'=>'nullable|string|max:2000']);
  if($data['property_type']==='single_lot'){$data['block_count']=null;$data['lots_per_block']=null;}else{$data['lot_count']=null;$data['street_name']=null;}
  return [...$data,'city'=>'Davao City','site_address'=>implode(', ',array_filter([$data['street_name']??null,$data['barangay'],$data['district'],'Davao City']))];
 }
 private function ensureUnique(string $name,int $locationId,?int $ignore=null):void {
  $name=trim($name);
  $exists=PropertyProject::where('location_id',$locationId)
    ->whereRaw('LOWER(name) = LOWER(?)',[$name])
    ->when($ignore,fn($q)=>$q->where('id','!=',$ignore))->exists();
  if($exists)throw ValidationException::withMessages(['name'=>'This property already exists for the Toril branch.']);
 }
 private function assertToril(PropertyProject $property):void{abort_unless($property->location->name==='Toril',404);}
}
