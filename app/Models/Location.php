<?php
namespace App\Models;
use Illuminate\Database\Eloquent\Model;
class Location extends Model {
 protected $fillable=['name','active'];
 protected function casts():array{return ['active'=>'boolean'];}
 public function propertyProjects(){return $this->hasMany(PropertyProject::class);}
 public function accounts(){return $this->hasMany(PaymentAccount::class);}
}
