<?php
use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\DB;
use Illuminate\Support\Facades\Schema;
use App\Services\ReceiptReference;

return new class extends Migration {
 public function up(): void {
  // Preflight before any schema changes: never silently renumber historical receipts.
  $seen=[];
  foreach(DB::table('payments')->where('source','!=','online')->orderBy('id')->cursor() as $row){
   $key=ReceiptReference::normalize($row->reference_number);
   if(isset($seen[$key])) throw new RuntimeException('Duplicate normalized receipt on payments '.$seen[$key].' and '.$row->id.'. Resolve historical conflicts before migration.');
   $seen[$key]=$row->id;
  }
  Schema::table('payments',function(Blueprint $t){
   $t->string('normalized_or')->nullable()->unique();
   $t->string('transaction_number')->nullable()->unique();
   $t->timestamp('posted_at')->nullable();
  });
  DB::table('payments')->orderBy('id')->chunkById(500,function($rows){
   foreach($rows as $row){
    DB::table('payments')->where('id',$row->id)->update([
     'normalized_or'=>$row->source==='online'?null:ReceiptReference::normalize($row->reference_number),
     'transaction_number'=>'TXN-'.substr($row->created_at ?? $row->paid_at,0,4).'-'.str_pad((string)$row->id,6,'0',STR_PAD_LEFT),
     'posted_at'=>$row->entry_type==='regular'?$row->created_at:null,
    ]);
   }
  });
 }
 public function down(): void {
  Schema::table('payments',function(Blueprint $t){
   $t->dropUnique(['normalized_or']);$t->dropUnique(['transaction_number']);
   $t->dropColumn(['normalized_or','transaction_number','posted_at']);
  });
 }
};
