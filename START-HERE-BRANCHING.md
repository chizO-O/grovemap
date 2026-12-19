> **Superseded by START-HERE-TENANT-C.md for this integrated release.**

# iMPrints CRM — Final laboratory branching: Phase 1

Open **docs/BRANCHING-PHASE1.md** first. This is the integrated source for
the first branching checkpoint, based on iMPrints_Crm (4).zip.

Stop the running app and back up the four existing LocalDB databases.
Extract into a separate folder, build iMPrints.sln and verify the EF model
and checks before applying any database migration. Do not start the API
before completing that verification (startup may migrate or seed).

The existing WinForms UI is unchanged. Branch-management UI is planned
for Phase 2. Windows build and live database tests are pending.

This source-only ZIP excludes generated binaries/IDE caches, a nested
old archive, and four obsolete editor source copies outside the projects.
Historical documents are retained for reference; use the branching
guide rather than older patch instructions.
