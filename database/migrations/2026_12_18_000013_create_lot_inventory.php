<?php
use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;
return new class extends Migration {
 public function up():void {Schema::create('property_lots',function(Blueprint $t){$t->id();$t->foreignId('property_project_id')->constrained()->cascadeOnDelete();$t->unsignedInteger('block');$t->unsignedInteger('plot');$t->decimal('area',12,2);$t->string('pricing');$t->decimal('rate',14,2);$t->decimal('price',14,2);$t->timestamps();$t->unique(['property_project_id','block','plot']);});}
 public function down():void {Schema::dropIfExists('property_lots');}
};
