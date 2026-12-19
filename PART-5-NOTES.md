# Part 5 – Retention Actions and Promotions CRUD

## Implemented in source
- Expanded RetentionAction with ProblemStatement, SolutionStatement, ExpectedOutcome.
- Expanded Promotion with Problem, Solution, TriggerKpiCode, BiEvidenceJson, ReasonText.
- Added DTOs for management operations.
- Replaced RetentionActionsController with PromotionsRetentionsManagementController while preserving `api/retention-actions`; added `api/promotions`.
- Retention actions: list, detail, create, update, delete (only Planned), approve/close/send/convert/close transition endpoint. The UI includes Approve, Send and Convert controls. Send requires Approved.
- Promotions: list, detail, create, update, delete (blocked while linked to retention actions).
- Server-side validation for mandatory Problem/Solution, Reason >= 20 chars, date validity, unique code, percent 1–100, JSON evidence.
- Audits create/update/delete/status/send events with reason and BI evidence where applicable.
- Replaced read-only RetentionControl with two-tab Retention Actions / Promotions CRUD screen.
- Added tenant migration `20261203010000_AddRetentionPromotionBIFields`.

## Important limitations / assumptions
- The WinForms editor currently asks for Customer ID and optional Promotion ID rather than providing searchable pickers. This keeps the first CRUD pass lightweight; enter an existing customer ID. The graph-launched retention form now also requires and pre-fills editable Problem and Solution statements.
- Delete requires a reason. Only Planned retention actions may be edited/deleted; sent/converted actions remain traceable. Promotions referenced by actions cannot be deleted.
- Existing legacy records receive safe defaults for newly required fields.
- The status endpoint is `POST api/retention-actions/{id}/status` with a JSON string body. Allowed transitions: Planned -> Approved/Closed; Approved -> Sent/Closed; Sent -> Converted/Closed.
- The management grid currently uses a lightweight modal editor and Customer ID / Promotion ID entry rather than searchable pickers; use an existing Customer ID.
- Search boxes and status filters are not included in this first pass.
- Build/database migration execution has not been verified in this environment.

## Migration
`20261203010000_AddRetentionPromotionBIFields`

## Apply
Run the tenant database migration using the same tenant migration startup/deployment process used by the existing application. Confirm the active tenant DB provider before applying.
