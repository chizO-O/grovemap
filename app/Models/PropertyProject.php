<?php
namespace App\Models;
use Illuminate\Database\Eloquent\Model;
class PropertyProject extends Model {
 protected $fillable=['location_id','name','site_address','description','active','created_by'];
 protected function casts():array {return ['active'=>'boolean'];}
 public function location(){return $this->belongsTo(Location::class);}
 public function accounts(){return $this->hasMany(PaymentAccount::class,'property_project_id');}
 public function scopeForToril($query){return $query->whereHas('location',fn($q)=>$q->where('name','Toril'));}
}
