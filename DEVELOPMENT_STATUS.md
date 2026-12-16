# GroveMAP development checkpoint

This is an unverified development snapshot, not a production release.

- Initial shared UI: mobile navigation, toast and confirmation components, money normalization and pagination changes.
- Initial mandatory password-change middleware and migration for newly provisioned users.
- Payment integrity: normalized physical OR uniqueness across accounts and methods (including reversals), unique index, friendly normalized-index violation handling, transaction identifiers based on payment IDs, posting timestamp, history display and two regression tests.
- Online gateway references are not physical OR numbers; existing gateway protections are retained.
- Migration 000008 stops before changing the schema if historical normalized OR conflicts exist. Review the identified records before retrying; no receipts are silently renumbered.
- Transaction identifier suffixes follow database IDs, which may have gaps after rolled-back transactions.
- Existing imports have unknown posting time in the backfill; new postings have their actual system posting time.

## Verification
PHPUnit cannot run in this container: PHP lacks DOM, mbstring, XMLWriter and SQLite PDO support. Run composer install, php artisan migrate and php artisan test on an isolated development database with required PHP extensions before deploying. Do not run migrations on production before backing up and validating historical conflicts. No commits were made because passing tests were required before each commit.

## Outstanding
Full mobile QA and confirmation coverage, buyer/property schema and forms, replacement links, reversal categories and UI, history filters, dashboard KPI links, PDF reports, live Xendit diagnosis, complete tests and documentation remain outstanding. The gateway error was not provided. Existing UI and authentication changes have not passed runtime tests.
