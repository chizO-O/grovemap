<?php
namespace App\Http\Middleware;
use Closure;
use Illuminate\Http\Request;
class RequirePasswordChange {
 public function handle(Request $request,Closure $next){
  $user=$request->user();$fingerprint=$request->session()->get('gm_password_fingerprint');
  if($user && (($fingerprint!==null && !hash_equals(hash('sha256',$user->getAuthPassword()),$fingerprint)) || ($user->must_change_password && $fingerprint===null)) && !$request->routeIs('logout')){\Illuminate\Support\Facades\Auth::logout();$request->session()->invalidate();$request->session()->regenerateToken();return redirect()->route('login')->withErrors(['email'=>'Please sign in again with your current credentials.']);}
  if($request->user()?->must_change_password&&!$request->routeIs('profile.edit','profile.password','logout'))return redirect()->route('profile.edit');
  $response=$next($request);if($request->session()->has('new_login'))$response->headers->set('Cache-Control','no-store, private');return $response;
 }
}
