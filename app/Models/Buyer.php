<?php
namespace App\Models;
use Illuminate\Database\Eloquent\Model;
class Buyer extends Model {
 protected $fillable=['user_id','buyer_code','full_name','email','phone','address','registered_at','notes','created_by'];
 protected function casts():array{return ['registered_at'=>'date'];}
 public function user(){return $this->belongsTo(User::class);}
 public function accounts(){return $this->hasMany(PaymentAccount::class);}
}
