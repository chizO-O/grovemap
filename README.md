# GroveMAP — Fresh Real Estate Payment & Installment Monitoring System

**New codebase · New PostgreSQL schema · New payment-monitoring workflow**

This is a newly written Laravel 12 / Blade web application for SGRE Marketing. It is **not** a patch or modification of your previous GroveMAP code. It uses a new database schema and a GroveMAP-inspired green-and-white sidebar/dashboard layout.

The application starts **after an external property purchase has already been agreed**. It does not market, sell, reserve, or negotiate lots. Each registered purchased lot has an independent contract amount, due schedule, payment ledger, status, and balance.

> **LATEST UPDATE — Property/Development Grouping (Toril only).** The Payment Accounts sidebar opens a directory of actual named subdivisions/developments within Toril, each with its own buyer lot/payment accounts. Owner/Secretary first registers the property via **Add Property** and then selects it when creating a payment account. Toril remains the fixed location; it is **not** a property name. Existing named projects are backfilled automatically; old accounts with no known project appear in **Needs Property Assignment**. Read [`PROPERTY_GROUPING_UPDATE.md`](PROPERTY_GROUPING_UPDATE.md) before upgrading.

## Important delivery note

This ZIP contains the complete *application source code*, database migrations, styles, views and test source. It deliberately does **not** contain third-party Composer/NPM `vendor/` and `node_modules/` dependencies or production secrets. You must install the dependencies and create your **own new Supabase project** before running the app. These steps were **not executed in this build environment**, because Composer and Supabase credentials are unavailable. PHP syntax checks and standalone money checks were run locally; Laravel integration tests need to be run on your setup.

## 1 — Requirements

- PHP 8.2+ (8.3 or 8.4 recommended) with `pdo_pgsql`, `pgsql`, `openssl`, `mbstring`, `xml`, `ctype`, `fileinfo`, `tokenizer`, `filter` and `intl` as supported by your PHP build.
- Composer 2, Node.js 20+ and npm.
- A **new** Supabase account/project (or dedicated new PostgreSQL database).
- Laravel 12 dependencies installed using `composer install` (Laravel Breeze is listed as a development dependency; this project uses its own authorized-only Blade login flow).
- For tests with SQLite, the `pdo_sqlite` PHP extension.

Laravel 12 setup reference: https://laravel.com/docs/12.x/installation

## 2 — Create a fresh Supabase database

1. Go to https://supabase.com/dashboard and **create a NEW project**, distinct from the old GroveMAP project.
2. Under **Connect / Database**, copy the **session pooler** PostgreSQL connection details (host, port, database, pooler username and database password). Copy the values exactly as provided by your new project.
3. Do not copy the old database's tables or the old `.env` file.
4. Supabase dashboard's project URL and service-role key are **not required** for this app: Laravel connects directly to PostgreSQL over SSL.
5. Leave the new DB unpopulated. `php artisan migrate --seed` creates the **new** schema and the single Toril branch location.

> Do not commit `.env`, passwords or service-role keys. This app has **no online payment gateway**. It records externally received payments only.

## 3 — Install and configure (Windows PowerShell)

Unzip the project, open it in **VS Code**, then open a terminal in its root (the folder that contains `artisan`).

```powershell
composer install
Copy-Item .env.example .env
```

Update your **new project's** `.env`:

```ini
DB_CONNECTION=pgsql
DB_HOST=YOUR_NEW_PROJECT_SESSION_POOLER_HOST
DB_PORT=5432
DB_DATABASE=postgres
DB_USERNAME=YOUR_NEW_PROJECT_POOLER_USERNAME
DB_PASSWORD=YOUR_NEW_DATABASE_PASSWORD
DB_SSLMODE=require
APP_URL=http://127.0.0.1:8000
APP_TIMEZONE=Asia/Manila
SESSION_DRIVER=file
CACHE_STORE=file
```

Your Supabase host and username must come from the **new project's** connection settings. Port may vary; use the value that Supabase actually gives you.

Then run:

```powershell
php artisan key:generate
php artisan migrate --seed
php artisan grovemap:bootstrap-owner
npm install
npm run build
php artisan serve
```

When you run `grovemap:bootstrap-owner`, enter a **real name, new email, and a strong password of at least 12 characters**. No default admin password is bundled. Visit http://127.0.0.1:8000 and log in as Owner. Create a **Secretary / Admin** and **Cashier** in Employee Management. Log in as Owner or Secretary to register buyers and payment accounts.

On macOS/Linux, instead of `Copy-Item`, run `cp .env.example .env`.

**If Supabase says “could not translate host name”:** check the host and project ref, and verify you copied the actual host rather than the placeholder string. **If “could not find driver”:** enable `pdo_pgsql` in the `php.ini` used by your PHP CLI.

## 4 — Roles and workflow

| Role | Main capability | Restrictions |
| --- | --- | --- |
| **Secretary / Admin** | Register buyers; encode Toril lot details, agreement amount and payment terms; generate schedules; manage employees | Cannot post new collected payments, reverse posted receipts, or manually mark fully paid |
| **Cashier** | Search accounts; post actual received payments; track installments, overdue and collections; request payment reversal | Cannot edit purchase price, manage staff, import historical amounts or approve reversals |
| **Owner** | Register and edit buyers; create Toril payment accounts; view all dashboards/reports; import verified legacy payment history/opening paid amount; approve/reject reversal requests; bootstrap employee setup | Cannot post an ordinary new collection (only Cashier can) |
| **Buyer** | View only their linked lots, payment history, installment schedules, balances, status and print statement | Cannot access another buyer's records or any modification/reporting operations |

**Normal operational process:**

1. **Offline:** SGRE Marketing and buyer complete purchase agreement outside GroveMAP.
2. **Owner or Secretary:** Register buyer; optionally create a secure buyer login.
3. **Owner or Secretary:** Add the correct property/subdivision in the Toril property directory, if not already registered. Create a **separate payment account for each purchased lot**, selecting that property, and entering block, lot, area, optional company contract/document reference, agreed amount and payment terms.
4. **System:** Generate spot-cash or monthly schedule. Agreed down payment **does not** count as paid until Cashier posts it.
5. **Cashier:** Open buyer account → Record Payment → enter actual date, amount, receipt, and method. Amount cannot exceed outstanding balance.
6. **System:** Allocate funds earliest-due first; update total paid, remaining balance, and status automatically.
7. **Owner:** Track collections, outstanding, overdue accounts and reports. Approve/reject requested reversal of an incorrect receipt.
8. **Buyer:** Sign in to see only their account(s) and print their statement.

## 5 — Financial integrity

- Stores `DECIMAL(15,2)` money in PostgreSQL; computes with **integer cents** (not binary floating point).
- **Unpaid:** zero posted payment amount. **Partially Paid:** some paid, outstanding > 0. **Fully Paid:** amount paid equals contract.
- **Overdue** is independent: one or more due schedule entries have an unpaid portion after their due date.
- Installment rounding difference is added to the last payment obligation.
- An agreed down payment is **never** treated as a collected receipt.
- Unique submission UUIDs and receipt constraints guard against accidental duplicate payments.
- DB transaction + account row lock prevent concurrent overpayment races.
- Payment entries are immutable through UI. Cashier requests reversals; Owner decides; reversed entries remain in history; valid remaining receipts are reallocated to the earliest unpaid installments.
- Imported **historical / opening-balance payments** reconcile the buyer's balance but are not counted as fresh cash collection in period reports.
- All critical payment actions record who did what in `payment_audit_logs`.

## 6 — Database design

Fresh database tables created through Laravel migrations:

`users`, `buyers`, `locations` (Toril only), `payment_accounts`, `installment_schedules`, `payments`, `payment_allocations`, `payment_reversal_requests`, `payment_audit_logs`, `password_reset_tokens`, `sessions` (plus Laravel's `migrations`).

See [docs/DATABASE_DESIGN.md](docs/DATABASE_DESIGN.md) for relationships and constraints. The location table is retained only as a fixed reference to Toril, not as an editable branch directory.

## 7 — Run checks and tests

```powershell
php artisan route:list
php artisan migrate:status
php artisan test
npm run build
```

`php artisan test` needs `pdo_sqlite` for the included in-memory database tests. **Tests have not been executed against a live Laravel instance in this delivery.** Test source includes permission checks, duplicate submissions, balance computations, overdue, rounding, spot-cash, reversal reallocation and buyer isolation.

Manual acceptance test:

1. Log in as **Owner or Secretary**; register two buyers.
2. Create two separate payment accounts for the same buyer: e.g. ₱120,000 / 12 months and ₱50,000 spot cash; verify separate schedules.
3. Confirm before any payment: **Unpaid**, zero collected and full outstanding.
4. Log in as **Cashier** and record ₱10,000 toward first account. Confirm **Partially Paid**, ₱110,000 balance, and first month settled.
5. Submit same form a second time with the same idempotency key: it must not create another payment.
6. Try recording a payment exceeding the remaining balance: it must be rejected.
7. Inspect a previous due date after its due day: status remains **Partially Paid** *and* may be **Overdue**.
8. Request correction of an incorrect receipt; Owner reviews and approves; original entry remains **Reversed**.
9. Log in as Buyer and confirm they **cannot** open another buyer's account URL.
10. Import an old paid amount as **Owner**; confirm it reduces outstanding but does not appear in today's regular collections.

## 8 — Production checklist

- Configure valid HTTPS `APP_URL`, set `APP_ENV=production`, `APP_DEBUG=false` and `SESSION_SECURE_COOKIE=true`.
- Do not share the initial passwords in chats or screenshots; each user should immediately change theirs using **My Profile**.
- Use a reliable process/web server, secure environment variables, database backups and role-separated Supabase permissions.
- Configure a supported mail provider if automated password delivery/reset emails are later implemented. Password reset email workflows are **not included** in the current project.
- The built-in dashboard calculates detailed snapshots for current records. For very large datasets, replace whole-account dashboard loading with preaggregated SQL/materialized views.
- External purchase agreements and payment proof must be validated by employees outside this app.

## UI

- Laravel Blade views under `resources/views/`, no React/Vue/Inertia.
- Green-and-white modern **GroveMAP-inspired** dashboard with sidebar navigation, four summary cards, six-month collection chart, status visualization, tables and print views.
- Tailwind 4 is provided as a Vite build dependency; `public/assets/grovemap.css` is bundled as a CSS fallback and full branded dashboard styling. Views remain usable without a running Vite development server.
- `docs/UI_PREVIEW.html` is a **design-only illustration with sample data**. Actual application views query the new database and do not use sample financial records.

## Scope intentionally excluded

Property marketplace/listings, lot inventory availability, reservations, agent chat, sale/negotiation workflow, CTS authoring, online card/bank payments, payroll, commissions and full ERP/accounting features.

## Toril-only scope & corrected Owner permissions

This updated release serves **SGRE Marketing - Toril Branch only**. Owner and Secretary/Admin may register/edit buyers and create payment accounts; the Cashier alone posts ordinary new collections. There is no location management form or location selector, and no other cities are seeded. See [TORIL_BRANCH_PATCH.md](TORIL_BRANCH_PATCH.md) for upgrade instructions if you already installed the previous ZIP.


## October 25, 2026 – Short Buyer IDs and optional company document number

- Buyer IDs now appear as `BUY-0001`, `BUY-0002` and so on. Their numeric suffix derives from the database ID. IDs are unique but **do not necessarily represent uninterrupted numbering** if records are deleted or rolled back.
- The existing buyer codes are converted to this format by a **new non-destructive migration**. Old buyer codes are retained as `legacy_buyer_code` so older document references remain searchable; still back up the database before deploying.
- **Company Contract / Document No.** is now optional. Only fill it in when SGRE already assigns its own document number to the purchase paperwork.
- GroveMAP still automatically assigns a unique internal Payment Account ID, even when the optional company document number is blank.
- Existing accounts, payments, schedules and audit records are kept. Do not use `migrate:fresh`.
- After replacing project files, run `php artisan optimize:clear` then `php artisan migrate`.
- If the project uses a shared/live database, make a backup before applying the buyer code renumbering. The previous codes remain in a separate `legacy_buyer_code` column and can still be used in Buyer Management search.


## Consolidated Toril release — password eye buttons

This ZIP also includes all previous Toril-only, Owner/Secretary access, shorter Buyer ID, and optional company document-number changes. See [COMPLETE_UPDATE_HISTORY.md](COMPLETE_UPDATE_HISTORY.md).

- **Login:** An eye button beside the password allows staff and buyers to temporarily show or hide what they typed.
- **My Profile → Change password:** Independent eye buttons for Current password, New password, and Confirm new password.
- **Accessible:** The button is keyboard-usable, has a changing Show/Hide label for screen readers, and is `type="button"` so it will not submit the form.
- **Privacy:** Fields start hidden on every page load; the toggle runs only in the browser and does not alter backend validation or hashing. Keep passwords hidden in shared or public spaces.
- The JavaScript is included directly from `public/assets/password-visibility.js`, so it does **not** require an npm/Vite build just to enable the eye buttons.
- If updating an existing install, back up your database and files, then run `php artisan optimize:clear` and `php artisan migrate`. Do not run `migrate:fresh`. Hard-refresh the browser after applying new CSS and JavaScript.
