<?php
namespace App\Http\Middleware;
use Closure;
use Illuminate\Http\Request;
class NormalizeMoney {
 public function handle(Request $request, Closure $next){
  foreach(['amount','contract_amount','down_payment','min_amount','max_amount','lot_area','installment_months','total_area','block_count','lots_per_block','lot_count','area','rate'] as $key){
   $value=$request->input($key);
   if(is_string($value)&&preg_match('/^\d{1,3}(?:,\d{3})+(?:\.\d{1,2})?$/D',$value))$request->merge([$key=>str_replace(',','',$value)]);
  }
  return $next($request);
 }
}
