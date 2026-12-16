<?php
namespace App\Models;
use Illuminate\Database\Eloquent\Model;
class Payment extends Model {
 protected $fillable=['payment_account_id','paid_at','amount','method','reference_number','entry_type','status','idempotency_key','notes','recorded_by','reversed_at','reversed_by','reversal_reason','source','gateway_payment_id','normalized_or','transaction_number','posted_at','replaces_payment_id'];
 protected function casts():array{return ['paid_at'=>'date','amount'=>'decimal:2','reversed_at'=>'datetime','posted_at'=>'datetime'];}
 public function account(){return $this->belongsTo(PaymentAccount::class,'payment_account_id');}
 public function cashier(){return $this->belongsTo(User::class,'recorded_by');}
 public function replacement(){return $this->hasOne(self::class,'replaces_payment_id');}
 public function original(){return $this->belongsTo(self::class,'replaces_payment_id');}
 public function allocations(){return $this->hasMany(PaymentAllocation::class);}
 public function reversalRequests(){return $this->hasMany(PaymentReversalRequest::class);}
}
