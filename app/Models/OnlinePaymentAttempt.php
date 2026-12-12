<?php
namespace App\Models;
use Illuminate\Database\Eloquent\Model;
class OnlinePaymentAttempt extends Model {
 protected $fillable=['payment_account_id','initiated_by','reference_number','amount','status','checkout_session_id','checkout_url','idempotency_key','payment_id','gateway_payment_id','method','paid_at','review_reason'];
 protected function casts():array{return ['amount'=>'decimal:2','paid_at'=>'datetime'];}
 public function account(){return $this->belongsTo(PaymentAccount::class,'payment_account_id');}
 public function initiator(){return $this->belongsTo(User::class,'initiated_by');}
 public function payment(){return $this->belongsTo(Payment::class);}
}
