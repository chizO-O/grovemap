<?php
namespace App\Http\Controllers;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\Hash;
use Illuminate\Validation\Rules\Password;
class ProfileController extends Controller {
 public function edit(){return view('profile');}
 public function changePassword(Request $request){
  $data=$request->validate(['current_password'=>$request->user()->must_change_password ? ['exclude'] : ['required','current_password:web'],'password'=>['required','confirmed',Password::min(12)->mixedCase()->numbers()]]);
  if(Hash::check($data['password'],$request->user()->password))throw \Illuminate\Validation\ValidationException::withMessages(['password'=>'Choose a password different from your current password.']);
  $forced=$request->user()->must_change_password;
  $request->user()->update(['password'=>Hash::make($data['password']),'must_change_password'=>false]);
  $request->session()->regenerate();$request->session()->put('gm_password_fingerprint',hash('sha256',$request->user()->getAuthPassword()));
  if($forced)return redirect()->route('dashboard')->with('success','Your password was changed.');
  return back()->with('success','Your password was changed.');
 }
}
