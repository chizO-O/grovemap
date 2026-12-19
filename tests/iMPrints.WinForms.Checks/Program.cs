using System;
using System.Collections.Generic;
using System.Drawing;
using System.Net;
using System.Linq;
using System.ComponentModel;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Security;
using iMPrints.Domain.Validation;
using iMPrints.WinForms.Forms;
using iMPrints.WinForms.Forms.Dialogs;
using iMPrints.WinForms.Services;

// Windows-only STA regression harness. Actual production WinForms dialog, fake transport,
// no API server, database, accounts or credentials are changed.
internal static class Program
{
    private static void Check(bool value, string label)
    {
        if (!value) throw new InvalidOperationException(label);
        Console.WriteLine("PASS " + label);
    }

    private static T Field<T>(Form form, string name) where T : Control =>
        (T)(form.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("Missing control " + name)).GetValue(form);

    private static void Start(string tier, string role = Roles.AdminOwner)
    {
        Session.Start(new LoginResponse { Tier = tier, Role = role, Username = "layout-test-owner", Token = null, Modules = new List<string>() });
    }

    private static List<BranchDto> Branches() => new List<BranchDto>
    {
        new BranchDto { Id = 1, Name = "Davao Branch", IsActive = true },
        new BranchDto { Id = 2, Name = "Tagum Branch", IsActive = true },
        new BranchDto { Id = 3, Name = "Inactive Branch", IsActive = false }
    };

    private static Task<List<BranchDto>> LoadBranches() => Task.FromResult(Branches());
    private static Task<UserManagementDto> NoCreate(UserCreateDto _) => throw new InvalidOperationException("Unexpected create request.");
    private static Task NoUpdate(int _, UserUpdateDto dto) => throw new InvalidOperationException("Unexpected update request.");

    private static void FillUser(Form form)
    {
        Field<TextBox>(form, "txtUsername").Text = "layout-employee";
        Field<TextBox>(form, "txtFullName").Text = "Layout Test Employee";
        Field<TextBox>(form, "txtPassword").Text = "NotARealPassword123!";
        Field<ComboBox>(form, "cboRole").SelectedItem = Roles.Manager;
    }

    private static void CheckFooter(Form form, string submitName = "btnSave")
    {
        var submit = Field<Button>(form, submitName);
        var cancel = Field<Button>(form, "btnCancel");
        var footer = Field<FlowLayoutPanel>(form, "pnlButtons");
        var original = form.Size;
        foreach (var size in new[] { original, form.MinimumSize, new Size(original.Width + 150, original.Height + 90) })
        {
            form.Size = size;
            form.PerformLayout();
            footer.PerformLayout();
            Check(submit.Visible && cancel.Visible, form.Text + " visible actions " + size);
            Check(footer.ClientRectangle.Contains(submit.Bounds) && footer.ClientRectangle.Contains(cancel.Bounds),
                form.Text + " actions contained " + size);
            Check(!submit.Bounds.IntersectsWith(cancel.Bounds), form.Text + " actions do not overlap " + size);
            Check(form.ClientRectangle.Contains(form.RectangleToClient(footer.RectangleToScreen(footer.ClientRectangle))), form.Text + " footer inside window " + size);
        }
        form.Size = original;
        form.PerformLayout();
        Check(form.AcceptButton == submit && form.CancelButton == cancel, form.Text + " Enter/Escape bindings");
        Check(submit.DialogResult != DialogResult.OK, form.Text + " submit does not auto-close before validation");
    }

    // Use a real modal message loop. All tests run on the UI thread after Shown.
    // Exception propagation is explicit so the harness cannot quietly hang on a failed assertion.
    private static DialogResult Run(Form form, Action action)
    {
        Exception failure = null;
        form.ShowInTaskbar = false;
        form.Shown += (_, __) => form.BeginInvoke(new Action(() =>
        {
            try { action(); }
            catch (Exception ex)
            {
                failure = ex;
                form.DialogResult = DialogResult.Abort;
                form.Close();
            }
        }));
        using (var watchdog = new Timer { Interval = 9000 })
        {
            watchdog.Tick += (_, __) =>
            {
                watchdog.Stop();
                failure = failure ?? new TimeoutException(form.Text + " did not finish.");
                form.DialogResult = DialogResult.Abort;
                form.Close();
                // If a regression leaves a form stuck in its saving guard, fail the test process.
                if (form.Visible) Environment.FailFast(failure.Message);
            };
            watchdog.Start();
            var result = form.ShowDialog();
            watchdog.Stop();
            if (failure != null) throw failure;
            return result;
        }
    }

    private static void TestEnterpriseCreate()
    {
        Start(TenantTiers.Enterprise);
        int calls = 0;
        int? submittedBranch = null;
        string submittedRole = null;
        var pending = new TaskCompletionSource<UserManagementDto>();
        using (var form = new UserEditForm(null, true, LoadBranches, dto =>
        {
            calls++;
            submittedBranch = dto.BranchId;
            submittedRole = dto.Role;
            if (calls == 1) return Task.FromException<UserManagementDto>(new ApiException("Username already exists.", HttpStatusCode.BadRequest));
            return pending.Task;
        }, NoUpdate))
        {
            var result = Run(form, () =>
            {
                CheckFooter(form);
                var save = Field<Button>(form, "btnSave");
                var cancel = Field<Button>(form, "btnCancel");
                var branch = Field<ComboBox>(form, "cboBranch");
                var error = Field<Label>(form, "lblError");
                Check(save.Text == "Add employee", "New form explicit primary action");
                Check(Field<Label>(form, "lblTitle").Height > 26, "Readable title");
                Check(!Field<CheckBox>(form, "chkActive").Enabled && Field<CheckBox>(form, "chkActive").Checked, "Create status matches server default");
                FillUser(form);
                Check(branch.Items.Count == 2 && branch.SelectedIndex == -1, "Only active branches; no implicit selection");
                save.PerformClick();
                Check(calls == 0 && error.Text.Contains("Select an active branch") && form.Visible, "Missing branch blocks request");
                branch.SelectedValue = 2;
                Field<TextBox>(form, "txtPassword").Text = "short";
                save.PerformClick();
                Check(calls == 0 && error.Text.Contains("8 characters"), "Weak password blocked");
                Field<TextBox>(form, "txtPassword").Text = "NotARealPassword123!";
                save.PerformClick();
                Check(calls == 1 && submittedBranch == 2 && submittedRole == Roles.Manager, "Selected branch and manager role submitted");
                Check(form.Visible && save.Enabled && error.Text.Contains("Username already exists."), "API failure remains visible and retryable");
                Check(Field<TextBox>(form, "txtFullName").Text == "Layout Test Employee" && branch.SelectedValue.Equals(2), "Input retained after API rejection");
                save.PerformClick();
                Check(calls == 2 && !save.Enabled && !cancel.Enabled && form.Visible, "Pending request prevents duplicate submission and cancellation");
                save.PerformClick();
                Check(calls == 2, "Disabled Add does not send duplicate");
                pending.SetResult(new UserManagementDto { Id = 41, BranchId = 2, Role = Roles.Manager, IsActive = true });
            });
            Check(result == DialogResult.OK && form.EditedId == 41, "Server response closes modal and returns new employee ID");
        }
    }

    private static void TestRetryBranches()
    {
        Start(TenantTiers.Enterprise);
        int attempts = 0;
        using (var form = new UserEditForm(null, true,
            () => ++attempts == 1 ? Task.FromException<List<BranchDto>>(new ApiException("API unavailable.")) : LoadBranches(),
            NoCreate, NoUpdate))
        {
            var result = Run(form, () =>
            {
                FillUser(form);
                var save = Field<Button>(form, "btnSave");
                var retry = Field<Button>(form, "btnRetryBranches");
                Check(!save.Enabled && retry.Enabled, "Branch load failure disables submission and exposes retry");
                retry.PerformClick();
                Check(attempts == 2 && save.Enabled && Field<ComboBox>(form, "cboBranch").Items.Count == 2, "Reload restores active branch selection");
                Field<Button>(form, "btnCancel").PerformClick();
            });
            Check(result == DialogResult.Cancel, "Cancel does not create a record");
        }
    }

    private static void TestSingleSite(string tier)
    {
        Start(tier);
        int calls = 0;
        using (var form = new UserEditForm(null, true, () => throw new InvalidOperationException("Single-site branch request"), dto =>
        {
            calls++;
            Check(dto.BranchId == null && dto.Role == Roles.Manager, tier + " single-site create payload");
            return Task.FromResult(new UserManagementDto { Id = 29 });
        }, NoUpdate))
        {
            var result = Run(form, () =>
            {
                CheckFooter(form);
                FillUser(form);
                Check(!Field<ComboBox>(form, "cboBranch").Visible &&
                    !Field<ComboBox>(form, "cboRole").Items.Contains(Roles.Branch), tier + " branch field and role absent");
                Field<Button>(form, "btnSave").PerformClick();
            });
            Check(calls == 1 && result == DialogResult.OK, tier + " Add completes");
        }
    }

    private static void TestEdit()
    {
        Start(TenantTiers.Enterprise);
        int calls = 0;
        var existing = new UserManagementDto { Id = 7, Username = "existing", FullName = "Existing Employee", Role = Roles.Manager,
            BranchId = 2, Email = "example@example.invalid", IsActive = true };
        using (var form = new UserEditForm(existing, false, LoadBranches, NoCreate, (id, dto) =>
        {
            calls++;
            Check(id == 7 && dto.BranchId == 1 && dto.NewPassword == null && dto.Email == "" && !dto.IsActive, "Edit submits branch, status and cleared email without changing password");
            return Task.CompletedTask;
        }))
        {
            var result = Run(form, () =>
            {
                CheckFooter(form);
                Check(Field<Button>(form, "btnSave").Text == "Save changes" && Field<TextBox>(form, "txtUsername").ReadOnly, "Edit action and immutable username");
                var branch = Field<ComboBox>(form, "cboBranch");
                Check(branch.SelectedValue.Equals(2), "Existing branch restored");
                branch.SelectedValue = 1;
                Field<TextBox>(form, "txtPassword").Text = "short";
                Field<Button>(form, "btnSave").PerformClick();
                Check(calls == 0 && form.Visible, "Invalid replacement password does not silently ignore update");
                Field<TextBox>(form, "txtPassword").Clear();
                Field<TextBox>(form, "txtEmail").Clear();
                Field<CheckBox>(form, "chkActive").Checked = false;
                Field<Button>(form, "btnSave").PerformClick();
            });
            Check(calls == 1 && result == DialogResult.OK, "Save changes closes only after update completes");
        }
    }

    private static void TestOwnerAndPlatform()
    {
        Start(TenantTiers.Enterprise);
        using (var form = new UserEditForm(null, true, LoadBranches, dto =>
        {
            Check(dto.Role == Roles.AdminOwner && dto.BranchId == null, "Enterprise owner remains tenant-wide");
            return Task.FromResult(new UserManagementDto { Id = 56 });
        }, NoUpdate))
        {
            Check(Run(form, () =>
            {
                FillUser(form);
                Field<ComboBox>(form, "cboRole").SelectedItem = Roles.AdminOwner;
                Check(!Field<ComboBox>(form, "cboBranch").Enabled, "Owner does not require a branch");
                Field<Button>(form, "btnSave").PerformClick();
            }) == DialogResult.OK, "Owner create");
        }
        Start(TenantTiers.Platform, Roles.SuperAdmin);
        using (var form = new UserEditForm(null, true, LoadBranches, NoCreate, NoUpdate))
        {
            Check(Run(form, () =>
            {
                CheckFooter(form);
                Check(Field<ComboBox>(form, "cboRole").SelectedItem.ToString() == Roles.SuperAdmin, "Platform role selection");
                Field<Button>(form, "btnCancel").PerformClick();
            }) == DialogResult.Cancel, "Platform cancel");
        }
    }

    private static void TestOtherFooters()
    {
        using (var subscription = new SubscriptionEditForm(new SubscriptionDto { Id = 1, Code = "TENANTC", CompanyName = "Tenant C",
            TenantTier = TenantTiers.Enterprise, SubscriptionStatus = "Active", StartDate = DateTime.Today,
            EndDate = DateTime.Today.AddYears(1), SeatLimit = 0, MonthlyFee = 0 }))
        {
            Check(Run(subscription, () =>
            {
                CheckFooter(subscription);
                Check(Field<NumericUpDown>(subscription, "numSeats").Value == 0, "Existing zero seats not silently changed");
                Field<Button>(subscription, "btnCancel").PerformClick();
            }) == DialogResult.Cancel, "Subscription cancel");
        }
        using (var reason = new ReasonPromptDialog("Approve promotion", "Document the approval reason:"))
        {
            Check(Run(reason, () =>
            {
                CheckFooter(reason, "btnOk");
                Field<TextBox>(reason, "txtReason").Text = "Verified regression test reason.";
                Field<Button>(reason, "btnOk").PerformClick();
            }) == DialogResult.OK && reason.ReasonText == "Verified regression test reason.", "Campaign action reason can be confirmed");
        }
    }

    private static void TestPdfReports()
    {
        string directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "iMPrints-PDF-" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(directory);
        try
        {
            var report = new DashboardDrilldownDto
            {
                Code = "M4", Title = "Lead conversion — ₱ evidence", Kind = "KPI",
                From = new DateTime(2026, 1, 1), To = new DateTime(2026, 1, 31),
                BranchId = 2, BasisDefinitionVersion = 4, RowCount = 205,
                FinalValue = "80%", ReconcilesWith = "Reconciled", Balanced = true,
                AnalysisText = "Lead outcomes support this report.", ImplicationText = "Review conversion.",
                RecommendedAction = "Review the underlying records before approving a campaign.",
                FormulaText = "Converted ÷ total leads × 100",
                Visual = new ReportVisual { Code = "V4", Title = "Lead funnel", Basis = "M4", Display = "80%",
                    Points = new List<DashboardPointDto> { new DashboardPointDto { Label = "Converted", Value = 164 }, new DashboardPointDto { Label = "New", Value = 41 } } },
                Totals = new List<DrilldownTotalDto> { new DrilldownTotalDto { Label = "Leads", Value = "205" } }
            };
            for (int c = 0; c < 8; c++) report.Columns.Add(new DrilldownColumnDto { Name = "C" + c, Header = "Column " + c });
            for (int r = 0; r < 205; r++)
            {
                var row = new DrilldownRowDto();
                for (int c = 0; c < 8; c++)
                    row.Cells["C" + c] = r == 204 && c == 7 ? new string('W', 5000) + " — END ₱" : "Record " + (r + 1) + " / " + c;
                report.Rows.Add(row);
            }
            string path = System.IO.Path.Combine(directory, "branch-2-evidence.pdf");
            byte[] chart = ReportPdfExporter.CaptureVisual(report);
            Check(chart != null && chart.Length > 100, "Capture report visual as PDF evidence image");
            ReportPdfExporter.Save(path, report, true, "Test tenant", TenantTiers.Enterprise, "Tagum Branch", "test-owner", chart);
            byte[] data = System.IO.File.ReadAllBytes(path);
            Check(System.Text.Encoding.ASCII.GetString(data, 0, 5) == "%PDF-", "Output is actual PDF, not renamed data");
            using (var pdf = PdfSharp.Pdf.IO.PdfReader.Open(path, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import))
            {
                Check(pdf.PageCount > 3, "Long report with 205 records and wide table paginates");
                Check(pdf.Info.Title == report.Title, "PDF title preserves Unicode");
            }
            report.Rows.Clear();
            report.RowCount = 0;
            report.Visual = null;
            ReportPdfExporter.Save(path, report, false, "Test tenant", TenantTiers.Basic, null, "test-owner");
            using (var pdf = PdfSharp.Pdf.IO.PdfReader.Open(path, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import))
                Check(pdf.PageCount >= 1, "Empty report is a readable PDF and safe replacement");
            string wrong = System.IO.Path.Combine(directory, "report.txt");
            try { ReportPdfExporter.Save(wrong, report, false, null, null, null, null); throw new InvalidOperationException("Wrong extension accepted."); }
            catch (ArgumentException) { Check(!System.IO.File.Exists(wrong), "Non-PDF filename rejected"); }
            Check(System.IO.Directory.GetFiles(directory).Length == 1, "No temporary export artifacts remain");
        }
        finally { System.IO.Directory.Delete(directory, true); }
    }

    private static void TestPlatformBilling()
    {
        Start(TenantTiers.Platform, Roles.SuperAdmin);
        var today = DateTime.Today;
        var tenants = new List<SubscriptionDto>
        {
            new SubscriptionDto { Id = 1, Code = "TENANTA", CompanyName = "Test A", TenantTier = TenantTiers.Basic, HasSubscription = true, MonthlyFee = 100m, IsCurrentlyActive = true, SubscriptionStatus = "Active" },
            new SubscriptionDto { Id = 2, Code = "TENANTB", CompanyName = "Test B", TenantTier = TenantTiers.Analytics, HasSubscription = true, MonthlyFee = 200m, IsCurrentlyActive = true, SubscriptionStatus = "Active" },
            new SubscriptionDto { Id = 3, Code = "TENANTC", CompanyName = "Test C", TenantTier = TenantTiers.Enterprise, IsCurrentlyActive = true, SubscriptionStatus = "Active" }
        };
        var catalogue = new PlanCatalogDto { CanWrite = true, StoreMode = "Local (authoritative)", AsOfDate = today, Tenants = tenants, Plans = PlatformBilling.Plans(tenants) };
        var income = new SubscriptionIncomeDto { From = today, To = today, AsOfDate = today, StoreMode = catalogue.StoreMode,
            ActiveSubscriptions = tenants, Payments = new List<SubscriptionPaymentDto> {
                new SubscriptionPaymentDto { Id = 1, TenantId = 1, TenantCode = "TENANTA", Tier = TenantTiers.Basic, PaidOn = today, Amount = 45m, Reference = "LAB-TEST" }
            } };
        PlatformBilling.Calculate(income);
        using (var host = new Form { ClientSize = new Size(1060,670), Text = "Platform catalogue regression" })
        using (var form = new SubscriptionManagementForm(false))
        {
            host.Controls.Add(form); form.Show();
            Run(host, () =>
            {
                form.BindCatalog(catalogue);
                var cards = Field<TableLayoutPanel>(form, "planCards");
                var tabs = Field<TabControl>(form, "tabs");
                Check(cards.Controls.Count == 3, "Three real tier cards");
                foreach (var size in new[] { new Size(1060,670), new Size(720,441) })
                {
                    host.ClientSize = size; host.PerformLayout(); form.PerformLayout(); cards.PerformLayout();
                    foreach (TableLayoutPanel card in cards.Controls)
                    {
                        card.PerformLayout();
                        var body = card.Controls.OfType<RichTextBox>().Single();
                        var action = card.Controls.OfType<Button>().Single();
                        Check(body.Visible && body.Text.Contains("Included modules"), "Live role module list is visible and scrollable");
                        Check(action.Visible && card.ClientRectangle.Contains(action.Bounds) && !action.Bounds.IntersectsWith(body.Bounds), "Plan card action remains visible below module list");
                    }
                }
                var enterprise = cards.Controls.OfType<TableLayoutPanel>().Single(c => c.Name == "PlanEnterprise");
                enterprise.Controls.OfType<Button>().Single().PerformClick();
                Check(tabs.SelectedTab.Text == "Tenant subscriptions" && Field<ComboBox>(form, "cboTierFilter").SelectedItem.Equals(TenantTiers.Enterprise), "Tier card opens filtered subscriber workflow");
                tabs.SelectedTab = Field<TabPage>(form, "incomePage");
                form.BindIncome(income);
                Check(Field<Button>(form,"btnExportIncome").Enabled && Field<Label>(form,"lblIncomeSummary").Text.Contains("PHP 45.00"), "Income snapshot can export collected value");
                var from = Field<DateTimePicker>(form, "dtpFrom");
                from.Value = from.Value.AddDays(-1);
                Check(!Field<Button>(form,"btnExportIncome").Enabled, "Date change invalidates stale income PDF");
                catalogue.CanWrite = false; catalogue.StoreMode = "Offline local copy (read-only)";
                form.BindCatalog(catalogue);
                Check(!Field<Button>(form,"btnRecordPayment").Enabled && !Field<Button>(form,"btnEdit").Enabled, "Offline catalogue does not permit financial writes");
                host.DialogResult = DialogResult.OK; host.Close();
            });
        }
        int calls = 0; Guid key = Guid.Empty;
        using (var dialog = new SubscriptionPaymentForm(tenants, dto =>
        {
            calls++;
            if (calls == 1) { key = dto.PaymentKey; throw new InvalidOperationException("Test transport failure"); }
            Check(dto.PaymentKey == key && dto.TenantId == 1 && dto.Amount == 45m, "Payment retry reuses same receipt request");
            return Task.FromResult(new SubscriptionPaymentDto { Id = 1 });
        }))
        {
            Check(Run(dialog, () =>
            {
                var save = Field<Button>(dialog, "save");
                Check(save.Visible && dialog.ClientRectangle.Contains(dialog.RectangleToClient(save.RectangleToScreen(save.ClientRectangle))), "Record payment has visible submit button");
                save.PerformClick(); Check(calls == 0, "Missing tenant rejected before API call");
                Field<ComboBox>(dialog,"tenant").SelectedValue = 1;
                Field<ComboBox>(dialog,"method").SelectedItem = "Cash";
                Field<NumericUpDown>(dialog,"amount").Value = 45m;
                Field<TextBox>(dialog,"reference").Text = "LAB-TEST";
                save.PerformClick(); Check(calls == 1 && save.Enabled && dialog.Visible, "Failed payment leaves entry available for retry");
                save.PerformClick();
            }) == DialogResult.OK && calls == 2, "Successful receipt closes dialog");
        }
        string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "iMPrints-Income-" + Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var evidence = PlatformBilling.Evidence(income);
            Check(ReportPdfExporter.ReportScope(evidence, TenantTiers.Platform, null, false) == "Platform — all managed tenant subscriptions", "Platform PDF reports use platform scope");
            Check(ReportPdfExporter.ReportScope(new DashboardDrilldownDto { BranchId = 2 }, TenantTiers.Enterprise, "Tagum Branch", true) == "Tagum Branch — Branch #2", "Branch PDF scope remains intact");
            Check(ReportPdfExporter.ReportScope(new DashboardDrilldownDto(), TenantTiers.Basic, null, false) == "Tenant-wide (single-site)", "Single-site PDF scope remains intact");
            ReportPdfExporter.Save(path, evidence, false, "iMPrints", TenantTiers.Platform, null, "superadmin");
            using (var pdf = PdfSharp.Pdf.IO.PdfReader.Open(path, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import))
                Check(pdf.PageCount >= 1 && pdf.Info.Title == evidence.Title && evidence.Balanced, "Platform subscription income is an actual reconciled PDF");
        }
        finally { if (System.IO.File.Exists(path)) System.IO.File.Delete(path); }
    }

    private static void TestOperationGate()
    {
        using (var form = new Form())
        {
            Check(form.Enabled, "Form initially available");
            using (var operation = UiOperationScope.TryBegin(form))
            {
                Check(operation != null && UiOperationScope.IsBusy && !form.Enabled, "In-flight request disables the form");
                Check(UiOperationScope.TryBegin(form) == null, "Repeated action does not begin another request");
            }
            Check(form.Enabled && !UiOperationScope.IsBusy, "Form re-enabled after request");
            try
            {
                using var operation = UiOperationScope.TryBegin(form);
                throw new InvalidOperationException("Simulated failure");
            }
            catch (InvalidOperationException) { }
            Check(form.Enabled && !UiOperationScope.IsBusy, "Form re-enabled after failure");
            using (var operation = UiOperationScope.TryBegin(form))
                Check(operation != null, "Retry is available after failure");
        }
    }

    private static void TestCustomerLayout()
    {
        Start(TenantTiers.Enterprise);
        using (var host = new Form { ClientSize = new Size(1060, 670), Text = "Customer layout regression" })
        using (var form = new CustomerManagementForm(false))
        {
            host.Controls.Add(form);
            form.Show();
            Run(host, () =>
            {
                var grid = Field<DataGridView>(form, "dgvCustomers");
                var footer = Field<FlowLayoutPanel>(form, "actionBar");
                var add = Field<Button>(form, "btnAdd");
                var update = Field<Button>(form, "btnUpdate");
                var first = Field<TextBox>(form, "txtFirstName");
                var last = Field<TextBox>(form, "txtLastName");
                var keep = Field<CheckBox>(form, "chkKeepLegacyName");
                var scroll = Field<Panel>(form, "editorScroll");
                foreach (var size in new[] { new Size(1060, 670), new Size(720, 441) })
                {
                    host.ClientSize = size;
                    host.PerformLayout(); form.PerformLayout(); footer.PerformLayout();
                    Check(footer.Visible && form.ClientRectangle.Contains(form.RectangleToClient(footer.RectangleToScreen(footer.ClientRectangle))), "Customer actions stay inside resized module");
                    foreach (var button in footer.Controls.OfType<Button>())
                        Check(footer.ClientRectangle.Contains(button.Bounds) && button.Height >= button.Font.Height + 10, "Customer button visible and padded: " + button.Text);
                    Check(scroll.AutoScroll && !form.AutoScroll && scroll.Height > 20 && grid.Height > 20, "Customer list and independently scrolling editor remain usable");
                }
                Check(add.Enabled && !update.Enabled, "New customer starts in Add mode");
                Check(first.Enabled && last.Enabled, "New name components editable");
                grid.DataSource = new BindingList<CustomerDto>(new List<CustomerDto> {
                    new CustomerDto { Id = 9, FullName = "Maria Dela Cruz", LegacyFullName = "Maria Dela Cruz",
                        LegacyAddress = "Old address", KeepLegacyName = true, KeepLegacyAddress = true }
                });
                grid.ClearSelection();
                grid.Rows[0].Selected = true;
                Check(!add.Enabled && update.Enabled && keep.Checked && !first.Enabled && !last.Enabled, "Legacy row opens in review mode; no accidental new record");
                keep.Checked = false;
                Check(first.Enabled && last.Enabled, "Review checkbox unlocks individual name fields");
                first.Text = "Maria"; last.Text = "Dela Cruz";
                var dto = (CustomerDto)typeof(CustomerManagementForm).GetMethod("ReadForm", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(form, null);
                Check(dto.FirstName == "Maria" && dto.LastName == "Dela Cruz" && !dto.KeepLegacyName && dto.KeepLegacyAddress, "Reviewed name and preserved address serialized independently");
                Field<Button>(form, "btnClear").PerformClick();
                Check(add.Enabled && !update.Enabled && first.Text == "" && !keep.Visible, "Clear returns to clean Add mode");
                host.DialogResult = DialogResult.OK;
                host.Close();
            });
        }
    }

    private static void TestFeedbackLayoutAndSelection()
    {
        Start(TenantTiers.Enterprise);
        var day = DateTime.Today.AddDays(-2);
        using (var host = new Form { ClientSize = new Size(1060, 670), Text = "Feedback layout and evidence regression" })
        using (var form = new ReturnsFeedbackManagementForm(false))
        {
            host.Controls.Add(form);
            form.Show();
            Run(host, () =>
            {
                var grid = Field<DataGridView>(form, "dgvRecords");
                var customer = Field<ComboBox>(form, "cmbCustomer");
                var order = Field<ComboBox>(form, "_order");
                var section = Field<TableLayoutPanel>(form, "orderPanel");
                var scroll = Field<Panel>(form, "editorScroll");
                var details = Field<TextBox>(form, "txtDetails");
                var footer = Field<FlowLayoutPanel>(form, "actionBar");
                var date = Field<DateTimePicker>(form, "dtpDate");
                form.BindData(new List<CustomerLookupDto> {
                    new CustomerLookupDto { Id=10, FullName="Customer A" },
                    new CustomerLookupDto { Id=20, FullName="Customer B" }
                }, new List<FeedbackOrderDto> {
                    new FeedbackOrderDto { Id=101, CustomerId=10, OrderNumber="PO-TEST-00101", OrderDate=day, Status="Completed" },
                    new FeedbackOrderDto { Id=102, CustomerId=10, OrderNumber="PO-TEST-00102", OrderDate=day, Status="Cancelled" },
                    new FeedbackOrderDto { Id=103, CustomerId=10, OrderNumber="PO-TEST-00103", OrderDate=day.AddDays(1), Status="Pending" },
                    new FeedbackOrderDto { Id=201, CustomerId=20, OrderNumber="PO-TEST-00201", OrderDate=day, Status="Completed" }
                }, new List<ReturnFeedbackDto> {
                    new ReturnFeedbackDto { Id=1, CustomerId=10, PrintOrderId=101, OrderNumber="PO-TEST-00101",
                        OrderLinkStatus="Verified", Type="Complaint", Subject="Existing complaint", Details="Details", Status="In Review", DateRecorded=day },
                    new ReturnFeedbackDto { Id=2, CustomerId=10, PrintOrderId=102, OrderNumber="PO-TEST-00102",
                        OrderLinkStatus="Linked - cancelled later", Type="Feedback", Subject="Existing cancelled order feedback", Rating=4, Status="Resolved", DateRecorded=day },
                    new ReturnFeedbackDto { Id=3, CustomerId=10, OrderLinkStatus="Order confirmation required", Type="Complaint",
                        Subject="Unconfirmed", Status="Pending", DateRecorded=day }
                });
                foreach (var size in new[] { new Size(1060,670), new Size(720,441) })
                {
                    host.ClientSize=size;
                    host.PerformLayout(); form.PerformLayout(); section.PerformLayout(); footer.PerformLayout();
                    Check(section.ClientRectangle.Contains(order.Bounds), "Purchase order contained in dedicated row");
                    Check(order.RectangleToScreen(order.ClientRectangle).Bottom <= scroll.RectangleToScreen(scroll.ClientRectangle).Top,
                        "Purchase order cannot overlap details scroll area");
                    Check(!order.RectangleToScreen(order.ClientRectangle).IntersectsWith(details.RectangleToScreen(details.ClientRectangle)),
                        "Purchase order and details never overlap");
                    Check(section.ClientRectangle.Contains(customer.Bounds) && customer.Bottom <= order.Top, "Customer and purchase order rows separate");
                    Check(form.ClientRectangle.Contains(form.RectangleToClient(footer.RectangleToScreen(footer.ClientRectangle))), "Feedback action footer stays visible");
                    foreach(var button in footer.Controls.OfType<Button>())
                        Check(footer.ClientRectangle.Contains(button.Bounds) && button.Height >= button.Font.Height+10, "Feedback action padded and contained: " + button.Text);
                }
                Check(order.SelectedIndex == -1 && !order.Enabled, "New record does not preselect evidence");
                grid.ClearSelection(); grid.Rows[0].Selected=true;
                Check((int)order.SelectedValue == 101 && order.Text.Contains("PO-TEST-00101") && !order.Enabled && !customer.Enabled,
                    "Selecting complaint restores exact saved PO and locks it");
                grid.ClearSelection(); grid.Rows[1].Selected=true;
                Check((int)order.SelectedValue == 102 && order.Text.Contains("PO-TEST-00102") && !order.Enabled,
                    "Existing later-cancelled order remains visible for historical evidence");
                grid.ClearSelection(); grid.Rows[2].Selected=true;
                Check(order.Enabled && order.SelectedIndex == -1 && order.Items.Count == 1 &&
                    ((FeedbackOrderDto)order.Items[0]).Id == 101, "Unconfirmed record requires explicit eligible PO, no wrong customer, cancelled or future PO");
                order.SelectedValue=101;
                date.Value=day.AddDays(-1);
                Check(order.SelectedIndex == -1 && order.Items.Count == 0, "Changing record date removes an ineligible unlinked purchase");
                Field<Button>(form, "btnClear").PerformClick();
                Check(order.SelectedIndex == -1 && !order.Enabled && customer.Enabled && Field<Button>(form, "btnAdd").Enabled,
                    "Clear returns to blank new record");
                host.DialogResult=DialogResult.OK;
                host.Close();
            });
        }
    }

    private static void TestCampaignLayout()
    {
        Start(TenantTiers.Enterprise);
        using (var host = new Form { ClientSize = new Size(1060, 670), Text = "Campaign toolbar regression" })
        using (var form = new PromotionsRetentionsManagementForm(false))
        {
            host.Controls.Add(form);
            form.Show();
            Run(host, () =>
            {
                var tabs = Field<TabControl>(form, "tabs");
                foreach (var size in new[] { new Size(1140, 670), new Size(720, 441) })
                {
                    host.ClientSize = size;
                    for(int i = 0; i < 2; i++)
                    {
                        tabs.SelectedIndex = i;
                        host.PerformLayout(); form.PerformLayout(); tabs.PerformLayout();
                        var panel = Field<Panel>(form, i == 0 ? "pnlRetTop" : "pnlPromTop");
                        var buttons = panel.Controls.OfType<Button>().Where(b => b.Visible).ToArray();
                        Check(buttons.Length == (i == 0 ? 8 : 5), "All campaign action buttons visible in tab");
                        for (int j = 0; j < buttons.Length; j++)
                        {
                            Check(panel.ClientRectangle.Contains(buttons[j].Bounds) && buttons[j].Height >= buttons[j].Font.Height + 10 &&
                                  buttons[j].Width >= buttons[j].GetPreferredSize(Size.Empty).Width, "Campaign action padded and contained: " + buttons[j].Text);
                            for (int k = j + 1; k < buttons.Length; k++)
                                Check(!buttons[j].Bounds.IntersectsWith(buttons[k].Bounds), "Campaign actions do not overlap");
                        }
                    }
                }
                host.DialogResult = DialogResult.OK;
                host.Close();
            });
        }
    }

    private static void TestSidebarLayout()
    {
        Session.Start(new LoginResponse { Tier = TenantTiers.Enterprise, Role = Roles.AdminOwner,
            Username = "layout-sidebar-test", FullName = "Layout Owner", Company = "Lab",
            Modules = Modules.All.ToList() });
        using (var form = new MainForm())
        {
            Run(form, () =>
            {
                var sidebar = Field<Panel>(form, "pnlSidebar");
                var viewport = Field<Panel>(form, "sidebarViewport");
                var brand = Field<Label>(form, "lblBrand");
                var branch = Field<Button>(form, "_workspaceButton");
                var scroll = Field<VScrollBar>(form, "sidebarScroll");
                var menu = Field<FlowLayoutPanel>(form, "flowSidebar");
                form.Size = form.MinimumSize;
                form.PerformLayout(); sidebar.PerformLayout(); viewport.PerformLayout();
                Check(scroll.Visible && !menu.AutoScroll && !sidebar.AutoScroll && !form.AutoScroll, "Short window scrolls only its menu viewport");
                Check(sidebar.ClientRectangle.Contains(viewport.Bounds) && viewport.ClientRectangle.Contains(scroll.Bounds), "Scrollbar contained within sidebar");
                Check(brand.Bottom <= branch.Top && branch.Bottom <= viewport.Top, "Brand and branch picker stay above scrolling area");
                scroll.Value = Math.Max(0, scroll.Maximum - scroll.LargeChange + 1);
                Check(menu.Top == -scroll.Value && menu.Bottom >= viewport.Height, "Scrolling reaches final menu area");
                Check(menu.Right <= scroll.Left, "Menu items do not intrude into scrollbar");
                form.ClientSize = new Size(1366, 1150);
                form.PerformLayout(); sidebar.PerformLayout(); viewport.PerformLayout();
                // A smaller physical desktop may clamp a top-level form to its work area.
                if (viewport.ClientSize.Height >= menu.Height)
                    Check(!scroll.Visible && menu.Top == 0, "Expanded window hides scrollbar and resets offset");
                else
                    Check(viewport.ClientRectangle.Contains(scroll.Bounds), "Screen-limited expanded window retains a contained scrollbar");
                form.DialogResult = DialogResult.OK;
                form.Close();
            });
        }
    }

    [STAThread]
    private static int Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            TestEnterpriseCreate();
            TestRetryBranches();
            TestSingleSite(TenantTiers.Basic);
            TestSingleSite(TenantTiers.Analytics);
            TestEdit();
            TestOwnerAndPlatform();
            TestOtherFooters();
            TestPdfReports();
            TestPlatformBilling();
            TestOperationGate();
            TestCustomerLayout();
            TestFeedbackLayoutAndSelection();
            TestCampaignLayout();
            TestSidebarLayout();
            Console.WriteLine("All employee editor workflow, customer and campaign layouts, sidebar, modal layout and PDF export checks passed.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
        finally { Session.End(); }
    }
}
