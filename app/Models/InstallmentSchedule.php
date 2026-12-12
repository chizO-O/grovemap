<?php
namespace App\Models;
use Illuminate\Database\Eloquent\Model;
class InstallmentSchedule extends Model {
 protected $fillable=['payment_account_id','sequence','due_date','amount','kind'];
 protected function casts():array{return ['due_date'=>'date','amount'=>'decimal:2'];}
 public function account(){return $this->belongsTo(PaymentAccount::class,'payment_account_id');}
 public function allocations(){return $this->hasMany(PaymentAllocation::class);}
}
