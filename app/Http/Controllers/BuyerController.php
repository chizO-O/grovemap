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
  return view('buyers.index',['buyers'=>$query->paginate(in_array((int)request('per_page'),[10,25,50],true)?(int)request('per_page'):10)->withQueryString()]);
 }
 public function create(){return view('buyers.create');}
 public function store(Request $request){
  $data=$this->details($request);
  $data=array_merge($data,$this->identity($request));
  if($request->boolean('create_login'))$request->validate(['email'=>'required|email|unique:users,email']);
  $password=null;
  $buyer=DB::transaction(function()use($request,$data,&$password){
   $userId=null;
   if($request->boolean('create_login')){
    $password=Str::password(18);
    $userId=User::create([...array_intersect_key($data,array_flip(['first_name','last_name','middle_initial','suffix','name_needs_review'])),'name'=>$data['full_name'],'email'=>$data['email'],'password'=>$password,'role'=>'buyer','is_active'=>true,'must_change_password'=>true])->id;
   }
   // Reserve a temporary unique value until the database assigns the buyer's numeric ID.
   $buyer=Buyer::create([...$data,'user_id'=>$userId,'buyer_code'=>'PENDING-'.Str::uuid(),'full_name'=>$data['full_name'],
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
   $user=User::create([...$fresh->only(['first_name','last_name','middle_initial','suffix','name_needs_review']),'name'=>$fresh->full_name,'email'=>$fresh->email,'password'=>$password,'role'=>'buyer','is_active'=>true,'must_change_password'=>true]);
   $fresh->update(['user_id'=>$user->id]);
  });
  return back()->with('success','Buyer portal access enabled.')->with('new_login','Buyer email: '.$buyer->email.' | Temporary password (displayed once): '.$password);
 }
 public function edit(Buyer $buyer){return view('buyers.create',compact('buyer'));}
 public function update(Request $request,Buyer $buyer){
  $data=$this->details($request);
  $data=array_merge($data,$this->identity($request,$buyer));
  $password=null;
  DB::transaction(function()use($buyer,$data,$request,&$password){
   $buyer=Buyer::query()->lockForUpdate()->findOrFail($buyer->id);
   if($buyer->user_id){
    $duplicate=User::where('email',$data['email']??'')->where('id','!=',$buyer->user_id)->exists();
    if(!$data['email']||$duplicate)throw \Illuminate\Validation\ValidationException::withMessages(['email'=>'A linked portal requires a unique email address.']);
    $buyer->user->update(['email'=>$data['email'],'name'=>$data['full_name'],...array_intersect_key($data,array_flip(['first_name','last_name','middle_initial','suffix','name_needs_review']))]);
   }elseif($request->boolean('create_login')){
    if(empty($data['email'])||User::where('email',$data['email'])->exists())throw \Illuminate\Validation\ValidationException::withMessages(['email'=>'A unique email is required to enable portal access.']);
    $password=Str::password(18);$user=User::create(['email'=>$data['email'],'name'=>$data['full_name'],...array_intersect_key($data,array_flip(['first_name','last_name','middle_initial','suffix','name_needs_review'])),'password'=>$password,'role'=>'buyer','is_active'=>true,'must_change_password'=>true]);$buyer->user_id=$user->id;
   }
   $buyer->update($data);
  });if($password)session()->flash('new_login','Buyer login: '.$data['email'].' | Temporary password (displayed once): '.$password);return redirect()->route('buyers.show',$buyer)->with('success','Buyer contact details updated.');
 }
 public function identityFile(Buyer $buyer){abort_unless($buyer->identity_path,404);return \Illuminate\Support\Facades\Storage::disk('local')->download($buyer->identity_path,'buyer-identification');}
 private function identity(Request $request,?Buyer $buyer=null):array {
  if($buyer?->identity_verified_at && !$request->hasFile('identity_file') && !$request->filled('identity_number'))return [];
  $data=$request->validate(['identity_type'=>'required|in:National ID,Passport,Driver License,UMID,Postal ID,PRC ID,Voter ID,Other','identity_number'=>'required|string|max:100','identity_file'=>'required|file|mimes:jpg,jpeg,png,pdf|max:5120','identity_confirmed'=>'accepted']);
  $path=$request->file('identity_file')->store('buyer-identification','local');
  if(!$path)throw \Illuminate\Validation\ValidationException::withMessages(['identity_file'=>'Unable to save identification.']);
  return ['identity_type'=>$data['identity_type'],'identity_number'=>$data['identity_number'],'identity_path'=>$path,'identity_verified_at'=>now(),'identity_verified_by'=>$request->user()->id];
 }
 private function details(Request $request):array {
  $request->merge(['phone'=>preg_replace('/[\s-]+/','',(string)$request->input('phone'))]);
  $names=\App\Support\ContactFields::names($request);$address=\App\Support\ContactFields::address($request);
  $data=$request->validate(['email'=>'nullable|email|max:190','phone'=>['required','regex:/^09\d{9}$/D'],'notes'=>'nullable|string|max:2000','create_login'=>'sometimes|boolean'],['phone.regex'=>'Enter an 11-digit Philippine mobile number beginning with 09.']);
  unset($data['create_login']);$data['email']=$data['email']??null;$data['notes']=$data['notes']??null;
  return [...$data,...$names,...$address,'full_name'=>\App\Support\ContactFields::display($names),'address'=>implode(', ',array_filter($address))];
 }
}
