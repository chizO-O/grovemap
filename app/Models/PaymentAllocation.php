<?php
namespace App\Models;
use Illuminate\Database\Eloquent\Model;
class PaymentAllocation extends Model {
 protected $fillable=['payment_id','installment_schedule_id','amount'];
 protected function casts():array{return ['amount'=>'decimal:2'];}
 public function payment(){return $this->belongsTo(Payment::class);}
 public function installment(){return $this->belongsTo(InstallmentSchedule::class,'installment_schedule_id');}
}
