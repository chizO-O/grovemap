<?php
namespace App\Http\Controllers;
use App\Models\User;
use Illuminate\Http\Request;
use Illuminate\Support\Str;
class EmployeeController extends Controller {
 public function index(){return view('employees.index',['employees'=>User::whereIn('role',['admin','cashier','owner'])->orderBy('name')->get()]);}
 public function store(Request $request){
  $roles=$request->user()->role==='owner'?['admin','cashier']:['admin','cashier'];
  $data=$request->validate(['name'=>'required|string|max:190','email'=>'required|email|max:190|unique:users,email','role'=>['required','in:'.implode(',',$roles)]]);
  $password=Str::password(18);User::create([...$data,'password'=>$password,'is_active'=>true]);
  return back()->with('success','Employee account created.')->with('new_login','Employee email: '.$data['email'].' | Temporary password (shown once): '.$password);
 }
 public function status(Request $request,User $employee){
  abort_unless(in_array($employee->role,['admin','cashier'],true),403);
  abort_if($employee->id===$request->user()->id,422,'You cannot disable your own account.');
  $employee->update(['is_active'=>!$employee->is_active]);return back()->with('success','Employee status updated.');
 }
}
