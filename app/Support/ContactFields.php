<?php
namespace App\Support;
use Illuminate\Http\Request;
use Illuminate\Validation\Rule;
class ContactFields {
 public static function names(Request $request):array {
  $data=$request->validate(['first_name'=>'required|string|max:75','last_name'=>'required|string|max:75','middle_initial'=>['nullable','regex:/^\p{L}$/u'],'suffix'=>['nullable',Rule::in(['Jr.','Sr.','II','III','IV','V'])]]);
  $data['middle_initial']=isset($data['middle_initial'])?mb_strtoupper($data['middle_initial']):null;
  $data['suffix']=$data['suffix']??null;
  $data['name_needs_review']=false;
  return $data;
 }
 public static function display(array $data):string {return implode(' ',array_filter([$data['first_name'],$data['middle_initial']? $data['middle_initial'].'.':null,$data['last_name'],$data['suffix']]));}
 public static function address(Request $request):array {
  $data=$request->validate(['address_line_1'=>'required|string|max:255','address_line_2'=>'nullable|string|max:255','barangay'=>'required|string|max:100','province'=>'required|string|max:100','city'=>'required|string|max:100','zip_code'=>['required','regex:/^\d{4}$/D']]);
  $data['address_line_2']=$data['address_line_2']??null;return $data;
 }
}
