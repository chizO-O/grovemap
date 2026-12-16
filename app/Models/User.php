<?php
namespace App\Models;
use Illuminate\Foundation\Auth\User as Authenticatable;
use Illuminate\Notifications\Notifiable;

class User extends Authenticatable {
 use Notifiable;
 // Mirror the database default. Eloquent-created users must be active immediately,
 // even before the model is refreshed from the database. Disabled users loaded
 // from storage retain their explicit false value.
 protected $attributes=['is_active'=>true,'must_change_password'=>false];
 protected $fillable=['first_name','last_name','middle_initial','suffix','name_needs_review','name','email','password','role','is_active','must_change_password'];
 protected $hidden=['password','remember_token'];
 protected function casts():array{return ['email_verified_at'=>'datetime','password'=>'hashed','is_active'=>'boolean','must_change_password'=>'boolean'];}
 public function buyer(){return $this->hasOne(Buyer::class);}
 public function hasRole(string ...$roles):bool{return in_array($this->role,$roles,true);}
}
