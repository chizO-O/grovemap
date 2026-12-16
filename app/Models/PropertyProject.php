<?php
namespace App\Models;
use Illuminate\Database\Eloquent\Model;
class PropertyProject extends Model {
 protected $fillable=['property_type','block_count','lots_per_block','lot_count','total_area','district','street_name','barangay','city','location_id','name','site_address','description','active','created_by'];
 protected function casts():array {return ['active'=>'boolean','total_area'=>'decimal:2'];}
 public function location(){return $this->belongsTo(Location::class);}
 public function accounts(){return $this->hasMany(PaymentAccount::class,'property_project_id');}
 public function scopeForToril($query){return $query->whereHas('location',fn($q)=>$q->where('name','Toril'));}
}
