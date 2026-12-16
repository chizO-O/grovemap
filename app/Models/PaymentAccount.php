<?php
namespace App\Models;
use Illuminate\Database\Eloquent\Model;
class PaymentAccount extends Model {
 protected $attributes=['down_payment'=>'0.00'];
 protected $fillable=['street_name','barangay','city','account_code','buyer_id','location_id','property_project_id','project_name','phase','block_number','lot_number','lot_area','property_description','contract_reference','agreement_date','contract_amount','payment_type','down_payment','down_payment_due_date','installment_months','first_due_date','activated_at','notes','created_by'];
 protected function casts():array{return ['contract_amount'=>'decimal:2','down_payment'=>'decimal:2','lot_area'=>'decimal:2','agreement_date'=>'date','first_due_date'=>'date','down_payment_due_date'=>'date','activated_at'=>'date'];}
 public function scopeForToril($query){return $query->whereHas('location',fn($location)=>$location->where('name','Toril'));}
 public function buyer(){return $this->belongsTo(Buyer::class);}
 public function location(){return $this->belongsTo(Location::class);}
 public function propertyProject(){return $this->belongsTo(PropertyProject::class,'property_project_id');}
 public function schedules(){return $this->hasMany(InstallmentSchedule::class)->orderBy('sequence');}
 public function payments(){return $this->hasMany(Payment::class);}
}
