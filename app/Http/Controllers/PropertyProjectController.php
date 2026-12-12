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
  return redirect()->route('accounts.index')->with('success','Property added to Toril. You may now assign buyer payment accounts to it.');
 }
 public function edit(PropertyProject $property){$this->assertToril($property);return view('properties.form',compact('property'));}
 public function update(Request $request,PropertyProject $property){
  $this->assertToril($property);
  $data=$this->validated($request);
  $this->ensureUnique($data['name'],$property->location_id,$property->id);
  $data['name']=trim($data['name']);
  DB::transaction(function()use($property,$data){
   $property->update($data);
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
  $accounts=$query->paginate(15)->withQueryString();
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
  $accounts=$query->paginate(15)->withQueryString();
  $snapshots=[];foreach($accounts as $account)$snapshots[$account->id]=$ledger->snapshot($account);
  $property=null;
  return view('accounts.list',compact('accounts','snapshots','property'));
 }
 public function assign(Request $request,PaymentAccount $account){
  abort_unless($account->location->name==='Toril',404);
  $data=$request->validate(['property_project_id'=>'required|integer|exists:property_projects,id']);
  $property=PropertyProject::forToril()->where('active',true)->findOrFail($data['property_project_id']);
  DB::transaction(function()use($request,$account,$property){
   $locked=PaymentAccount::lockForUpdate()->findOrFail($account->id);
   $before=$locked->property_project_id;
   $locked->update(['property_project_id'=>$property->id,'project_name'=>$property->name]);
   PaymentAuditLog::create(['payment_account_id'=>$locked->id,'actor_id'=>$request->user()->id,
    'action'=>'property_assigned','details'=>['from_property_id'=>$before,'to_property_id'=>$property->id,'property_name'=>$property->name]]);
  });
  return redirect()->route('accounts.show',$account)->with('success','The account is now grouped under '.$property->name.'. Payment history and balances were not changed.');
 }
 private function validated(Request $request):array {
  return $request->validate(['name'=>'required|string|max:190',
   'site_address'=>'nullable|string|max:255','description'=>'nullable|string|max:2000']);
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
