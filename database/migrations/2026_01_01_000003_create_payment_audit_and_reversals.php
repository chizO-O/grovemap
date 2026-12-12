<?php
use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;

return new class extends Migration {
 public function up():void {
  Schema::create('payments',function(Blueprint $t){
   $t->id();$t->foreignId('payment_account_id')->constrained('payment_accounts');
   $t->date('paid_at');$t->decimal('amount',15,2);$t->string('method');$t->string('reference_number');
   $t->enum('entry_type',['regular','historical','opening_balance'])->default('regular');
   $t->enum('status',['posted','reversed'])->default('posted');
   $t->uuid('idempotency_key')->unique();$t->text('notes')->nullable();
   $t->foreignId('recorded_by')->constrained('users');$t->timestamp('reversed_at')->nullable();
   $t->foreignId('reversed_by')->nullable()->constrained('users')->nullOnDelete();$t->text('reversal_reason')->nullable();
   $t->timestamps();$t->unique(['payment_account_id','method','reference_number'],'payment_receipt_unique');
   $t->index(['paid_at','entry_type','status']);
  });
  Schema::create('payment_allocations',function(Blueprint $t){
   $t->id();$t->foreignId('payment_id')->constrained('payments');$t->foreignId('installment_schedule_id')->constrained('installment_schedules');
   $t->decimal('amount',15,2);$t->timestamps();$t->unique(['payment_id','installment_schedule_id'],'unique_payment_installment');
  });
  Schema::create('payment_reversal_requests',function(Blueprint $t){
   $t->id();$t->foreignId('payment_id')->constrained('payments');$t->foreignId('requested_by')->constrained('users');
   $t->text('reason');$t->enum('status',['pending','approved','rejected'])->default('pending');
   $t->foreignId('reviewed_by')->nullable()->constrained('users');$t->timestamp('reviewed_at')->nullable();$t->text('review_notes')->nullable();$t->timestamps();
   $t->index(['status','payment_id']);
  });
  Schema::create('payment_audit_logs',function(Blueprint $t){
   $t->id();$t->foreignId('payment_account_id')->nullable()->constrained('payment_accounts');
   $t->foreignId('payment_id')->nullable()->constrained('payments');
   $t->foreignId('actor_id')->constrained('users');$t->string('action');$t->json('details')->nullable();$t->timestamps();
  });
 }
 public function down():void {Schema::dropIfExists('payment_audit_logs');Schema::dropIfExists('payment_reversal_requests');Schema::dropIfExists('payment_allocations');Schema::dropIfExists('payments');}
};
