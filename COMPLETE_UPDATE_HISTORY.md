# GroveMAP — Toril Branch: Consolidated Updates

This ZIP is the **complete source project**, not an incremental patch. It includes the original payment-monitoring application plus the updates requested afterward.

## Included updates

1. **Toril branch only.** All new buyer payment accounts use Toril. No System Locations management form. Lot details (subdivision/project, phase, block, lot, area, address) remain available.
2. **Owner and Secretary access.** Both can register and edit buyers and create their payment accounts. Cashier still records ordinary payments; role checks run on the server, not just in the navigation.
3. **Employee Disable button.** Cleanly rendered as a proper PATCH form to activate/deactivate employee login without deleting transaction history.
4. **Readable Buyer ID.** `BUY-0001`, `BUY-0002` and onward. Previously issued longer buyer codes are preserved as `legacy_buyer_code` and remain searchable.
5. **Optional company document number.** The Company Contract / Document No. field can be left blank; GroveMAP generates its own Payment Account ID.
6. **Show/hide password eye buttons.** On the login page and in My Profile > Change password (Current, New and Confirm). Each button operates independently, supports keyboard controls and screen readers, and does not submit forms. Server-side password rules remain unchanged.

## Apply to an EXISTING Toril project

- Back up the existing project files **and database**.
- Unzip this complete project, preserving the existing `.env` and any local data files.
- Replace application files as appropriate; do not overwrite your actual `.env` with `.env.example`.
- If using existing `vendor/` and `node_modules/`, keep those folders (they are not included in this ZIP).
- In the project folder, run:

```sh
php artisan optimize:clear
php artisan migrate
php artisan test
php artisan serve
```

**Do not run `php artisan migrate:fresh` or `php artisan db:wipe` on your real database.**

The show-password JavaScript and CSS are in `public/assets/`, so the eye buttons do not depend on running Vite during development. Refresh the browser with Ctrl+F5 after replacing files if the old styling is cached.

## New install

Read `README.md` for fresh Supabase, PHP, database, and owner setup. Creating a fresh Supabase database is an external setup step and is not done by opening this ZIP. Keep your Supabase connection credentials private.

## Manual checks

1. On Login, click the eye: the password becomes readable. Click again: it is hidden. Tab to the eye and use Enter or Space.
2. In My Profile, test all three eyes independently, then change the password. Confirm old-password checks and minimum-complexity rules still apply.
3. Owner and Secretary can register a buyer and payment account; Cashier cannot.
4. The buyer shows as `BUY-0001` (or a higher number depending on the database).
5. A payment account saves with Company Document No. left blank and is automatically assigned to Toril.
6. Verify the employee Disable control renders without raw Blade `@method(...)` text.

## Verification limits

Files were statically checked, but a live PHP/Laravel + Supabase workflow must be tested in the target environment with proper dependencies and a separate test database.


## Test repair: authorization 403 fix (October 25, 2026)

- User model now mirrors the existing database `is_active` default for immediately usable accounts created without an explicit status.
- Explicitly disabled accounts remain blocked.
- Buyer and account search SQL works in both PostgreSQL and SQLite.
- Added focused authorization regression tests. See `FIX_403_TEST_FAILURES.md`.

## Toril property-project categorization (October 25, 2026)

- Branch is Toril; actual property/development names are separate entities.
- Added property-development directory cards for Payment Accounts and project-specific drill-down lists.
- Added required development selection when registering new payment accounts.
- Added safe migration/backfill for older free-text names, with unassigned legacy accounts.
- Added Owner/Secretary property creation, editing, and audited payment account reassignment.
- Updated buyer view, dashboard, account details, payment form, payment history, statements, and collection report labels.
- Added filtering reports by property and a suite of property grouping/authorization tests.
- See PROPERTY_GROUPING_UPDATE.md for upgrade steps and notes.
