<?php
namespace App\Http\Controllers;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\Auth;
use Illuminate\Validation\ValidationException;
class AuthController extends Controller {
 public function show(){return view('auth.login');}
 public function login(Request $request){
  $data=$request->validate(['email'=>['required','email'],'password'=>['required','string']]);
  if(!Auth::validate($data))throw ValidationException::withMessages(['email'=>'Invalid email or password.']);
  if(!Auth::attempt([...$data,'is_active'=>true],$request->boolean('remember')))throw ValidationException::withMessages(['email'=>'This account is inactive. Please contact your administrator.']);
  $request->session()->regenerate();$request->session()->put('gm_password_fingerprint',hash('sha256',$request->user()->getAuthPassword()));if($request->user()->must_change_password)return redirect()->route('profile.edit');return redirect()->intended(route('dashboard'));
 }
 public function logout(Request $request){Auth::logout();$request->session()->invalidate();$request->session()->regenerateToken();return redirect()->route('login');}
}
