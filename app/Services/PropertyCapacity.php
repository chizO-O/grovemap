<?php
namespace App\Services;
use App\Models\PropertyProject;
use Illuminate\Validation\ValidationException;
final class PropertyCapacity {
 public static function coordinates(PropertyProject $property,array $data):array {
  if(!$property->property_type)return $data;
  $fail=fn($key,$message)=>throw ValidationException::withMessages([$key=>$message]);
  $single=$property->property_type==='single_lot';
  if(!in_array($property->property_type,['single_lot','subdivision'],true)||$property->total_area===null||($single?(int)$property->lot_count<1:((int)$property->block_count<1||(int)$property->lots_per_block<1)))$fail('property_project_id','Property capacity is incomplete. Update the property details before registering another account.');
  $block=$single?'1':(string)($data['block_number']??'');$lot=(string)($data['lot_number']??'');
  foreach(['block_number'=>[$block,$single?1:$property->block_count],'lot_number'=>[$lot,$single?$property->lot_count:$property->lots_per_block]] as $key=>[$value,$max]){
   if(!ctype_digit($value)||(int)$value<1||(int)$value>$max)$fail($key,'Enter a number between 1 and '.number_format((int)$max).'.');
   $data[$key]=(string)(int)$value;
  }
  return $data;
 }
 public static function check(PropertyProject $property,array $data,?int $exclude=null):array {
  if(!$property->property_type)return $data;
  $data=self::coordinates($property,$data);
  $fail=fn($key,$message)=>throw ValidationException::withMessages([$key=>$message]);
  $single=$property->property_type==='single_lot';
  $block=$data['block_number'];$lot=$data['lot_number'];
  $area=(string)($data['lot_area']??'');
  if(!preg_match('/^\d+(?:\.\d{1,2})?$/D',$area)||Money::cents($area)<=0)$fail('lot_area','Enter a positive lot area in square meters (up to two decimal places).');
  $used=0;$count=0;$blockUsed=0;
  foreach($property->accounts()->when($exclude,fn($q)=>$q->where('id','!=',$exclude))->get(['block_number','lot_number','lot_area']) as $account){
   $count++;$sameBlock=$single||(ctype_digit((string)$account->block_number)&&(int)$account->block_number===(int)$block);
   if($sameBlock){$blockUsed++;if(ctype_digit((string)$account->lot_number)&&(int)$account->lot_number===(int)$lot)$fail('lot_number','This plot already has a payment account.');}
   if($account->lot_area===null)$fail('lot_area','An existing account has no recorded area. Review the property records before adding another account.');
   $used+=Money::cents($account->lot_area);
  }
  if($count>=($single?$property->lot_count:$property->block_count*$property->lots_per_block)||$blockUsed>=($single?$property->lot_count:$property->lots_per_block))$fail('lot_number','No available plots remain in this property or block.');
  if($used+Money::cents($area)>Money::cents($property->total_area))$fail('lot_area','The combined lot areas exceed the total property area.');
  $data['barangay']=$property->barangay;$data['city']='Davao City';
  $data['street_name']=$single?$property->street_name:($data['street_name']??null);
  if(!$single&&empty($data['street_name']))$fail('street_name','Enter the street name.');
  $data['property_description']=implode(', ',array_filter([$data['street_name'],$property->barangay,$property->district,'Davao City',$data['property_description']??null]));
  return $data;
 }
}
