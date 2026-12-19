# Phase 1 review patch (not production ready)
Copy the project-relative files over a backup of the uploaded iMPrints_Crm source. No original files are removed. Migration and designer/snapshot were authored manually; verify with EF tooling before applying. No SDK was available here.

Tenant B has no seeded Branch records (DbSeeder seeds branches only for Company C). Use SINGLE_SITE as the explicit tenant-local scope in Phase 3; BranchId remains nullable for B and legacy records. For C require a real branch ID and resolve cross-database sync IDs before replication. Never interpret a null branch as permission to access all branches. Existing records are marked LegacyUnverified, Draft governance, NotSubmitted sync; old execution status and IsActive are untouched. No historic actor, evidence or dates are fabricated. Promotion uses ValidFrom/ValidTo; retention has nullable StartDate/EndDate for legacy compatibility. New writes must require dates, evidence and scope in Phase 3. Existing API remains unchanged and is not yet safe for new governance workflows.

Offline approval fields are storage only. Phase 3 must validate current owner role, maker separation, operation ID idempotency, revision conflicts, server confirmation and audit; do not rely on generic last-write-wins sync. Original evidence JSON is not yet immutable or server-generated. Catalog formulas and eligibility are proposed, not implemented queries. Equipment and inventory bases are excluded from campaign selection by default. No live data or database was accessed.

On Windows with .NET 10 SDK and existing project dependencies, from solution root run:

    dotnet build iMPrints.Api/iMPrints.Api.csproj
    dotnet ef migrations has-pending-model-changes --project iMPrints.Infrastructure --startup-project iMPrints.Api --context TenantDbContext
    dotnet ef migrations script 20261202165807_AddRetentionPromotionBiDetails 20261210100000_AddCampaignEvidenceGovernance --project iMPrints.Infrastructure --startup-project iMPrints.Api --context TenantDbContext

Use existing design-time configuration and review SQL on disposable Tenant B cloud/local database copies before applying. Rollback drops new columns and their data; backup first. Do not deploy until Phase 3 enforcement and sync tests are complete.
