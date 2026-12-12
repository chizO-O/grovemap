<?php
namespace Tests\Feature;

use App\Models\User;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Tests\TestCase;

class RoleDefaultRegressionTest extends TestCase
{
    use RefreshDatabase;

    public function test_users_created_without_explicit_status_are_active_immediately(): void
    {
        $owner = User::create([
            'name' => 'Toril Owner',
            'email' => 'toril-owner@example.test',
            'password' => 'Password123!',
            'role' => 'owner',
        ]);

        $this->assertTrue($owner->is_active);
        $this->assertTrue($owner->fresh()->is_active);
        $this->actingAs($owner)->get(route('buyers.create'))->assertOk();
        $this->actingAs($owner)->get(route('profile.edit'))->assertOk();
    }

    public function test_disabled_user_is_still_blocked_from_sensitive_pages(): void
    {
        $cashier = User::create([
            'name' => 'Disabled Cashier',
            'email' => 'disabled-cashier@example.test',
            'password' => 'Password123!',
            'role' => 'cashier',
            'is_active' => false,
        ]);

        $this->assertFalse($cashier->is_active);
        $this->actingAs($cashier)->get(route('profile.edit'))->assertForbidden();
        $this->actingAs($cashier)->get(route('dashboard'))->assertForbidden();
    }

    public function test_active_cashier_can_open_profile_but_cannot_register_buyers(): void
    {
        $cashier = User::create([
            'name' => 'Toril Cashier',
            'email' => 'toril-cashier@example.test',
            'password' => 'Password123!',
            'role' => 'cashier',
        ]);

        $this->actingAs($cashier)->get(route('profile.edit'))->assertOk();
        $this->actingAs($cashier)->get(route('buyers.create'))->assertForbidden();
    }
}
