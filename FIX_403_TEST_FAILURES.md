# GroveMAP: 403 Test Failure Correction (October 25, 2026)

This is the **complete, consolidated Toril-only project** including the previous buyer ID, optional external contract reference, Owner/Secretary permissions, and show-password updates.

## Root cause

The `users` database migration sets `is_active` to `true` by default, but Laravel's `User` model did not mirror this default. New users created directly in tests without an `is_active` argument remained `null` in memory. The `EnsureRole` middleware correctly blocked users where `is_active` was falsey, resulting in widespread 403s even for correct roles.

**Fix:** `app/Models/User.php` now declares `protected $attributes = ['is_active' => true];`. This preserves explicit disabled accounts and adds the matching Eloquent default.

## Additional correction

Buyer and account search formerly used PostgreSQL-specific `ILIKE`. These searches now use parameterized `LOWER(column) LIKE LOWER(?)`, compatible with both PostgreSQL and SQLite testing, while remaining case-insensitive.

## Preserved rules

- Single SGRE Marketing Toril branch; buyer payment accounts are assigned to Toril.
- Owner and Secretary/Admin register and edit buyers and create payment accounts.
- Cashier records ordinary new payments; Owner's payment-entry screen is **historical import only** and validates entry types server-side.
- Disabled accounts remain forbidden.
- Buyer IDs use `BUY-0001`, and the previous buyer identifier remains available for search.
- Company Contract / Document No. remains optional.
- Login and profile password fields have individual show/hide eye buttons.

## Apply to existing installation

1. Back up your code and Supabase database.
2. Replace application source with this consolidated project's source, retaining your existing `.env` and non-source dependencies (`vendor/`, `node_modules/`).
3. Run:

   ```sh
   php artisan optimize:clear
   php artisan migrate
   php artisan test
   php artisan serve
   ```

Do **not** use `migrate:fresh` on your real database. No new migration was needed for the 403 fix, because the database already defaults `is_active` to true.

## Verification status

Code syntax and static configuration checks were performed in the package build environment. Complete PHPUnit/Laravel database-backed tests could not be executed in that environment because Composer dependencies and PDO SQLite driver were unavailable. Execute `php artisan test` on your machine and share any remaining failure output.
