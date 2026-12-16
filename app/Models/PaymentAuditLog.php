<?php
namespace App\Models;
use Illuminate\Database\Eloquent\Model;
class PaymentAuditLog extends Model {
 const UPDATED_AT=null;
 protected $fillable=['payment_account_id','payment_id','actor_id','action','details'];
 protected function casts():array{return ['details'=>'array'];}
 public function payment(){return $this->belongsTo(Payment::class);}
 public function actor(){return $this->belongsTo(User::class,'actor_id');}
 public function account(){return $this->belongsTo(PaymentAccount::class,'payment_account_id');}
}
