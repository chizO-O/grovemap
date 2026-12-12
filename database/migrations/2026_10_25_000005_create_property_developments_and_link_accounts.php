<?php
use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\DB;
use Illuminate\Support\Facades\Schema;

return new class extends Migration {
 public function up(): void {
  // Developments are named subdivisions/sites INSIDE Toril. Lots remain account-level references.
  Schema::create('property_projects', function (Blueprint $table) {
   $table->id();
   $table->foreignId('location_id')->constrained('locations');
   $table->string('name',190);
   $table->string('site_address',255)->nullable();
   $table->text('description')->nullable();
   $table->boolean('active')->default(true);
   $table->foreignId('created_by')->nullable()->constrained('users')->nullOnDelete();
   $table->timestamps();
   $table->unique(['location_id','name']);
  });
  Schema::table('payment_accounts', function (Blueprint $table) {
   // Nullable to preserve already-recorded payment accounts without a known project name.
   $table->foreignId('property_project_id')->nullable()->constrained('property_projects')->restrictOnDelete();
   $table->index(['property_project_id','buyer_id']);
  });

  $torilId=DB::table('locations')->whereRaw('LOWER(name) = ?', ['toril'])->value('id');
  if (!$torilId) return;
  $byName=[];
  // Backfill from old project_name safely. NEVER treat the branch "Toril" as a project.
  DB::table('payment_accounts')->where('location_id',$torilId)->whereNotNull('project_name')
    ->orderBy('id')->chunkById(200, function ($accounts) use ($torilId,&$byName) {
     foreach ($accounts as $account) {
      $name=trim((string)$account->project_name);
      if ($name==='' || strtolower($name)==='toril') continue;
      $key=strtolower($name);
      if (!isset($byName[$key])) {
       $existing=DB::table('property_projects')->where('location_id',$torilId)
         ->whereRaw('LOWER(name) = ?',[$key])->value('id');
       $byName[$key]=$existing ?: DB::table('property_projects')->insertGetId([
         'location_id'=>$torilId,'name'=>$name,'active'=>true,
         'created_at'=>now(),'updated_at'=>now(),
       ]);
      }
      DB::table('payment_accounts')->where('id',$account->id)
        ->update(['property_project_id'=>$byName[$key]]);
     }
    });
 }
 public function down(): void {
  Schema::table('payment_accounts',function (Blueprint $table) {
   $table->dropForeign(['property_project_id']);
   $table->dropIndex(['property_project_id','buyer_id']);
   $table->dropColumn('property_project_id');
  });
  Schema::dropIfExists('property_projects');
 }
};
