using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Security;
using iMPrints.Domain.Validation;
using iMPrints.WinForms.Forms.Dialogs;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    /// <summary>Platform-only plan catalogue, tenant subscription administration and recorded collections.</summary>
    public partial class SubscriptionManagementForm : Form
    {
        private PlanCatalogDto _catalog;
        private SubscriptionIncomeDto _income;
        private bool _binding;
        private readonly bool _loadFromApi;

        public SubscriptionManagementForm() : this(true) { }
        internal SubscriptionManagementForm(bool loadFromApi)
        {
            _loadFromApi = loadFromApi;
            InitializeComponent();
            TopLevel = false; FormBorderStyle = FormBorderStyle.None; Dock = DockStyle.Fill; ShowInTaskbar = false;
            ConfigureGrids();
            Load += async (s, e) => { if (!DesignMode && _loadFromApi) await Run(LoadCatalogAsync); };
            btnRefresh.Click += async (s, e) => await Run(async () =>
            {
                await LoadCatalogAsync();
                if (tabs.SelectedTab == incomePage && _catalog?.CanWrite == true) await LoadIncomeAsync();
            });
            cboTierFilter.SelectedIndexChanged += (s, e) => { if (!_binding) BindTenantGrid(); };
            btnEdit.Click += async (s, e) => await Run(EditSelected);
            btnActivate.Click += async (s, e) => await Run(ActivateSelectedAsync);
            btnFeatures.Click += async (s, e) => await Run(ShowSelectedPlan);
            dgv.CellDoubleClick += async (s, e) => { if (e.RowIndex >= 0) await Run(ShowSelectedPlan); };
            dgv.SelectionChanged += (s, e) => UpdateActions();
            dgvPayments.SelectionChanged += (s, e) => UpdateActions();
            btnIncomeLoad.Click += async (s, e) => await Run(LoadIncomeAsync);
            btnRecordPayment.Click += async (s, e) => await Run(RecordPayment);
            btnVoidPayment.Click += async (s, e) => await Run(VoidSelected);
            btnExportIncome.Click += async (s, e) =>
            {
                if (_income == null) return;
                using var operation = UiOperationScope.TryBegin(this);
                if (operation == null) return;
                var report = PlatformBilling.Evidence(_income);
                await ReportPdfExporter.ExportAsync(this, btnExportIncome, report, false);
                UpdateActions();
            };
            dtpFrom.ValueChanged += (s,e) => InvalidateIncome("Period changed. Load the selected period before exporting.");
            dtpTo.ValueChanged += (s,e) => InvalidateIncome("Period changed. Load the selected period before exporting.");
            tabs.SelectedIndexChanged += async (s,e) =>
            {
                if (!_binding && _loadFromApi && tabs.SelectedTab == incomePage && _income == null && _catalog?.CanWrite == true)
                    await Run(LoadIncomeAsync);
            };
            UiTheme.Polish(this);
            UpdateActions();
        }

        private void ConfigureGrids()
        {
            GridHelper.EnsureColumns(dgv,
                new GridColumn("Code", "Tenant", "Code") { Width = 100, Fill = false },
                new GridColumn("CompanyName", "Company", "CompanyName"),
                new GridColumn("TenantTier", "Tier", "TenantTier") { Width = 100, Fill = false },
                new GridColumn("SubscriptionStatus", "Status", "SubscriptionStatus") { Width = 100, Fill = false },
                new GridColumn("StartDate", "Start", "StartDate") { Width = 100, Fill = false },
                new GridColumn("EndDate", "End", "EndDate") { Width = 100, Fill = false },
                new GridColumn("SeatLimit", "Seats", "SeatLimit") { Width = 65, Fill = false },
                new GridColumn("MonthlyFee", "Monthly fee (PHP)", "MonthlyFee") { Width = 140, Fill = false },
                new GridColumn("DatabaseMode", "Mode", "DatabaseMode") { Width = 75, Fill = false });
            GridHelper.EnsureColumns(dgvPayments,
                new GridColumn("PaidOn", "Payment date", "PaidOn") { Width = 115, Fill = false },
                new GridColumn("TenantCode", "Tenant", "TenantCode") { Width = 100, Fill = false },
                new GridColumn("Tier", "Tier", "Tier") { Width = 100, Fill = false },
                new GridColumn("Amount", "Amount (PHP)", "Amount") { Width = 130, Fill = false },
                new GridColumn("Reference", "Reference", "Reference"),
                new GridColumn("Method", "Method", "Method") { Width = 90, Fill = false },
                new GridColumn("Status", "Status", "Status") { Width = 100, Fill = false },
                new GridColumn("RecordedBy", "Recorded by", "RecordedBy") { Width = 110, Fill = false },
                new GridColumn("VoidReason", "Correction reason", "VoidReason"));
            UiTheme.StyleGrid(dgv); UiTheme.StyleGrid(dgvPayments);
            foreach (var grid in new[] { dgv, dgvPayments })
            {
                grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
                grid.ColumnHeadersHeight = 48;
            }
            dgv.Columns["StartDate"].DefaultCellStyle.Format = dgv.Columns["EndDate"].DefaultCellStyle.Format = "MMM dd, yyyy";
            dgv.Columns["MonthlyFee"].DefaultCellStyle.Format = dgvPayments.Columns["Amount"].DefaultCellStyle.Format = "N2";
            dgvPayments.Columns["PaidOn"].DefaultCellStyle.Format = "MMM dd, yyyy";
            dgv.CellFormatting += (s,e) => {
                if (e.RowIndex >= 0 && dgv.Columns[e.ColumnIndex].Name == "MonthlyFee" && dgv.Rows[e.RowIndex].DataBoundItem is SubscriptionDto row && !row.HasSubscription)
                { e.Value = "Not configured"; e.FormattingApplied = true; }
            };
        }

        private async Task Run(Func<Task> action)
        {
            using var scope = UiOperationScope.TryBegin(this);
            if (scope == null) return;
            try { await action(); }
            catch (Exception ex)
            {
                lblStatus.Text = ex is ApiException ? ex.Message : "Could not complete the request. Refresh and verify saved data.";
                UiHelper.ShowError(ex);
            }
            finally { if (!IsDisposed) UpdateActions(); }
        }

        private async Task LoadCatalogAsync()
        {
            lblStatus.Text = "Loading plan catalogue…";
            try
            {
                InvalidateIncome("Catalogue refreshed. Load a period to view income.");
                BindCatalog(await ApiClient.GetAsync<PlanCatalogDto>("api/subscriptions/catalog"));
            }
            catch
            {
                _catalog = null; InvalidateIncome("Catalogue unavailable. Refresh to retry."); UpdateActions(); throw;
            }
        }

        internal void BindCatalog(PlanCatalogDto catalog)
        {
            _catalog = catalog;
            _binding = true;
            try
            {
                foreach (Control control in planCards.Controls.Cast<Control>().ToArray()) control.Dispose();
                planCards.Controls.Clear();
                var accents = new[] { UiTheme.Cobalt, Color.FromArgb(0, 112, 112), Color.FromArgb(115, 75, 190) };
                for (int i = 0; i < catalog.Plans.Count && i < 3; i++) planCards.Controls.Add(BuildCard(catalog.Plans[i], accents[i]), i, 0);
                BindTenantGrid();
                lblStatus.Text = $"{catalog.StoreMode}  |  {catalog.Tenants.Count} tenant subscriptions  |  As of {catalog.AsOfDate:MMM dd, yyyy}" +
                    (catalog.CanWrite ? "" : "  |  Read only; fees may be stale");
                if (!catalog.CanWrite) InvalidateIncome("Cloud income is unavailable offline. Reconnect to load the authoritative ledger.");
            }
            finally { _binding = false; }
            UpdateActions();
        }

        private Control BuildCard(PlanTierDto plan, Color accent)
        {
            var card = new TableLayoutPanel
            {
                Name = "Plan" + plan.Tier, Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5,
                Margin = new Padding(5), Padding = new Padding(10), BackColor = Color.White, CellBorderStyle = TableLayoutPanelCellBorderStyle.None
            };
            card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 6));
            card.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            card.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            card.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            card.Controls.Add(new Panel { BackColor = accent, Dock = DockStyle.Fill, Margin = new Padding(0) }, 0, 0);
            var name = new Label { Text = plan.Title, ForeColor = accent, Font = new Font("Segoe UI Semibold", 14),
                AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 8, 0, 3) };
            var rates = plan.Subscribers.Where(t => t.HasSubscription).Select(t => t.MonthlyFee).Distinct().OrderBy(x => x).ToList();
            string fee = rates.Count == 0 ? "Fee not configured" : rates.Count == 1 ? PlatformBilling.Money(rates[0]) + " / mo" :
                PlatformBilling.Money(rates.First()) + " – " + PlatformBilling.Money(rates.Last()) + " / mo";
            if (rates.Count > 0 && plan.Subscribers.Any(t => !t.HasSubscription)) fee += " (some not configured)";
            var price = new Label { Text = fee, Font = new Font("Segoe UI Semibold", 12), AutoSize = true, Dock = DockStyle.Fill,
                ForeColor = UiTheme.TextPrimary, Margin = new Padding(0, 2, 0, 5) };
            card.Controls.Add(name, 0, 1); card.Controls.Add(price, 0, 2);
            var body = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, WordWrap = true, DetectUrls = false,
                BackColor = Color.White, BorderStyle = BorderStyle.None, ScrollBars = RichTextBoxScrollBars.Vertical,
                Font = new Font("Segoe UI", 9.5f), Margin = new Padding(0, 5, 0, 5), ForeColor = UiTheme.TextPrimary };
            void Append(string text, bool bold = false)
            {
                body.SelectionStart = body.TextLength; body.SelectionLength = 0;
                using (var font = new Font(body.Font, bold ? FontStyle.Bold : FontStyle.Regular))
                { body.SelectionFont = font; body.SelectionColor = bold ? accent : UiTheme.TextPrimary; body.AppendText(text); }
            }
            Append(plan.Description + "\r\n\r\n");
            Append($"Active subscribers: {plan.ActiveCount}\r\n", true);
            Append("Projected monthly fees: " + PlatformBilling.Money(plan.ProjectedMonthlyFee) + "\r\n");
            if (plan.UnconfiguredActiveCount > 0) Append($"{plan.UnconfiguredActiveCount} active fee(s) not configured\r\n");
            foreach (var sub in plan.Subscribers) Append($"{sub.CompanyName} ({sub.Code}) — {sub.SubscriptionStatus}\r\n");
            if (plan.Subscribers.Count == 0) Append("No subscribed tenant yet.\r\n");
            Append($"\r\nIncluded modules ({plan.IncludedModules.Count})\r\n", true);
            foreach (var module in plan.IncludedModules) Append("✓  " + module + "\r\n");
            Append("\r\nRole and branch permissions still apply.");
            body.Select(0, 0); body.ScrollToCaret();
            card.Controls.Add(body, 0, 3);
            var manage = ButtonFor("View subscribers", UiTheme.StylePrimary);
            manage.BackColor = accent; manage.Dock = DockStyle.Fill; manage.Margin = new Padding(0, 6, 0, 0);
            manage.Click += (s,e) =>
            {
                cboTierFilter.SelectedItem = plan.Tier;
                tabs.SelectedTab = tenantsPage;
                if (dgv.Rows.Count == 1) dgv.Rows[0].Selected = true;
                UpdateActions();
            };
            card.Controls.Add(manage, 0, 4);
            card.SizeChanged += (s,e) => {
                int w = Math.Max(100, card.ClientSize.Width - card.Padding.Horizontal - 2);
                name.MaximumSize = price.MaximumSize = new Size(w, 0);
            };
            return card;
        }

        private void BindTenantGrid()
        {
            var filter = cboTierFilter.SelectedItem as string;
            var rows = (_catalog?.Tenants ?? new List<SubscriptionDto>()).Where(t => filter == "All tiers" || filter == t.TenantTier).ToList();
            GridHelper.BindList(dgv, rows);
            UpdateActions();
        }
        private SubscriptionDto Selected => dgv.SelectedRows.Count > 0 ? dgv.SelectedRows[0].DataBoundItem as SubscriptionDto : null;
        private SubscriptionPaymentDto SelectedPayment => dgvPayments.SelectedRows.Count > 0 ? dgvPayments.SelectedRows[0].DataBoundItem as SubscriptionPaymentDto : null;
        private void UpdateActions()
        {
            bool writable = _catalog?.CanWrite == true;
            btnEdit.Enabled = btnActivate.Enabled = writable && Selected != null;
            btnFeatures.Enabled = Selected != null && _catalog != null;
            btnIncomeLoad.Enabled = btnRecordPayment.Enabled = writable;
            btnVoidPayment.Enabled = writable && _income != null && SelectedPayment != null && !SelectedPayment.VoidedAtUtc.HasValue;
            btnExportIncome.Enabled = writable && _income != null;
        }

        private async Task ShowSelectedPlan()
        {
            if (Selected == null) return;
            var d = await ApiClient.GetAsync<SubscriptionPlanDetailsDto>($"api/subscriptions/{Selected.Id}/features");
            using var dialog = new Form { Text = $"{d.Company} — {d.Tier} role permissions", Size = new Size(680, 560),
                StartPosition = FormStartPosition.CenterParent, MinimumSize = new Size(440, 350) };
            var body = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, WordWrap = true, ScrollBars = ScrollBars.Vertical,
                Font = new Font("Segoe UI", 10.5f), Text =
                $"Tenant: {d.TenantCode} | Tier: {d.Tier}\r\nStatus: {d.Status} | Expires: {d.EndDate:d} | Seats recorded: {d.SeatLimit}\r\n\r\n" +
                string.Join("\r\n\r\n", d.ModulesByRole.Select(r => r.Key.ToUpperInvariant() + "\r\n" +
                    string.Join("\r\n", r.Value.Select(m => "• " + m + (RoleAccess.IsReadOnly(r.Key, m) ? " (view only)" : ""))))) +
                "\r\n\r\nBranch and evidence/approval restrictions still apply." };
            dialog.Controls.Add(body);
            dialog.ShowDialog(this);
        }

        private async Task EditSelected()
        {
            if (Selected == null || _catalog?.CanWrite != true) return;
            using var editor = new SubscriptionEditForm(Selected);
            if (editor.ShowDialog(this) == DialogResult.OK) { InvalidateIncome("Fees changed. Reload income."); await LoadCatalogAsync(); }
        }
        private async Task ActivateSelectedAsync()
        {
            if (Selected == null || _catalog?.CanWrite != true) return;
            if (!UiHelper.Confirm($"Activate or renew {Selected.CompanyName}? This does not record a payment.")) return;
            await ApiClient.ActivateSubscriptionAsync(Selected.Id);
            InvalidateIncome("Subscription changed. Reload income."); await LoadCatalogAsync();
        }

        private void InvalidateIncome(string notice)
        {
            _income = null; lblIncomeSummary.Text = notice; GridHelper.BindList(dgvPayments, new List<SubscriptionPaymentDto>()); UpdateActions();
        }

        private async Task LoadIncomeAsync()
        {
            if (_catalog?.CanWrite != true) { InvalidateIncome("Authoritative billing store is not available."); return; }
            InvalidateIncome("Loading subscription income…");
            if (dtpFrom.Value.Date > dtpTo.Value.Date) { lblIncomeSummary.Text = "From must be on or before To."; return; }
            var report = await ApiClient.GetAsync<SubscriptionIncomeDto>($"api/subscriptions/income?from={dtpFrom.Value:yyyy-MM-dd}&to={dtpTo.Value:yyyy-MM-dd}");
            BindIncome(report);
        }

        internal void BindIncome(SubscriptionIncomeDto report)
        {
            _income = report;
            GridHelper.BindList(dgvPayments, report.Payments);
            lblIncomeSummary.Text = $"COLLECTED {PlatformBilling.Money(report.CollectedTotal)}  |  {report.CollectedCount} receipt(s)  |  Voided {PlatformBilling.Money(report.VoidedTotal)}\r\n" +
                $"CURRENT MONTHLY PROJECTION (not collected): {PlatformBilling.Money(report.ProjectedMonthlyFee)}  |  {report.UnconfiguredActiveCount} fee(s) not configured\r\n" +
                $"{report.From:MMM dd, yyyy} – {report.To:MMM dd, yyyy}  |  {report.StoreMode}";
            UpdateActions();
        }
        private async Task RecordPayment()
        {
            if (_catalog?.CanWrite != true) return;
            using var dialog = new SubscriptionPaymentForm(_catalog.Tenants);
            if (dialog.ShowDialog(this) == DialogResult.OK) { InvalidateIncome("Payment recorded. Reloading…"); await LoadIncomeAsync(); }
        }
        private async Task VoidSelected()
        {
            var row = SelectedPayment;
            if (_catalog?.CanWrite != true || row == null || row.VoidedAtUtc.HasValue) return;
            using var reason = new ReasonPromptDialog("Void erroneous receipt", $"Void {row.Reference} ({PlatformBilling.Money(row.Amount)})? This corrects a recorded entry; it does not refund or transfer money.");
            if (reason.ShowDialog(this) != DialogResult.OK) return;
            await ApiClient.PostAsync<SubscriptionPaymentDto>($"api/subscriptions/payments/{row.Id}/void", new SubscriptionPaymentVoidDto { Reason = reason.ReasonText });
            InvalidateIncome("Receipt corrected. Reloading…"); await LoadIncomeAsync();
        }
    }
}
