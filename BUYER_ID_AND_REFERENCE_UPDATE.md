# GroveMAP – October 25 updates

**What changed**

- Buyer codes are now human-readable: `BUY-0001`, `BUY-0002`, ...
- Previously created buyer codes are updated by a database migration. The old codes are retained in `buyers.legacy_buyer_code` and still work in Buyer Management search; database IDs, payment accounts, balances and payments are unchanged.
- Company Contract / Document No. is optional. It means SGRE's own reference on a paper agreement, **not** the buyer ID or payment-account ID.
- GroveMAP still creates an internal `ACC-...` Payment Account ID for every account.
- Property and lot identification is still required.

**Apply to an existing installation**

1. Back up the PostgreSQL database and the project source.
2. Extract the ZIP and replace the source files, preserving `.env` and installed dependencies.
3. Run `php artisan optimize:clear` and `php artisan migrate`.
4. Open Buyer Management to confirm the new short codes.
5. Create a payment account with the company document field empty and verify a unique account number and schedule are generated.
6. Run `php artisan test` locally after configuring a separate test database.

**Important**: Old printed/externally shared codes will change on screen, but their original values remain searchable using the `legacy_buyer_code` field. Keep a database backup before migration.
