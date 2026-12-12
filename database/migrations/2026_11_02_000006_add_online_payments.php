<?php
use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;

return new class extends Migration {
 public function up():void {
  // Existing payments stay 'manual'. Online payments are marked so reports/UI can tell them apart.
  Schema::table('payments',function(Blueprint $t){
   $t->string('source')->default('manual');
   $t->string('gateway_payment_id')->nullable()->unique();
  });

  // One row per "Pay Online" click. The ledger is only touched when the payment gateway's (Xendit) verified callback says it was paid.
  Schema::create('online_payment_attempts',function(Blueprint $t){
   $t->id();
   $t->foreignId('payment_account_id')->constrained('payment_accounts');
   $t->foreignId('initiated_by')->constrained('users');
   $t->string('reference_number')->unique();          // sent to the gateway as external_id, comes back in the callback
   $t->decimal('amount',15,2);                         // the installment amount to credit (excludes gateway fees)
   $t->string('status')->default('pending');           // pending | paid | needs_review | failed
   $t->string('checkout_session_id')->nullable()->unique(); // gateway checkout id (Xendit invoice id)
   $t->text('checkout_url')->nullable();
   $t->uuid('idempotency_key')->unique();             // reused as the ledger payment's idempotency key
   $t->foreignId('payment_id')->nullable()->constrained('payments')->nullOnDelete();
   $t->string('gateway_payment_id')->nullable();
   $t->string('method')->nullable();
   $t->timestamp('paid_at')->nullable();
   $t->text('review_reason')->nullable();
   $t->timestamps();
   $t->index(['status','created_at']);
  });
 }
 public function down():void {
  Schema::dropIfExists('online_payment_attempts');
  Schema::table('payments',function(Blueprint $t){$t->dropUnique(['gateway_payment_id']);$t->dropColumn(['source','gateway_payment_id']);});
 }
};
