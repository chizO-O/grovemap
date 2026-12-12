# New GroveMAP database relationships

All tables are created in the **new Supabase PostgreSQL project** by `php artisan migrate --seed`.

```mermaid
erDiagram
    USERS ||--o| BUYERS : "may have buyer profile"
    USERS ||--o{ PAYMENTS : "records payments"
    USERS ||--o{ PAYMENT_AUDIT_LOGS : "performs actions"
    BUYERS ||--o{ PAYMENT_ACCOUNTS : "has distinct purchases"
    LOCATIONS ||--o{ PAYMENT_ACCOUNTS : "identifies site"
    PAYMENT_ACCOUNTS ||--|{ INSTALLMENT_SCHEDULES : "has due obligations"
    PAYMENT_ACCOUNTS ||--o{ PAYMENTS : "receives posted payments"
    PAYMENTS ||--o{ PAYMENT_ALLOCATIONS : "is allocated into"
    INSTALLMENT_SCHEDULES ||--o{ PAYMENT_ALLOCATIONS : "is settled through"
    PAYMENTS ||--o{ PAYMENT_REVERSAL_REQUESTS : "may be questioned by"
    PAYMENTS ||--o{ PAYMENT_AUDIT_LOGS : "is traced in"
    PAYMENT_ACCOUNTS ||--o{ PAYMENT_AUDIT_LOGS : "has history"
```

## Primary keys & important foreign keys

- `users.id`, `buyers.id`, `locations.id`, `payment_accounts.id`, `installment_schedules.id`, `payments.id`, `payment_allocations.id`, `payment_reversal_requests.id`, `payment_audit_logs.id`: primary keys.
- `buyers.user_id` → `users.id` (nullable and unique): a buyer profile can be linked to one Buyer login.
- `payment_accounts.buyer_id` → `buyers.id`: multiple distinct property obligations per buyer.
- `payment_accounts.location_id` → `locations.id`: fixed Toril branch reference (other options cannot be created from the UI).
- `installment_schedules.payment_account_id` → `payment_accounts.id`.
- `payments.payment_account_id` → `payment_accounts.id`; `payments.recorded_by` → `users.id`.
- `payment_allocations.payment_id` → `payments.id`; `payment_allocations.installment_schedule_id` → `installment_schedules.id`.
- `payment_reversal_requests.payment_id` → `payments.id` and `requested_by`/`reviewed_by` → `users.id`.
- `payment_audit_logs.actor_id` → `users.id`.

## Business and financial constraints

- `buyer_code` and `account_code` must be unique. `contract_reference` is optional and unique when provided. Old buyer codes are retained in `legacy_buyer_code` for lookup.
- Each installment schedule has unique `(payment_account_id, sequence)`.
- A given receipt reference and method cannot be duplicated for the same payment account.
- Each posted payment carries a unique `idempotency_key` UUID.
- The payable amount of each account is the original agreed contract price; no new collections are assumed at account creation.
- Payment amounts allocated to schedule items are split in `payment_allocations`, retaining normalized many-to-many payment allocation relationships.
- The system does **not** store mutable paid-total, remaining-balance or paid-status columns; these are derived from posted records, reducing inconsistencies.
- Overdue is derived from the unpaid installment amount and schedule due date; it can coexist with Unpaid or Partially Paid.
- Reversal marks an original payment as reversed; it does not delete it. Valid posted payments can be reallocated and reconciliation remains auditable.
- The application enforces positive amounts, non-overpayment, expected schedule sums and authorization. For production-hardening, additional PostgreSQL CHECK constraints, DB roles and monitoring can be added.

**Toril-only business rule:** New payment accounts always reference the `Toril` location record, set by the server, and no route can add locations. The reference table is retained for normalization and nondestructive compatibility with early installations.


## Latest: Toril project/subdivision directory

- **locations** is the branch/location reference; only Toril is used for normal operations.
- **property_projects** is a named development/subdivision within Toril; fields: id, location_id FK, name, site_address, description, active, created_by, timestamps.
- **payment_accounts.property_project_id** is an optional foreign key for existing historical data, but is **required by the application for newly created payment accounts**.
- **1 location → many property_projects → many payment_accounts**. Each account still belongs to exactly one buyer and identifies a block/lot/phase within its project.
- Unnamed historical accounts temporarily remain unassigned; they are explicitly classified rather than guessed. Property assignment changes are audited and do not change money/schedules.
