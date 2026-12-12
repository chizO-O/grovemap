<?php
namespace App\Http\Controllers;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\Hash;
use Illuminate\Validation\Rules\Password;
class ProfileController extends Controller {
 public function edit(){return view('profile');}
 public function changePassword(Request $request){
  $data=$request->validate(['current_password'=>['required','current_password:web'],'password'=>['required','confirmed',Password::min(12)->mixedCase()->numbers()]]);
  $request->user()->update(['password'=>Hash::make($data['password'])]);
  return back()->with('success','Your password was changed.');
 }
}
