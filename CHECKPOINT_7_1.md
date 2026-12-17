# Checkpoint 7.1 regression hotfix
- Preserve required identity verification, including for previously unverified buyers on edit. Tests now submit fake private ID attachments.
- Validate property capacity and coordinates before inventory lookup; retain authoritative inventory area and price restrictions.
- Update older tests to configure inventory first and check area limits at inventory configuration.
- Add tests for private ID access, missing ID, bulk per-sqm pricing, owner override, occupied lot protection and staff logout.
- No new migration. Full test execution unavailable here (Composer dependencies and PDO SQLite missing). Pending features from Checkpoint 7 remain pending.
