# GroveMAP Toril Branch — fixes (October 2026)

This replacement package fixes the three reported problems in the earlier ZIP:

1. `@method('PATCH')` printed next to Disable: the employee template now puts `@csrf` and `@method('PATCH')` on separate lines, correctly rendering Laravel's hidden `_method` form field. **Disable** deactivates an employee's login (`is_active=false`); it does not delete the employee or payment history.
2. Owner 403 registering a buyer: routes now allow **Owner and Secretary/Admin** to register/edit buyers, enable buyer logins, and create payment accounts. Only the **Cashier** records ordinary new collections. The Owner continues to import historical balances and approve payment reversals.
3. Removed the editable **System locations** module. GroveMAP now operates for **SGRE Marketing - Toril Branch only**. Every new payment account is assigned to the `Toril` location server-side (even when a non-Toril `location_id` is submitted). It still records subdivision/project, phase, block, lot, and address. Collection reports, dashboards, account lists, audit logs and transaction history are Toril-scoped.

## Update existing installation without deleting data

1. Back up your local project code and new Supabase database.
2. Copy the updated project source from this ZIP over the existing project **without overwriting your `.env`**, `vendor/`, or `node_modules/`. If you already customized the app, merge the source changes instead of blindly replacing them.
3. From the project root run:

```bash
php artisan optimize:clear
php artisan migrate
php artisan db:seed
php artisan route:list
php artisan test
```

No destructive schema migrations were added. **Do not run `migrate:fresh`** on a database with real records. If Kidapawan/Kapalong were seeded in the previous version, those old `locations` rows are deliberately left intact to avoid data loss, but they no longer appear in the new UI or as selectable locations. If other-branch payment accounts already exist, they are **not deleted** and are excluded from Toril-scoped views; review them separately before deciding whether to archive/migrate them.

## Manual test

- Owner logs in → Buyer Management → Register Buyer → creates buyer successfully.
- Owner opens that buyer → Edit Details / New Payment Account → creates a Spot Cash account (Toril preassigned).
- Cashier logs in → can record ordinary payments, but gets 403 when manually trying buyer registration URLs.
- Employee Management → displays Disable / Activate only, not the Blade `@method('PATCH')` directive. Disabling an employee prevents the employee from logging in.
- Employee Management → no System locations form. Payment Account creation / reports → no location chooser.

PHP syntax and source-level checks have been run for this package; the full PHPUnit/Laravel integration suite requires Composer dependencies and a database connection (or PDO SQLite) on your machine.
