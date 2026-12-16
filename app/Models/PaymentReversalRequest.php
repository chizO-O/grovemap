<?php
namespace App\Models;
use Illuminate\Database\Eloquent\Model;
class PaymentReversalRequest extends Model {
 protected $fillable=['payment_id','requested_by','reason','status','reviewed_by','reviewed_at','review_notes'];
 protected function casts():array{return ['reviewed_at'=>'datetime'];}
 public function payment(){return $this->belongsTo(Payment::class);}
 public function reviewer(){return $this->belongsTo(User::class,'reviewed_by');}
 public function requester(){return $this->belongsTo(User::class,'requested_by');}
}
