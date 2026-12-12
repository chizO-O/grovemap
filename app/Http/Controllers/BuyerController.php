<?php
namespace App\Http\Controllers;
use App\Models\Buyer;
use App\Models\User;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\DB;
use Illuminate\Support\Str;
class BuyerController extends Controller {
 public function index(Request $request){
  $query=Buyer::withCount(['accounts'=>fn($q)=>$q->forToril()])->latest();
  if($q=trim((string)$request->query('q'))){
   // LOWER + LIKE works on both PostgreSQL (production) and SQLite (tests).
   $pattern='%'.$q.'%';
   $query->where(fn($b)=>$b
    ->whereRaw('LOWER(full_name) LIKE LOWER(?)',[$pattern])
    ->orWhereRaw('LOWER(buyer_code) LIKE LOWER(?)',[$pattern])
    ->orWhereRaw('LOWER(legacy_buyer_code) LIKE LOWER(?)',[$pattern])
    ->orWhereRaw('LOWER(phone) LIKE LOWER(?)',[$pattern]));
  }
  return view('buyers.index',['buyers'=>$query->paginate(15)->withQueryString()]);
 }
 public function create(){return view('buyers.create');}
 public function store(Request $request){
  $data=$request->validate(['full_name'=>'required|string|max:190','email'=>'nullable|email|max:190','phone'=>'nullable|string|max:60','address'=>'nullable|string|max:2000','notes'=>'nullable|string|max:2000','create_login'=>'sometimes|boolean']);
  if($request->boolean('create_login'))$request->validate(['email'=>'required|email|unique:users,email']);
  $password=null;
  $buyer=DB::transaction(function()use($request,$data,&$password){
   $userId=null;
   if($request->boolean('create_login')){
    $password=Str::password(18);
    $userId=User::create(['name'=>$data['full_name'],'email'=>$data['email'],'password'=>$password,'role'=>'buyer','is_active'=>true])->id;
   }
   // Reserve a temporary unique value until the database assigns the buyer's numeric ID.
   $buyer=Buyer::create(['user_id'=>$userId,'buyer_code'=>'PENDING-'.Str::uuid(),'full_name'=>$data['full_name'],
    'email'=>$data['email']??null,'phone'=>$data['phone']??null,'address'=>$data['address']??null,'notes'=>$data['notes']??null,
    'registered_at'=>today(),'created_by'=>$request->user()->id]);
   $buyer->update(['buyer_code'=>'BUY-'.str_pad((string)$buyer->id,4,'0',STR_PAD_LEFT)]);
   return $buyer;
  });
  if($password)session()->flash('new_login','Buyer login: '.$data['email'].' | Temporary password (displayed once): '.$password);
  return redirect()->route('buyers.show',$buyer)->with('success','Buyer registered. Create a payment account for each purchased property.');
 }
 public function show(Buyer $buyer){$buyer->load(['user','accounts'=>fn($q)=>$q->forToril()->with(['location','propertyProject'])]);return view('buyers.show',compact('buyer'));}
 public function enableLogin(Buyer $buyer){
  abort_if($buyer->user_id!==null,422,'This buyer already has a portal login.');
  if(!$buyer->email) return back()->withErrors(['email'=>'Add a buyer email before creating a portal login.']);
  if(User::where('email',$buyer->email)->exists())return back()->withErrors(['email'=>'A login already uses this email.']);
  $password=Str::password(18);
  DB::transaction(function()use($buyer,$password){
   $fresh=Buyer::query()->lockForUpdate()->findOrFail($buyer->id);
   abort_if($fresh->user_id!==null,422,'This buyer is already linked.');
   $user=User::create(['name'=>$fresh->full_name,'email'=>$fresh->email,'password'=>$password,'role'=>'buyer','is_active'=>true]);
   $fresh->update(['user_id'=>$user->id]);
  });
  return back()->with('success','Buyer portal access enabled.')->with('new_login','Buyer email: '.$buyer->email.' | Temporary password (displayed once): '.$password);
 }
 public function edit(Buyer $buyer){return view('buyers.create',compact('buyer'));}
 public function update(Request $request,Buyer $buyer){
  $data=$request->validate(['full_name'=>'required|string|max:190','email'=>'nullable|email|max:190','phone'=>'nullable|string|max:60','address'=>'nullable|string|max:2000','notes'=>'nullable|string|max:2000']);
  DB::transaction(function()use($buyer,$data){
   if($buyer->user_id){
    $duplicate=User::where('email',$data['email']??'')->where('id','!=',$buyer->user_id)->exists();
    if(!$data['email']||$duplicate)throw \Illuminate\Validation\ValidationException::withMessages(['email'=>'A linked portal requires a unique email address.']);
    $buyer->user->update(['email'=>$data['email'],'name'=>$data['full_name']]);
   }
   $buyer->update($data);
  });return redirect()->route('buyers.show',$buyer)->with('success','Buyer contact details updated.');
 }
}
