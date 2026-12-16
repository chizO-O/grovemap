<?php
namespace App\Http\Controllers;
use App\Models\User;
use Illuminate\Http\Request;
use Illuminate\Support\Str;
class EmployeeController extends Controller {
 public function index(Request $request){$query=User::whereIn('role',['admin','cashier','owner']); if($request->filled('q')){$like='%'.trim((string)$request->query('q')).'%';$query->where(fn($q)=>$q->whereRaw('LOWER(name) LIKE LOWER(?)',[$like])->orWhereRaw('LOWER(email) LIKE LOWER(?)',[$like]));} if(in_array($request->query('role'),['admin','cashier','owner'],true))$query->where('role',$request->query('role')); if(in_array($request->query('status'),['active','inactive'],true))$query->where('is_active',$request->query('status')==='active'); return view('employees.index',['employees'=>$query->orderBy('name')->paginate(in_array((int)request('per_page'),[10,25,50],true)?(int)request('per_page'):10)->withQueryString()]);}
 public function store(Request $request){
  $roles=$request->user()->role==='owner'?['admin','cashier']:['admin','cashier'];
  $names=\App\Support\ContactFields::names($request); $data=$request->validate(['email'=>'required|email|max:190|unique:users,email','role'=>['required','in:'.implode(',',$roles)]]);
  $password=Str::password(18);User::create([...$data,...$names,'name'=>\App\Support\ContactFields::display($names),'password'=>$password,'is_active'=>true,'must_change_password'=>true]);
  return back()->with('success','Employee account created.')->with('new_login','Employee email: '.$data['email'].' | Temporary password (shown once): '.$password);
 }
 public function reissue(Request $request,User $user){
  abort_unless($request->user()->role==='owner' && $user->id!==$request->user()->id && $user->role!=='owner' && $user->is_active && $user->must_change_password,403);
  $password=Str::password(18);
  $user->forceFill(['password'=>$password,'remember_token'=>null,'must_change_password'=>true])->save();
  return back()->with('new_login','Login: '.$user->email.' | New temporary password (shown once): '.$password)->with('success','Temporary password replaced. The old password no longer works.');
 }
 public function status(Request $request,User $employee){
  abort_unless(in_array($employee->role,['admin','cashier'],true),403);
  abort_if($employee->id===$request->user()->id,422,'You cannot disable your own account.');
  $employee->update(['is_active'=>!$employee->is_active]);return back()->with('success','Employee status updated.');
 }
}
