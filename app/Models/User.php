<?php
namespace App\Models;
use Illuminate\Foundation\Auth\User as Authenticatable;
use Illuminate\Notifications\Notifiable;

class User extends Authenticatable {
 use Notifiable;
 // Mirror the database default. Eloquent-created users must be active immediately,
 // even before the model is refreshed from the database. Disabled users loaded
 // from storage retain their explicit false value.
 protected $attributes=['is_active'=>true];
 protected $fillable=['name','email','password','role','is_active'];
 protected $hidden=['password','remember_token'];
 protected function casts():array{return ['email_verified_at'=>'datetime','password'=>'hashed','is_active'=>'boolean'];}
 public function buyer(){return $this->hasOne(Buyer::class);}
 public function hasRole(string ...$roles):bool{return in_array($this->role,$roles,true);}
}
