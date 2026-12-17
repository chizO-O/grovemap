<?php
use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;
return new class extends Migration {
 public function up():void {Schema::table('buyers',function(Blueprint $t){$t->string('identity_type')->nullable();$t->text('identity_number')->nullable();$t->string('identity_path')->nullable();$t->timestamp('identity_verified_at')->nullable();$t->foreignId('identity_verified_by')->nullable()->constrained('users')->nullOnDelete();});}
 public function down():void {Schema::table('buyers',function(Blueprint $t){$t->dropConstrainedForeignId('identity_verified_by');$t->dropColumn(['identity_type','identity_number','identity_path','identity_verified_at']);});}
};
