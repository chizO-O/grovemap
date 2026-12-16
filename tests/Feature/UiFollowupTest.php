<?php
namespace Tests\Feature;
use App\Models\User;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Illuminate\Support\Facades\Hash;
use Tests\TestCase;
class UiFollowupTest extends TestCase {
 use RefreshDatabase;
 public function test_first_password_change_does_not_require_temporary_password_again():void {
  $user=User::create(['name'=>'New Cashier','email'=>'new@example.test','password'=>'Temporary123!','role'=>'cashier','must_change_password'=>true]);
  $this->post(route('login.attempt'),['email'=>$user->email,'password'=>'Temporary123!'])->assertRedirect(route('profile.edit'));
  $this->get(route('profile.edit'))->assertOk()->assertDontSee('name="current_password"',false);
  $this->put(route('profile.password'),['password'=>'Temporary123!','password_confirmation'=>'Temporary123!'])->assertSessionHasErrors('password');
  $this->put(route('profile.password'),['password'=>'NewSecure123!','password_confirmation'=>'NewSecure123!'])->assertRedirect(route('dashboard'));
  $this->assertFalse($user->fresh()->must_change_password);$this->assertTrue(Hash::check('NewSecure123!',$user->fresh()->password));
  $this->put(route('profile.password'),['password'=>'AnotherSecure123!','password_confirmation'=>'AnotherSecure123!'])->assertSessionHasErrors('current_password');
 }
 public function test_inactive_login_requires_valid_credentials_before_disclosing_status():void {
  User::create(['name'=>'Inactive User','email'=>'inactive@example.test','password'=>'Temporary123!','role'=>'cashier','is_active'=>false]);
  $this->post(route('login.attempt'),['email'=>'inactive@example.test','password'=>'WrongPassword123!'])->assertSessionHasErrors(['email'=>'Invalid email or password.']);
  $this->post(route('login.attempt'),['email'=>'inactive@example.test','password'=>'Temporary123!'])->assertSessionHasErrors(['email'=>'This account is inactive. Please contact your administrator.']);
  $this->assertGuest();
 }
 public function test_employee_filter_and_structured_name_validation():void {
  $owner=User::create(['name'=>'Owner','email'=>'owner@example.test','password'=>'Temporary123!','role'=>'owner']);
  $this->actingAs($owner)->post(route('employees.store'),['first_name'=>'Maria','last_name'=>'Cruz','email'=>'maria@example.test','role'=>'admin'])->assertRedirect();
  $this->assertDatabaseHas('users',['first_name'=>'Maria','last_name'=>'Cruz','name'=>'Maria Cruz','role'=>'admin']);
  $this->get(route('employees.index',['q'=>'Maria','role'=>'admin','status'=>'active']))->assertOk()->assertSee('Maria Cruz')->assertDontSee('owner@example.test');
 }
}
