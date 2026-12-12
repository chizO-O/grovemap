<?php
use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\DB;
use Illuminate\Support\Facades\Schema;

return new class extends Migration {
 public function up(): void {
  // Preserve existing accounts; allow blank references for new or existing purchases.
  Schema::table('payment_accounts',function(Blueprint $table){
   $table->string('contract_reference')->nullable()->change();
  });

  // Retain old buyer IDs for historical lookups and audit reconciliation.
  Schema::table('buyers',function(Blueprint $table){
   $table->string('legacy_buyer_code')->nullable()->unique();
  });

  // Convert old random-looking codes (for example BUY-XZY...) into BUY-0001 etc.
  // Two passes prevent unique-index collisions if codes were ever manually assigned.
  DB::table('buyers')->select('id','buyer_code')->orderBy('id')->chunkById(250,function($buyers){
   foreach($buyers as $buyer){
    $newCode='BUY-'.str_pad((string)$buyer->id,4,'0',STR_PAD_LEFT);
    if($buyer->buyer_code!==$newCode){
     DB::table('buyers')->where('id',$buyer->id)->update([
      'legacy_buyer_code'=>$buyer->buyer_code,
      'buyer_code'=>'RECODE-PENDING-'.str_pad((string)$buyer->id,12,'0',STR_PAD_LEFT),
     ]);
    }
   }
  });
  DB::table('buyers')->select('id')->orderBy('id')->chunkById(250,function($buyers){
   foreach($buyers as $buyer){
    DB::table('buyers')->where('id',$buyer->id)->update(['buyer_code'=>'BUY-'.str_pad((string)$buyer->id,4,'0',STR_PAD_LEFT)]);
   }
  });
 }

 public function down(): void {
  // Intentionally non-destructive: restoring random buyer IDs and enforcing non-null
  // contract references could invalidate references or newly created payment accounts.
 }
};
