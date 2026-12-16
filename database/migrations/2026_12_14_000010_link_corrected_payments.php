<?php
use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;
return new class extends Migration {
 public function up():void {Schema::table('payments',function(Blueprint $t){$t->foreignId('replaces_payment_id')->nullable()->unique()->constrained('payments');});}
 public function down():void {Schema::table('payments',function(Blueprint $t){$t->dropForeign(['replaces_payment_id']);$t->dropUnique(['replaces_payment_id']);$t->dropColumn('replaces_payment_id');});}
};
