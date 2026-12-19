# iMPrints — Promotions & Retentions evidence layout

This small source patch is for the branching Phase 1 source (based on the December 16 submitted source).
It replaces three existing WinForms source files and adds one Designer partial.
No API, EF migration, database, credentials, dashboard code, or test script is replaced.

## Install
1. Close the running WinForms application; keep a backup of the current project.
2. Extract this ZIP's iMPrints.WinForms folder directly into C:\Users\Edoy\iMPrints_Crm, merging with the existing folder.
   Do not create an additional nested iMPrints.WinForms folder.
3. Replace the three existing files when Windows prompts. The new CampaignAnalysisDialog.Designer.cs is included automatically by the SDK-style project.
4. In PowerShell at the solution root, run:
   dotnet build iMPrints.WinForms/iMPrints.WinForms.csproj
5. If build succeeds, run the API as usual and launch the newly built WinForms project from Visual Studio.
   If old UI still appears, stop the old process, clean/rebuild the WinForms project, and make sure its executable is from the updated project.

## Verify
- Both Promotions and Retention Actions have no bottom documentation panel. Select a row.
- The main grids show compact business columns, not raw BI/evidence JSON.
- Use View evidence & details or double-click a record. The maximized decision dialog shows chart preview (when present), captured metric, dates, documented problem, solution, reason, expected/recorded outcome, and saved supporting records.
- Open original evidence uses the existing read-only EvidenceForm or legacy InsightDialog. A legacy record without a readable saved snapshot clearly says so. No missing evidence is synthesized.
- Compare live result uses the recorded dates and branch, with a definition-version check; old/unverified or unavailable evidence may disable this action.
- Live performance, supporting orders, approval/execution history and role-gated result recording remain accessible in separate tabs.
- Close / Esc returns to the selected campaign. Existing approve, send, close and delete behaviors remain unchanged.
- Tenant B hides Branch ID column; Enterprise shows it. This is a presentation change only.

## Verification status
Static source checks passed: balanced C# delimiters, designer event mappings and control fields,
explicit grid columns before binding, read-only decision evidence and preserved branch comparison.
Windows build and visual/interactive testing are still required: this environment has no .NET SDK or Windows Forms runtime.
If your local files have additional edits since the Phase 1 archive, compare/merge the four source files rather than discarding those changes.
