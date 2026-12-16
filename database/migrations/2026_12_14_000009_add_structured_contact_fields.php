<?php
use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\DB;
use Illuminate\Support\Facades\Schema;
return new class extends Migration {
 public function up():void {
  foreach(['users','buyers'] as $table){
   Schema::table($table,function(Blueprint $t){foreach(['first_name','last_name','middle_initial','suffix'] as $field)$t->string($field)->nullable();$t->boolean('name_needs_review')->default(false);});
   DB::table($table)->orderBy('id')->chunkById(200,function($rows)use($table){foreach($rows as $row){$name=trim($table==='users'?$row->name:$row->full_name);$parts=preg_split('/\s+/u',$name);$last=count($parts)>1?array_pop($parts):null;DB::table($table)->where('id',$row->id)->update(['first_name'=>implode(' ',$parts),'last_name'=>$last,'name_needs_review'=>true]);}});
  }
  Schema::table('buyers',function(Blueprint $t){foreach(['address_line_1','address_line_2','barangay','province','city','zip_code'] as $field)$t->string($field, $field==='address_line_1'?2000:255)->nullable();});
  DB::table('buyers')->update(['address_line_1'=>DB::raw('address')]);
  foreach(['property_projects','payment_accounts'] as $table){Schema::table($table,function(Blueprint $t){$t->string('street_name')->nullable();$t->string('barangay')->nullable();$t->string('city')->default('Davao City');});}
 }
 public function down():void {
  foreach(['property_projects','payment_accounts'] as $table)Schema::table($table,fn(Blueprint $t)=>$t->dropColumn(['street_name','barangay','city']));
  Schema::table('buyers',fn(Blueprint $t)=>$t->dropColumn(['address_line_1','address_line_2','barangay','province','city','zip_code']));
  foreach(['users','buyers'] as $table)Schema::table($table,fn(Blueprint $t)=>$t->dropColumn(['first_name','last_name','middle_initial','suffix','name_needs_review']));
 }
};
