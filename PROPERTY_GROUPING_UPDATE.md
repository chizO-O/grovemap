# GroveMAP Toril — Property / Development Directory Update

## Why the change?

**Toril is the branch/location, not the subdivision.** A distinct subdivision or project name groups payment accounts for purchased lots in that project. No online purchasing, reservations, property inventories, or real estate selling are added.

## Navigation

`Payment Accounts` → **property cards** → **property-specific account table** → **buyer payment account**.

For example, using fictitious names for illustration only:

```text
SGRE Marketing — Toril Branch
├── Example Development Alpha
│   ├── Block 2 / Lot 3 → Buyer 1 → Payment Account ACC-...
│   └── Block 2 / Lot 4 → Buyer 2 → Payment Account ACC-...
├── Example Development Beta
│   └── Block 1 / Lot 1 → Buyer 3 → Payment Account ACC-...
└── Needs Property Assignment
    └── Older accounts with no project/subdivision name
```

The actual property names come from SGRE's records; none are fabricated or preloaded by the application.

## New/updated features

- `property_projects` table stores each subdivision or development within Toril (name, optional address, optional details).
- `payment_accounts.property_project_id` relates each purchased lot to its project. A project's payment accounts have independent buyers, schedules, posted payments, and balances.
- **Owner/Secretary:** Add and edit property details. Register a buyer's payment account against an existing property; select a property from a dropdown, then enter the phase/block/lot. Correct an older account's property classification, recording the change in payment audit logs.
- **Cashier:** Browse properties and inspect accounts; Cashier cannot change property classification or register properties.
- **Buyer:** See only properties that contain their own accounts; cannot list other buyers' property-specific account details.
- **Reports:** Filter by property and show actual project names instead of displaying Toril as the property name.
- **Cards:** Count of accounts, overdue count, paid/credited total, and outstanding balance by property.
- No branch-management or property-stock/inventory functionality has been introduced.

## Existing account migration (IMPORTANT)

Migration `2026_10_25_000005_create_property_developments_and_link_accounts.php`:

1. Adds `property_projects` and a nullable project FK on `payment_accounts`.
2. Reuses previously stored `project_name` entries (case-insensitively) to create projects and link accounts.
3. Does **not** assume that the generic word `Toril` is a project name.
4. Retains existing accounts without project names under **Needs Property Assignment**, rather than guessing.
5. Does not modify payments, installments, contract amounts, buyers, or account IDs.

Older accounts that lack project data can be assigned from Account Details by the Owner/Secretary. Reclassification is audited and changes no financial entries.

## Upgrading from the prior Toril ZIP

Back up your database and project first, retain `.env` credentials and installed dependencies, replace application source files, and run from the folder containing `artisan`:

```powershell
php artisan optimize:clear
php artisan migrate
php artisan test
php artisan serve
```

**Never run** `php artisan migrate:fresh` or `php artisan db:wipe` against your existing payment data.

Workflow: Owner/Secretary opens **Payment Accounts** → **+ Add Property**; creates the real subdivision/development name → opens **New Payment Account** and selects the property. From existing accounts with no named subdivision, use **Needs Property Assignment** → account details → **Assign This Account to a Property**.

## Testing and deployment caveat

Source is packaged without `vendor/`, `node_modules/`, `.env`, or database credentials. Validate with `php artisan test` in your installed Laravel environment. The changes were checked by standalone PHP lint and monetary smoke tests in the packaging environment; the full Laravel/database suite was not available there.
