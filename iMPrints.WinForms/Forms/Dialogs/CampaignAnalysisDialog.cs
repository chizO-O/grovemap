using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Models;
using iMPrints.WinForms.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace iMPrints.WinForms.Forms.Dialogs
{
    /// <summary>Presentation-only copy of the selected campaign. Original evidence is never rewritten.</summary>
    internal sealed class CampaignDecisionView
    {
        public string Kind, Name, Problem, Solution, Reason, Outcome, History, BasisTitle,
            BasisKey, BasisType, Metric, Status, EvidenceStatus, SnapshotJson, FilterJson, PointKey;
        public int Id;
        public int? BranchId;
        public DateTime? CapturedAt, EvidenceFrom, EvidenceTo;

        private static string Show(string value) => string.IsNullOrWhiteSpace(value) ? "Not recorded" : value;
        private static string Date(DateTime? value) => value.HasValue ? value.Value.ToString("MMM d, yyyy") : "Not recorded";
        private static string Timestamp(DateTime? value) => value.HasValue ? value.Value.ToString("u") : "Not recorded";

        public static CampaignDecisionView ForRetention(RetentionActionDto r) => new CampaignDecisionView
        {
            Kind = "retention", Id = r.Id, Name = Show(r.CustomerName) + " • " + Show(r.ActionType),
            Problem = r.ProblemStatement, Solution = r.SolutionStatement, Reason = r.Reason,
            Outcome = "Expected outcome: " + Show(r.ExpectedOutcome) + "\r\nRecorded conversion: " + Show(r.ConversionOutcome),
            Status = Show(r.Status) + "  |  Approval: " + Show(r.ApprovalStatus) + "  |  Sync: " + Show(r.ApprovalSyncStatus),
            BranchId = r.BranchId, BasisTitle = r.BasisTitle, BasisType = r.BasisType, BasisKey = r.BasisKey,
            Metric = r.BasisMetricSnapshot, EvidenceStatus = r.EvidenceStatus, CapturedAt = r.BasisCapturedAtUtc,
            EvidenceFrom = r.EvidenceFrom, EvidenceTo = r.EvidenceTo, SnapshotJson = r.BasisEvidenceRowsJson,
            FilterJson = r.BasisFilterJson, PointKey = r.EvidencePointKey,
            History = "Customer: " + Show(r.CustomerName) + "\r\nAction: " + Show(r.ActionType) + " via " + Show(r.Channel) +
                "\r\nCampaign period: " + Date(r.StartDate) + " – " + Date(r.EndDate) +
                "\r\n\r\nSubmitted by: " + Show(r.CreatedByName) + " (" + Show(r.CreatedByRole) + ")\r\nSubmitted at: " + Timestamp(r.CreatedAtUtc ?? r.CreatedAt) +
                "\r\n\r\nApproval: " + Show(r.ApprovalStatus) + "\r\nApproved by: " + Show(r.ApprovedByName) +
                "\r\nApproved at: " + Timestamp(r.ApprovedAtUtc) + "\r\nApproval notes: " + Show(r.ApprovalNotes) +
                "\r\nSynchronization: " + Show(r.ApprovalSyncStatus) + "\r\n\r\nExecution: " + Show(r.Status) +
                "\r\nSent at: " + Timestamp(r.SentAt) + "\r\nOutcome: " + Show(r.ConversionOutcome) + "\r\nReference: " + Show(r.CorrelationId)
        };

        public static CampaignDecisionView ForPromotion(PromotionDto p) => new CampaignDecisionView
        {
            Kind = "promotion", Id = p.Id, Name = Show(p.Name) + " • " + Show(p.Code),
            Problem = p.Problem, Solution = p.Solution, Reason = p.ReasonText,
            Outcome = "Target segment: " + Show(p.TargetSegment) + "\r\nOffer: " + p.Value.ToString("0.##") +
                (p.DiscountType == "Percent" ? "%" : " (" + Show(p.DiscountType) + ")") +
                "\r\nRecorded uses: " + p.UsageCount,
            Status = (p.IsActive ? "Active" : "Inactive") + "  |  Approval: " + Show(p.ApprovalStatus) + "  |  Sync: " + Show(p.ApprovalSyncStatus),
            BranchId = p.BranchId, BasisTitle = p.BasisTitle, BasisType = p.BasisType, BasisKey = p.BasisKey,
            Metric = p.BasisMetricSnapshot, EvidenceStatus = p.EvidenceStatus, CapturedAt = p.BasisCapturedAtUtc,
            EvidenceFrom = p.EvidenceFrom, EvidenceTo = p.EvidenceTo, SnapshotJson = p.BasisEvidenceRowsJson,
            FilterJson = p.BasisFilterJson, PointKey = p.EvidencePointKey,
            History = "Promotion: " + Show(p.Code) + " — " + Show(p.Name) +
                "\r\nValidity: " + Date(p.ValidFrom) + " – " + Date(p.ValidTo) + "\r\nTarget: " + Show(p.TargetSegment) +
                "\r\n\r\nSubmitted by: " + Show(p.CreatedByName) + " (" + Show(p.CreatedByRole) + ")\r\nSubmitted at: " + Timestamp(p.CreatedAtUtc) +
                "\r\n\r\nApproval: " + Show(p.ApprovalStatus) + "\r\nApproved by: " + Show(p.ApprovedByName) +
                "\r\nApproved at: " + Timestamp(p.ApprovedAtUtc) + "\r\nApproval notes: " + Show(p.ApprovalNotes) +
                "\r\nSynchronization: " + Show(p.ApprovalSyncStatus) + "\r\n\r\nActive: " + (p.IsActive ? "Yes" : "No") +
                "\r\nRecorded uses: " + p.UsageCount
        };
    }

    /// <summary>Same chart component and visual language as the KPI/graph EvidenceForm.</summary>
    public sealed partial class CampaignAnalysisDialog : Form
    {
        private CampaignDecisionView _decision;
        private DashboardDrilldownDto _saved;
        private CampaignAnalysis _live;

        public CampaignAnalysisDialog()
        {
            InitializeComponent();
        }

        internal static async Task ShowAsync(Form owner, CampaignDecisionView decision)
        {
            string endpoint = "api/retention-actions/analysis/" + decision.Kind + "/" + decision.Id;
            bool refresh;
            do
            {
                CampaignAnalysis data;
                owner.UseWaitCursor = true;
                try { data = await ApiClient.GetAsync<CampaignAnalysis>(endpoint) ?? new CampaignAnalysis(); }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError(ex.ToString());
                    data = new CampaignAnalysis { Narrative = "Live performance is unavailable. The original decision is still available." };
                }
                finally { if (!owner.IsDisposed) owner.UseWaitCursor = false; }
                if (owner.IsDisposed) return;
                using (var view = new CampaignAnalysisDialog(decision, data))
                {
                    if (!Session.WorkspaceAllBranches && (Session.Role == "AdminOwner" || Session.Role == "Manager"))
                        view.AddInputs(endpoint, decision.Kind == "promotion");
                    refresh = view.ShowDialog(owner) == DialogResult.Retry;
                }
            } while (refresh && !owner.IsDisposed);
        }

        private CampaignAnalysisDialog(CampaignDecisionView decision, CampaignAnalysis data) : this()
        {
            _decision = decision;
            _live = data;
            UiTheme.StyleForm(this);
            Text = "Campaign evidence • " + decision.Name;
            lblSubject.Text = decision.Name;
            lblBreadcrumb.Text = "Promotions & Retentions  ›  " + (decision.Kind == "promotion" ? "Promotion" : "Retention action") + " #" + decision.Id;
            lblScope.Text = decision.Status + (decision.BranchId.HasValue ? "  |  Branch #" + decision.BranchId : "");
            lblSubject.Font = UiTheme.H1;
            lblBreadcrumb.ForeColor = lblScope.ForeColor = UiTheme.TextMuted;
            foreach (var label in new[] { lblBasis, lblAnalysis, lblRows, lblTimeline, lblPerformance })
                label.Font = UiTheme.H2;
            lblMetric.Font = new Font("Segoe UI Semibold", 17F);
            lblMetric.ForeColor = UiTheme.Cobalt;
            lblBasisRange.ForeColor = UiTheme.TextMuted;
            UiTheme.StylePrimary(btnOriginal);
            UiTheme.StyleSecondary(btnLive);
            UiTheme.StyleSecondary(btnClose);
            foreach (var grid in new[] { gridSaved, gridOrigins, gridOrders })
            {
                UiTheme.StyleGrid(grid);
                grid.AutoGenerateColumns = false;
                grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            }

            BindDecision();
            txtHistory.Text = decision.History;
            txtPerformance.Text = string.IsNullOrWhiteSpace(data.Narrative) ? "No live performance summary is available." : data.Narrative;
            BindRecords(gridOrigins, data.Origins);
            BindRecords(gridOrders, data.Orders);
            lblPerformance.Text = "Campaign performance • " + gridOrigins.Rows.Count + " data origins";
            gridOrders.CellDoubleClick += async (s, e) =>
            {
                if (e.RowIndex < 0 || !gridOrders.Columns.Contains("OrderId")) return;
                string id = Convert.ToString(gridOrders.Rows[e.RowIndex].Cells["OrderId"].Value);
                if (int.TryParse(id, out int orderId) && orderId > 0)
                    await TransactionDialog.OpenAsync(this, "orders/" + orderId, _live.BranchId ?? _decision.BranchId, Text);
            };
            gridOrigins.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) tabs.SelectedTab = pageOrders; };
        }

        private static string Display(string value, string fallback = "Not documented") =>
            string.IsNullOrWhiteSpace(value) ? fallback : value;

        private void BindDecision()
        {
            if (!string.IsNullOrWhiteSpace(_decision.SnapshotJson))
            {
                try
                {
                    _saved = JsonConvert.DeserializeObject<DashboardDrilldownDto>(_decision.SnapshotJson);
                    if (string.IsNullOrWhiteSpace(_saved?.Code)) _saved = null;
                }
                catch (JsonException ex) { System.Diagnostics.Trace.TraceWarning(ex.Message); }
            }
            bool hasSaved = _saved != null;
            bool hasVisual = hasSaved && !string.IsNullOrWhiteSpace(_saved.Visual?.Code) &&
                _saved.Visual.Points != null && !string.IsNullOrWhiteSpace(_saved.Visual.Title);
            lblBasis.Text = Display(_decision.BasisTitle, Display(_saved?.Title, "Decision evidence"));
            lblMetric.Text = Display(_decision.Metric, Display(_saved?.FinalValue, "No saved value"));
            string type = Display(_decision.BasisType, Display(_saved?.Kind, "Basis"));
            string code = Display(_decision.BasisKey, Display(_saved?.Code, "Not recorded"));
            string dates = hasSaved && _saved.From != default(DateTime) && _saved.To != default(DateTime)
                ? _saved.From.ToString("MMM d, yyyy") + " – " + _saved.To.ToString("MMM d, yyyy")
                : (_decision.EvidenceFrom.HasValue && _decision.EvidenceTo.HasValue
                    ? _decision.EvidenceFrom.Value.ToString("MMM d, yyyy") + " – " + _decision.EvidenceTo.Value.ToString("MMM d, yyyy")
                    : "Date range not recorded");
            lblBasisRange.Text = type + " • " + code + "\r\n" + dates + "\r\n" + Display(_decision.EvidenceStatus, "Evidence status not recorded") +
                (_decision.CapturedAt.HasValue ? " • Saved " + _decision.CapturedAt.Value.ToString("MMM d, yyyy") : "");
            visual.Data = hasVisual ? _saved.Visual : null;
            visual.Selection = _saved?.SelectionLabel;
            visual.Visible = hasVisual;
            lblMissingVisual.Visible = !hasVisual;
            lblMissingVisual.Text = hasSaved ? "Saved report has no chart preview.\r\nOpen original evidence for the full report." :
                "No readable verified snapshot is attached.\r\nThe campaign documentation remains available.";
            btnOriginal.Enabled = hasSaved;
            // Keep the existing definition guard; never compare a legacy definition against a different metric.
            btnLive.Enabled = hasSaved && _saved.BasisDefinitionVersion == (iMPrints.Domain.Entities.EvidenceBasisCatalog.Find(_saved.Kind == "G" ? "Graph" : "KPI", _saved.Code)?.Version ?? -1)
                && !string.Equals(_decision.EvidenceStatus, "LegacyUnverified", StringComparison.OrdinalIgnoreCase);
            AppendSection("Problem identified", _decision.Problem);
            AppendSection("Proposed solution", _decision.Solution);
            AppendSection("Documented reason", _decision.Reason);
            AppendSection("Expected / recorded outcome", _decision.Outcome);
            txtDecision.SelectionStart = 0;
            txtDecision.ScrollToCaret();
            if (hasSaved && _saved.Columns != null && _saved.Rows != null)
            {
                var columns = _saved.Columns.Where(c => c != null && !string.IsNullOrWhiteSpace(c.Name))
                    .GroupBy(c => c.Name).Select(g => g.First()).ToArray();
                foreach (var c in columns)
                    gridSaved.Columns.Add(c.Name, Display(c.Header, c.Name));
                if (columns.Length > 0)
                    foreach (var r in _saved.Rows.Where(r => r?.Cells != null))
                        gridSaved.Rows.Add(columns.Select(c => r.Cells.TryGetValue(c.Name, out var val) ? val : "").ToArray());
            }
            lblRows.Text = "Saved supporting records • " + gridSaved.Rows.Count + " rows";
            if (!hasSaved) lblRows.Text = "Saved supporting records • No readable snapshot";
            else if (gridSaved.Rows.Count == 0) lblRows.Text = "Saved supporting records • No rows recorded";
        }

        private void AppendSection(string title, string body)
        {
            txtDecision.SelectionStart = txtDecision.TextLength;
            txtDecision.SelectionLength = 0;
            using (var heading = new Font("Segoe UI Semibold", 10.5F))
            using (var regular = new Font("Segoe UI", 10F))
            {
                txtDecision.SelectionFont = heading;
                txtDecision.SelectionColor = UiTheme.CobaltDark;
                txtDecision.AppendText(title + "\r\n");
                txtDecision.SelectionFont = regular;
                txtDecision.SelectionColor = UiTheme.TextPrimary;
                txtDecision.AppendText(Display(body) + "\r\n\r\n");
            }
        }

        private static void BindRecords(DataGridView grid, List<Dictionary<string, string>> records)
        {
            var rows = (records ?? new List<Dictionary<string, string>>()).Where(r => r != null).ToList();
            var keys = rows.SelectMany(r => r.Keys).Where(k => !string.IsNullOrWhiteSpace(k)).Distinct().ToArray();
            foreach (var key in keys) grid.Columns.Add(key, key);
            if (keys.Length == 0) return;
            foreach (var row in rows)
                grid.Rows.Add(keys.Select(k => row.TryGetValue(k, out var v) ? v : "").ToArray());
            grid.ClearSelection();
        }

        private string OriginalPointKey()
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(_decision.FilterJson))
                {
                    var f = JObject.Parse(_decision.FilterJson);
                    var key = (string)(f["Key"] ?? f["key"]);
                    if (!string.IsNullOrWhiteSpace(key)) return key;
                }
            }
            catch (JsonException) { }
            return !string.IsNullOrWhiteSpace(_decision.PointKey) ? _decision.PointKey : _saved.SelectionLabel;
        }

        private void btnOriginal_Click(object sender, EventArgs e)
        {
            if (_saved == null) return;
            try
            {
                if (visual.Data != null)
                {
                    using (var view = new EvidenceForm(_saved, true)) view.ShowDialog(this);
                }
                else
                {
                    using (var view = new InsightDialog(new InsightRequest
                    {
                        Code = _saved.Code, Kind = _saved.Kind, Title = "Original evidence: " + _saved.Title,
                        Key = OriginalPointKey(), From = _saved.From, To = _saved.To,
                        BranchId = _decision.BranchId ?? _saved.BranchId, SnapshotJson = _decision.SnapshotJson
                    })) view.ShowDialog(this);
                }
            }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        private async void btnLive_Click(object sender, EventArgs e)
        {
            if (_saved == null || !btnLive.Enabled) return;
            btnLive.Enabled = false;
            try
            {
                var current = await ApiClient.GetDrilldownAsync(_saved.Code, _saved.Kind, OriginalPointKey(),
                    _saved.From, _saved.To, _decision.BranchId ?? _saved.BranchId);
                if (IsDisposed) return;
                if (current == null || current.BasisDefinitionVersion != _saved.BasisDefinitionVersion)
                {
                    UiHelper.Warn("The current definition differs from the saved evidence. A like-for-like comparison is unavailable.");
                    return;
                }
                current.CanPropose = false;
                current.AnalysisText = "Saved result: " + Display(_saved.FinalValue) + " • Current result: " + Display(current.FinalValue) +
                    "\r\n" + current.AnalysisText;
                if (current.Visual != null)
                {
                    using (var page = new EvidenceForm(current, false)) page.ShowDialog(this);
                }
                else
                {
                    // Display the fetched report without allowing a new proposal or modifying any campaign.
                    using (var page = new InsightDialog(new InsightRequest
                    {
                        Code = current.Code, Kind = current.Kind, Title = "Live comparison: " + current.Title,
                        From = current.From, To = current.To, BranchId = current.BranchId,
                        SnapshotJson = JsonConvert.SerializeObject(current)
                    })) page.ShowDialog(this);
                }
            }
            catch (Exception ex) { if (!IsDisposed) UiHelper.ShowError(ex); }
            finally { if (!IsDisposed) btnLive.Enabled = true; }
        }

        private void AddInputs(string endpoint, bool promotion)
        {
            var tab = new TabPage("Record results");
            var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(12) };
            tab.Controls.Add(panel);
            tabs.TabPages.Add(tab);
            void Caption(string title) => panel.Controls.Add(new Label { Text = title, AutoSize = true, Margin = new Padding(4, 12, 4, 4) });
            void Submit(string label, Func<object> payload)
            {
                var button = new Button { Text = label, Width = 250, Height = 36 };
                UiTheme.StylePrimary(button);
                button.Click += async (s, e) =>
                {
                    if (!UiHelper.Confirm(label + "? This entry cannot be changed here.")) return;
                    button.Enabled = false;
                    try
                    {
                        await ApiClient.PostAsync<int>(endpoint, payload());
                        DialogResult = DialogResult.Retry;
                    }
                    catch (Exception ex) { UiHelper.ShowError(ex); }
                    finally { if (!button.IsDisposed) button.Enabled = true; }
                };
                panel.Controls.Add(button);
            }
            if (promotion)
            {
                Caption("Customer ID • register eligibility before recording redemption");
                var customer = new NumericUpDown { Width = 200, Maximum = int.MaxValue, Minimum = 1 };
                panel.Controls.Add(customer);
                Submit("Register eligible customer", () => new { CustomerId = customer.Value });
                var redeemed = new DateTimePicker { Format = DateTimePickerFormat.Short };
                panel.Controls.Add(redeemed);
                Submit("Record redemption", () => new { CustomerId = customer.Value, Redeemed = redeemed.Value.Date });
            }
            Caption("Total campaign spend (₱)");
            var spend = new NumericUpDown { DecimalPlaces = 2, Maximum = 1000000000, Width = 200 };
            panel.Controls.Add(spend);
            Caption("Contribution margin (%)");
            var margin = new NumericUpDown { DecimalPlaces = 2, Maximum = 100, Width = 200 };
            panel.Controls.Add(margin);
            Submit("Record spend and margin", () => new { Spend = spend.Value, MarginPercent = margin.Value });
        }
    }
}
