# Checkpoint 4: dates, audit dialog, exclusive states

- First due date must be on or after the purchase agreement date (same day allowed). Laravel rejects invalid submissions with the existing inline errors/toast. Existing account dates are not modified.
- Audit history rows and their View details links open a centered native HTML dialog styled by GroveMAP, with loading/error messages, Close, Escape, backdrop dismissal and focus restoration. Existing authorization and Toril scope apply to the fragment endpoint; the standalone detail page remains available as a fallback.
- Installment state is mutually exclusive: Paid, Paid Overdue, Overdue, Partially Paid, Upcoming. An unpaid past-due balance takes precedence over partial payment; a settled late installment does not contribute to current overdue totals. Account status badges show Overdue instead of a second badge when currently overdue. Underlying completion metrics remain separate.
- Added/updated feature tests for date validation, exclusive states, audit access and fragment rendering; fixed time-dependent online payment expectations by freezing the test clock.
- No database migration required for this update. Existing data and previous migrations remain intact.
- Verification: PHP application/test syntax and JavaScript syntax passed. Laravel feature tests and live browser rendering were not run: Composer/vendor and necessary PHP extensions are unavailable here.
