<?php
namespace App\Console\Commands;
use App\Models\User;
use Illuminate\Console\Command;
use Illuminate\Support\Facades\Hash;

class BootstrapOwner extends Command {
 protected $signature='grovemap:bootstrap-owner';
 protected $description='Create the first Owner account interactively; no default password';
 public function handle():int {
  if(User::where('role','owner')->exists()){$this->error('An Owner already exists. Create further users through Employee Management.');return self::FAILURE;}
  $name=$this->ask('Owner name');$email=$this->ask('Owner email');$password=$this->secret('Secure password (minimum 12 characters)');
  if(!filter_var($email,FILTER_VALIDATE_EMAIL)||strlen((string)$password)<12){$this->error('Valid email and password with at least 12 characters required.');return self::FAILURE;}
  if(User::where('email',$email)->exists()){$this->error('Email already in use.');return self::FAILURE;}
  User::create(['name'=>$name,'email'=>$email,'password'=>Hash::make($password),'role'=>'owner','is_active'=>true]);
  $this->info('Owner created. No credentials were written to files.');return self::SUCCESS;
 }
}
