# How to open this

**Current revision 7:** read START-HERE-FINAL-REFINEMENTS.md first. This is the full updated solution. Back up all local/cloud databases before running the updated API; the platform billing/policy cache migration and earlier customer normalization migration preserve existing records. Revision 7 corrects the compile error and updates the reported vulnerable packages. Revision 6 includes three tier cards, local/offline policy handling and platform subscription income PDF export. Revision 5 fixes feedback purchase-order evidence.

1. Unzip, then double-click **iMPrints.sln** (or Visual Studio > File > Open > Project/Solution > iMPrints.sln).
   Do NOT use "Open Folder".
2. Wait for NuGet restore to finish (bottom-left of Visual Studio).
3. Preserve all existing databases and your private connection settings. Do not delete databases for an upgrade. For an intentionally local-only exam demo, use the API's effective `Sync:CloudFirst=false` configuration as described in the start guide.
4. Right-click the Solution > Properties > Common Properties > Startup Project > Multiple startup projects:
   iMPrints.Api = Start (first), iMPrints.WinForms = Start. Press F5.
5. Log in (password for all: `Password123!`):

   | Username | Tenant / tier | Sees |
   |---|---|---|
   | `superadmin` | Platform | Subscription, Audit Log, User Management |
   | `admin`, `manager`, `staff` | A / **Basic** | Transactions, customers, inquiries, returns, follow-up. No BI, no branches. |
   | `adminb`, `managerb`, `staffb` | B / **Analytics** | Basic + Reporting and Analytics (6 KPI tiles incl. a gauge, 6 large distinct charts, 6 drillable reports, From/To date filter), leads, Promotions & Retentions, inventory, equipment. No branches. |
   | `adminc`, `branchc`, `managerc`, `staffc` | C / **Enterprise** | Everything including Branch Management; `branchc` is assigned to Davao Main. |

   The plan name is shown beside the user in the app. Modules you are not entitled to are hidden in the
   sidebar and rejected by the API with a 403 that explains the role/tier restriction.

The database is seeded automatically, including the demo data used by the Command Center: customers
(with dormant retention candidates), inventory, equipment, maintenance records, print jobs and completed
revenue for the current month. All six graphs, inventory/equipment CRUD and the smart-retention flow are
therefore demonstrable immediately after login. To start from scratch, delete the four LocalDB databases
listed in step 3 and press F5 again.

Use `adminb` for the full Reporting and Analytics demo. Use the From/To filter and presets (This Month,
Last 30 Days, This Quarter, This Year) — every tile, chart and report follows the range. Hover an
individual bar/slice/line/bubble/funnel marker until the cursor becomes a hand, then click it (or click a
KPI tile / double-click a report row): the Insight dialog opens with **Analysis**, **Data Report**
(grid + supporting chart + PDF export), **How computed** (tables, filters, formula, row count) and
**Action** tabs. A customer-linked point opens the retention editor pre-filled with the BI evidence;
Save requires Problem, Solution and a Reason of at least 20 characters. The Promotions tab manages
documented promotions (problem, solution, reason, trigger KPI). `QA-CHECKLIST.md` contains the complete
demo test script.

If you only want to run the demo (no Visual Studio), unzip `iMPrints_Runnable.zip` and double-click
`RUN-iMPrints.cmd`. It starts the API and the CRM, and `STOP-iMPrints.cmd` closes both.

If you open http://localhost:5080 in a browser you will see an API status page, not the CRM UI. The CRM UI is the
WinForms window that starts in step 4. Use http://localhost:5080/health to confirm the API is running.

Migrations are applied automatically at API startup. The API uses the cloud when it is configured and reachable,
otherwise it runs against LocalDB and queues writes for `POST api/sync/run`. Do not put connection strings or
passwords in source files: use `appsettings.json` / user secrets.
