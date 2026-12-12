<?php
use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;

return new class extends Migration {
 public function up(): void {
  Schema::create('buyers',function(Blueprint $t) {
   $t->id();$t->foreignId('user_id')->unique()->nullable()->constrained('users')->nullOnDelete();
   $t->string('buyer_code')->unique();$t->string('full_name');$t->string('email')->nullable();$t->string('phone')->nullable();
   $t->text('address')->nullable();$t->date('registered_at');$t->text('notes')->nullable();
   $t->foreignId('created_by')->constrained('users');$t->timestamps();
  });
  Schema::create('payment_accounts',function(Blueprint $t) {
   $t->id();$t->string('account_code')->unique();$t->foreignId('buyer_id')->constrained('buyers');
   $t->foreignId('location_id')->constrained('locations');$t->string('project_name')->nullable();$t->string('phase')->nullable();
   $t->string('block_number');$t->string('lot_number');$t->decimal('lot_area',12,2)->nullable();
   $t->text('property_description')->nullable();$t->string('contract_reference')->unique();$t->date('agreement_date');
   $t->decimal('contract_amount',15,2);$t->enum('payment_type',['spot_cash','installment']);
   $t->decimal('down_payment',15,2)->default(0);$t->date('down_payment_due_date')->nullable();
   $t->unsignedInteger('installment_months')->nullable();$t->date('first_due_date');
   $t->date('activated_at');$t->text('notes')->nullable();
   $t->foreignId('created_by')->constrained('users');$t->timestamps();
   $t->index(['location_id','payment_type']);$t->index('buyer_id');
  });
  Schema::create('installment_schedules',function(Blueprint $t) {
   $t->id();$t->foreignId('payment_account_id')->constrained('payment_accounts');
   $t->unsignedInteger('sequence');$t->date('due_date');$t->decimal('amount',15,2);
   $t->string('kind')->default('installment');$t->timestamps();
   $t->unique(['payment_account_id','sequence']);$t->index('due_date');
  });
 }
 public function down():void {Schema::dropIfExists('installment_schedules');Schema::dropIfExists('payment_accounts');Schema::dropIfExists('buyers');}
};
