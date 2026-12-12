<?php
namespace Tests\Feature;

use App\Models\User;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Illuminate\Support\Facades\Hash;
use Tests\TestCase;

class PasswordVisibilityTest extends TestCase
{
    use RefreshDatabase;

    public function test_login_includes_independent_eye_button(): void
    {
        $this->get(route('login'))
            ->assertOk()
            ->assertSee('data-password-toggle', false)
            ->assertSee('aria-controls="password"', false)
            ->assertSee('password-visibility.js');
    }

    public function test_each_password_field_in_account_settings_has_own_eye_button(): void
    {
        $owner = User::create([
            'name' => 'Toril Owner',
            'email' => 'owner@example.test',
            'password' => 'OldPassword123!',
            'role' => 'owner',
        ]);

        $this->actingAs($owner)->get(route('profile.edit'))
            ->assertOk()
            ->assertSee('aria-controls="current_password"', false)
            ->assertSee('aria-controls="password"', false)
            ->assertSee('aria-controls="password_confirmation"', false)
            ->assertSee('password-visibility.js');
    }

    public function test_eye_buttons_do_not_change_password_validation_or_hashing(): void
    {
        $cashier = User::create([
            'name' => 'Toril Cashier',
            'email' => 'cashier@example.test',
            'password' => 'OldPassword123!',
            'role' => 'cashier',
        ]);

        $this->actingAs($cashier)->put(route('profile.password'), [
            'current_password' => 'OldPassword123!',
            'password' => 'NewPassword123!',
            'password_confirmation' => 'NewPassword123!',
        ])->assertRedirect();

        $this->assertTrue(Hash::check('NewPassword123!', $cashier->fresh()->password));
    }
}
