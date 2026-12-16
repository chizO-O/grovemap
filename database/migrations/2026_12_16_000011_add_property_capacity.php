<?php
use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;
return new class extends Migration {
 public function up():void {Schema::table('property_projects',function(Blueprint $t){$t->string('property_type')->nullable();$t->unsignedInteger('block_count')->nullable();$t->unsignedInteger('lots_per_block')->nullable();$t->unsignedInteger('lot_count')->nullable();$t->decimal('total_area',12,2)->nullable();$t->string('district')->nullable();});}
 public function down():void {Schema::table('property_projects',fn(Blueprint $t)=>$t->dropColumn(['property_type','block_count','lots_per_block','lot_count','total_area','district']));}
};
