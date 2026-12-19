using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Models;
using iMPrints.WinForms.Services;
using Newtonsoft.Json.Linq;

namespace iMPrints.WinForms.Forms.Dialogs
{
    /// <summary>
    /// Insight dialog opened from a clicked KPI tile, chart point or report row:
    /// Analysis / Data Report (table or graph, totals, PDF) / How it was computed / Action.
    /// A banner states whether the report total reconciles with the value that was clicked.
    /// Layout lives in InsightDialog.Designer.cs.
    /// </summary>
    public partial class InsightDialog : Form
    {
        private static readonly Regex NumberPattern = new Regex(@"-?\d[\d,]*(?:\.\d+)?", RegexOptions.Compiled);

        private readonly InsightRequest _request;
        private DashboardDrilldownDto _drill;

        private readonly Button route = new Button { Dock = DockStyle.Top, Height = 40, Enabled = false };
        private readonly Button back = new Button { Dock = DockStyle.Left, Width = 84, Text = "‹ Back" };

        private void UpdatePath()
        {
            string path = "Dashboard  ›  " + _request.Title;
            if (!string.IsNullOrEmpty(_request.Key)) path += "  ›  " + _request.Key;
            Text = path + "  ›  " + tabs.SelectedTab.Text;
            back.Enabled = tabs.SelectedTab != tabAnalysis;
        }

        private async void OpenRecord(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || _drill == null || _request.SnapshotJson != null) return;
            var row = dgvReport.Rows[e.RowIndex].Tag as DrilldownRowDto;
            if (row == null) return;
            if (row.Cells.TryGetValue("CustomerId", out var customer) && int.TryParse(customer, out int customerId))
            {
                _request.CustomerId = customerId;
                _request.CustomerName = row.Cells.TryGetValue("Customer", out var name) ? name : "#" + customer;
                FillAction();
            }
            if (row.Cells.TryGetValue("OrderId", out var order) && !string.IsNullOrWhiteSpace(order))
                await TransactionDialog.OpenAsync(this, "orders/" + order, _drill.BranchId, Text);
            else if (row.Cells.TryGetValue("LeadId", out var lead))
                await TransactionDialog.OpenAsync(this, "leads/" + lead, _drill.BranchId, Text);
        }

        public InsightDialog(InsightRequest request)
        {
            _request = request;
            InitializeComponent();
            UiTheme.StyleForm(this);
            UiTheme.StylePrimary(btnCreateRetention);
            UiTheme.StyleSecondary(btnExportPdf);
            btnExportPdf.Enabled = false;
            UiTheme.StyleSecondary(btnClose);
            UiTheme.StyleSecondary(btnRetry);
            ShowReportView(true);
            UiTheme.StylePrimary(route);
            UiTheme.StyleSecondary(back);
            tabAnalysis.Controls.Add(route);
            route.SendToBack();
            route.Click += (s, e) => tabs.SelectedTab = string.IsNullOrEmpty(_request.Key) ? tabHow : tabReport;
            lblTotals.Cursor = Cursors.Hand;
            lblTotals.Click += (s, e) => tabs.SelectedTab = tabHow;
            back.Click += (s, e) => tabs.SelectedTab = tabAnalysis;
            lblContext.Controls.Add(back);
            lblContext.Padding = new Padding(104, 8, 0, 0);
            back.Dock = DockStyle.None;
            back.Location = new Point(8, 1);
            back.Height = 32;
            tabs.SelectedIndexChanged += (s, e) => UpdatePath();
            dgvReport.CellClick += OpenRecord;

            Text = string.IsNullOrWhiteSpace(request.Title) ? "Insight" : "Insight — " + request.Title;
            lblContext.Text = BuildContextLine();
            lblContext.ForeColor = UiTheme.CobaltDark;
            btnCreateRetention.Enabled = false;
            btnCreatePromotion.Enabled = false;
        }

        private async void InsightDialog_Load(object sender, EventArgs e)
        {
            await LoadDrilldownAsync();
        }

        private async void btnRetry_Click(object sender, EventArgs e)
        {
            await LoadDrilldownAsync();
        }

        private string BuildContextLine()
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(_request.Title)) parts.Add(_request.Title);
            if (!string.IsNullOrWhiteSpace(_request.Key)) parts.Add(_request.Key);
            parts.Add(_request.From.ToString("dd MMM yyyy") + " – " + _request.To.ToString("dd MMM yyyy"));
            return string.Join("   ·   ", parts);
        }

        // ------------------------------------------------------------------ loading

        private async Task LoadDrilldownAsync()
        {
            btnExportPdf.Enabled = false;
            ShowStatus("Loading evidence from the API…", false);
            try
            {
                _drill = string.IsNullOrWhiteSpace(_request.SnapshotJson) ? await ApiClient.GetDrilldownAsync(_request.Code, _request.Kind, _request.Key, _request.From, _request.To, _request.BranchId) : Newtonsoft.Json.JsonConvert.DeserializeObject<DashboardDrilldownDto>(_request.SnapshotJson);
                if (_drill == null) throw new InvalidOperationException("The API returned no drilldown data.");
                pnlStatus.Visible = false;
                route.Text = _drill.FinalValue + (string.IsNullOrEmpty(_request.Key) ? "   ›   How this was calculated" : "   ›   View supporting records");
                route.Enabled = true;
                UpdatePath();
                FillAnalysis();
                FillReport();
                FillHow();
                FillAction();
                EvaluateReconciliation();
                btnExportPdf.Enabled = true;
            }
            catch (Exception ex)
            {
                _drill = null;
                txtAnalysis.Text = BuildClickedBlock() + _request.Description;
                txtImplication.Text = _request.Implication;
                ShowStatus("Could not load the evidence: " + ex.Message, true);
            }
        }

        private void ShowStatus(string message, bool isError)
        {
            pnlStatus.Visible = true;
            lblLoading.Text = message;
            lblLoading.ForeColor = isError ? UiTheme.Danger : UiTheme.TextMuted;
            btnRetry.Visible = isError;
            lblReconcile.Visible = false;
        }

        // ------------------------------------------------------------------ analysis

        private string BuildClickedBlock()
        {
            var sb = new StringBuilder();
            string clicked = string.IsNullOrWhiteSpace(_request.Key) ? _request.Title : _request.Title + " › " + _request.Key;
            sb.AppendLine("Clicked : " + clicked + "  (" + _request.Code + ")");
            string value = _request.ExpectedValue.HasValue ? _request.ExpectedValue.Value.ToString("N2", CultureInfo.CurrentCulture)
                         : _request.ExpectedText;
            if (!string.IsNullOrWhiteSpace(value)) sb.AppendLine("Value   : " + value);
            sb.AppendLine("Period  : " + (_drill != null && !string.IsNullOrWhiteSpace(_drill.RangeLabel)
                ? _drill.RangeLabel
                : _request.From.ToString("dd MMM yyyy") + " – " + _request.To.ToString("dd MMM yyyy")));
            sb.AppendLine();
            return sb.ToString();
        }

        private void FillAnalysis()
        {
            string body = string.IsNullOrWhiteSpace(_drill.AnalysisText)
                ? _request.Description
                : _drill.AnalysisText + Environment.NewLine + Environment.NewLine + _request.Description;
            txtAnalysis.Text = BuildClickedBlock() + body;
            txtImplication.Text = string.IsNullOrWhiteSpace(_drill.ImplicationText) ? _request.Implication : _drill.ImplicationText;
            txtAction.Text = string.IsNullOrWhiteSpace(_drill.RecommendedAction)
                ? "Review the trend and decide whether a retention or promotional action is justified."
                : _drill.RecommendedAction;
        }

        // ------------------------------------------------------------------ data report

        private void FillReport()
        {
            var columns = _drill.Columns ?? new List<DrilldownColumnDto>();
            var rows = _drill.Rows ?? new List<DrilldownRowDto>();

            GridHelper.EnsureColumns(dgvReport, columns.Select(c => new GridColumn(c.Name, c.Header, c.Name)).ToArray());
            GridHelper.TryClear(dgvReport);
            foreach (var row in rows)
            {
                var values = columns.Select(c => row.Cells != null && row.Cells.TryGetValue(c.Name, out var v) ? v : string.Empty).ToArray();
                dgvReport.Rows[dgvReport.Rows.Add(values)].Tag = row;
            }
            UiTheme.StyleGrid(dgvReport);

            lblTotals.Text = (_drill.Totals ?? new List<DrilldownTotalDto>()).Count == 0
                ? rows.Count + " row(s)"
                : string.Join("   |   ", _drill.Totals.Select(t => t.Label + ": " + t.Value));

            BuildSupportChart();
        }

        private void BuildSupportChart()
        {
            chartSupport.Series.Clear();
            chartSupport.Legends.Clear();
            chartSupport.ChartAreas.Clear();
            var area = new ChartArea("Main");
            chartSupport.ChartAreas.Add(area);
            UiTheme.StyleChart(chartSupport);

            bool hasPoints = _drill.SupportPoints != null && _drill.SupportPoints.Count > 0;
            btnViewGraph.Enabled = hasPoints;
            if (!hasPoints)
            {
                ShowReportView(true);
                return;
            }

            bool pie = string.Equals(_drill.SupportChartType, "Pie", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(_drill.SupportChartType, "Doughnut", StringComparison.OrdinalIgnoreCase);
            var series = new Series("Support")
            {
                ChartType = pie ? SeriesChartType.Pie : SeriesChartType.Column,
                IsVisibleInLegend = pie,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };

            int i = 0;
            foreach (var p in _drill.SupportPoints)
            {
                int pt = series.Points.AddXY(p.Label, p.Value);
                series.Points[pt].Color = !string.IsNullOrWhiteSpace(p.Color) ? ColorFromBand(p.Color) : UiTheme.PaletteColor(i);
                series.Points[pt].Label = pie ? "#PERCENT{P0}" : "#VAL{N0}";
                series.Points[pt].LegendText = p.Label;
                i++;
            }
            chartSupport.Series.Add(series);

            if (pie)
            {
                chartSupport.Legends.Add(new Legend("Legend") { Docking = Docking.Right, Font = new Font("Segoe UI", 9F) });
            }
            else
            {
                area.AxisX.MajorGrid.Enabled = false;
                area.AxisX.Interval = 1;
                area.AxisX.LabelStyle.Angle = -30;
                area.AxisY.LabelStyle.Format = "N0";
                series.IsValueShownAsLabel = true;
                series["PointWidth"] = "0.6";
            }
        }

        private static Color ColorFromBand(string band)
        {
            switch (band)
            {
                case "Critical": case "High": return UiTheme.Danger;
                case "Low": case "Watch": return UiTheme.Warning;
                case "Healthy": case "Normal": case "Active": return UiTheme.Success;
                default: return UiTheme.CobaltBright;
            }
        }

        private void btnViewTable_Click(object sender, EventArgs e) { ShowReportView(true); }

        private void btnViewGraph_Click(object sender, EventArgs e) { ShowReportView(false); }

        /// <summary>Table and graph show the same rows; only one is visible at a time.</summary>
        private void ShowReportView(bool table)
        {
            dgvReport.Visible = table;
            chartSupport.Visible = !table;
            if (table) { UiTheme.StylePrimary(btnViewTable); UiTheme.StyleSecondary(btnViewGraph); }
            else { UiTheme.StyleSecondary(btnViewTable); UiTheme.StylePrimary(btnViewGraph); }
        }

        // ------------------------------------------------------------------ how it was computed

        private void FillHow()
        {
            var sb = new StringBuilder();
            sb.AppendLine("HOW THIS NUMBER WAS COMPUTED");
            sb.AppendLine("============================");
            sb.AppendLine("Range filter : " + (_drill.RangeLabel ?? (_request.From.ToString("yyyy-MM-dd") + " to " + _request.To.ToString("yyyy-MM-dd"))));
            sb.AppendLine("Final value  : " + (_drill.FinalValue ?? "(none)"));
            sb.AppendLine("Reconciles   : " + (_drill.ReconcilesWith ?? "Matches the clicked KPI / graph point."));
            sb.AppendLine();
            sb.AppendLine("Formula");
            sb.AppendLine("-------");
            sb.AppendLine(string.IsNullOrWhiteSpace(_drill.FormulaText) ? "See the report rows." : _drill.FormulaText);
            sb.AppendLine();
            sb.AppendLine("Source tables");
            sb.AppendLine("-------------");
            foreach (var table in _drill.SourceTables ?? new List<string>())
                sb.AppendLine("• " + table);
            sb.AppendLine();
            sb.AppendLine("Rows used    : " + _drill.RowCount.ToString("N0"));
            sb.AppendLine();
            sb.AppendLine("Open the Data Report tab to inspect the rows behind the total.");
            txtHow.Text = sb.ToString();
        }

        // ------------------------------------------------------------------ reconciliation

        /// <summary>
        /// Compares what the person clicked with what the drilldown computed and shows the result.
        /// Chart points: clicked value vs the API's SelectionValue. KPI tiles and report rows:
        /// the number on the tile/row vs the API's FinalValue (compared to the precision displayed).
        /// </summary>
        private void EvaluateReconciliation()
        {
            bool? ok = null;
            string clicked = null, computed = null;

            if (_request.ExpectedValue.HasValue && _drill.SelectionValue.HasValue)
            {
                decimal e = _request.ExpectedValue.Value, a = _drill.SelectionValue.Value;
                ok = Math.Abs(e - a) <= 0.01m;
                clicked = e.ToString("N2"); computed = a.ToString("N2");
            }
            else if (!string.IsNullOrWhiteSpace(_request.ExpectedText) && !string.IsNullOrWhiteSpace(_drill.FinalValue))
            {
                var e = FirstNumber(_request.ExpectedText);
                var a = FirstNumber(_drill.FinalValue);
                if (e.HasValue && a.HasValue)
                {
                    ok = Math.Abs(e.Value - a.Value) <= HalfUnit(_request.ExpectedText);
                    clicked = _request.ExpectedText; computed = _drill.FinalValue;
                }
            }

            if (ok == null) { lblReconcile.Visible = false; return; }

            lblReconcile.Visible = true;
            if (ok.Value)
            {
                lblReconcile.ForeColor = Color.FromArgb(6, 95, 70);
                lblReconcile.BackColor = Color.FromArgb(220, 252, 231);
                lblReconcile.Text = "✔ Reconciled — the report computes " + computed + ", which matches the value you clicked (" + clicked + ").";
            }
            else
            {
                lblReconcile.ForeColor = Color.FromArgb(153, 27, 27);
                lblReconcile.BackColor = Color.FromArgb(254, 226, 226);
                lblReconcile.Text = "⚠ Does not reconcile — you clicked " + clicked + " but the report computes " + computed + ". Check the date range and try again.";
            }
        }

        private static decimal? FirstNumber(string text)
        {
            var m = NumberPattern.Match(text ?? string.Empty);
            if (!m.Success) return null;
            return decimal.TryParse(m.Value.Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : (decimal?)null;
        }

        /// <summary>Half of the last displayed digit of the first number in the text (N0 → 0.5, N1 → 0.05, N2 → 0.005).</summary>
        private static decimal HalfUnit(string text)
        {
            var m = NumberPattern.Match(text ?? string.Empty);
            int decimals = 0;
            if (m.Success)
            {
                int dot = m.Value.IndexOf('.');
                if (dot >= 0) decimals = m.Value.Length - dot - 1;
            }
            return 0.5m / (decimal)Math.Pow(10, decimals) + 0.0001m;
        }

        // ------------------------------------------------------------------ action

        private void FillAction()
        {
            bool available = Session.CanAccess(iMPrints.Domain.Security.Modules.PromotionsRetentionsManagement) && (Session.Role=="AdminOwner"||Session.Role=="Manager") && _request.SnapshotJson == null && _drill != null && _drill.RowCount > 0 && _drill.SelectionValue.HasValue &&
                _request.Kind != "R" && (_request.Kind != "G" || !string.IsNullOrEmpty(_request.Key));
            btnCreatePromotion.Enabled = available;
            if (_request.CustomerId.HasValue)
            {
                lblCustomer.Text = "Customer: " + (string.IsNullOrWhiteSpace(_request.CustomerName) ? "#" + _request.CustomerId : _request.CustomerName);
                btnCreateRetention.Enabled = available;
                lblActionNote.Text = "The problem, solution and reason below the editor are pre-filled from this evidence (KPI " +
                    _request.TriggerKpiCode + ") and can be edited. A retention action must document the problem found, " +
                    "the solution chosen and a reason of at least 20 characters before it can be approved or sent.";
            }
            else
            {
                lblCustomer.Text = "No customer is linked to this point.";
                btnCreateRetention.Enabled = false;
                lblActionNote.Text = "Select a customer order in Data Report to prepare a retention action. Campaigns require a live KPI or a specific graph point.";
            }
        }

        private RetentionActionDto BuildRetentionPrefill()
        {
            string name = string.IsNullOrWhiteSpace(_request.CustomerName) ? "This customer" : _request.CustomerName;
            string range = _drill != null && !string.IsNullOrWhiteSpace(_drill.RangeLabel) ? _drill.RangeLabel
                         : _request.From.ToString("yyyy-MM-dd") + " to " + _request.To.ToString("yyyy-MM-dd");

            string kpi = _request.TriggerKpiCode;

            return new RetentionActionDto
            {
                BasisType = _request.Kind == "G" ? "Graph" : "KPI",
                BasisKey = _request.Code,
                EvidencePointKey = _request.Key,
                EvidenceFrom = _request.From,
                EvidenceTo = _request.To,
                BranchId = _drill.BranchId,
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(30),
                CustomerId = _request.CustomerId.Value,
                CustomerName = _request.CustomerName,
                TriggerKpiCode = kpi,
                BiEvidenceJson = Newtonsoft.Json.JsonConvert.SerializeObject(_drill),
                ActionType = "Loyalty",
                Channel = "SMS",
                TriggerType = "BI",
                Status = "Planned",
                ProblemStatement = name + " appears in " + _drill.Title + " for " + range + ". " + _drill.AnalysisText,
                SolutionStatement = (_drill != null && !string.IsNullOrWhiteSpace(_drill.RecommendedAction)
                                        ? _drill.RecommendedAction + " "
                                        : string.Empty) +
                                    "Offer a personalized loyalty follow-up.",
                ExpectedOutcome = name + " places a new order within 30 days of the offer.",
                Reason = "Review the supporting records for " + name + " in " + kpi + " (" + range + ") before scheduling a loyalty follow-up."
            };
        }

        private void btnCreateRetention_Click(object sender, EventArgs e)
        {
            if (!_request.CustomerId.HasValue) return;
            using (var editor = new RetentionEditorForm(BuildRetentionPrefill(), isNew: true))
            {
                if (editor.ShowDialog(this) == DialogResult.OK)
                {
                    lblActionNote.Text = "Retention action saved (" + editor.SavedDto?.CorrelationId +
                                         "). Open Promotions & Retentions Management to approve and send it.";
                    btnCreateRetention.Enabled = false;
                }
            }
        }

        private void btnCreatePromotion_Click(object sender, EventArgs e)
        {
            if (_drill == null) return;
            using (var editor = new PromotionEditorForm(new PromotionDto
            {
                BasisType = _request.Kind == "G" ? "Graph" : "KPI",
                BasisKey = _request.Code,
                EvidencePointKey = _request.Key,
                EvidenceFrom = _request.From,
                EvidenceTo = _request.To,
                BranchId = _drill.BranchId,
                TriggerKpiCode = _request.TriggerKpiCode,
                ValidFrom = DateTime.Today,
                ValidTo = DateTime.Today.AddDays(30),
                Value = 10,
                Problem = _drill.AnalysisText,
                Solution = _drill.RecommendedAction,
                ReasonText = "Proposal based on verified reporting evidence: " + _drill.Title,
                BiEvidenceJson = Newtonsoft.Json.JsonConvert.SerializeObject(_drill)
            }, true)) editor.ShowDialog(this);
        }
        private void btnPrint_Click(object sender, EventArgs e)
        {
            if (_drill == null) return;
            var lines = new List<string> { _drill.Title, _drill.BranchId.HasValue ? "Branch #" + _drill.BranchId : "All authorized data", _drill.RangeLabel, "Result: " + _drill.FinalValue, _drill.FormulaText };
            foreach (var row in _drill.Rows) lines.Add(string.Join(" | ", _drill.Columns.Select(c => c.Header + ": " + (row.Cells.TryGetValue(c.Name, out var v) ? v : ""))));
            int index = 0;
            using (var doc = new System.Drawing.Printing.PrintDocument())
            using (var font = new Font("Segoe UI", 9))
            using (var preview = new PrintPreviewDialog())
            {
                doc.BeginPrint += (a, b) => index = 0;
                doc.PrintPage += (a, b) =>
                {
                    float y = b.MarginBounds.Top; while (index < lines.Count)
                    {
                        var h = b.Graphics.MeasureString(lines[index] ?? "", font, b.MarginBounds.Width).Height + 8;
                        if (y + h > b.MarginBounds.Bottom && y > b.MarginBounds.Top) break;
                        b.Graphics.DrawString(lines[index++] ?? "", font, Brushes.Black, new RectangleF(b.MarginBounds.Left, y, b.MarginBounds.Width, h)); y += h;
                    }
                    b.HasMorePages = index < lines.Count;
                };
                preview.Document = doc; preview.ShowDialog(this);
            }
        }

        // ------------------------------------------------------------------ export

        private async void btnExportPdf_Click(object sender, EventArgs e)
        {
            await ReportPdfExporter.ExportAsync(this, btnExportPdf, _drill, !string.IsNullOrWhiteSpace(_request.SnapshotJson),
                () =>
                {
                    if (_drill.Visual != null) return ReportPdfExporter.CaptureVisual(_drill);
                    if ((_drill.SupportPoints?.Count ?? 0) == 0) return null;
                    using var stream = new MemoryStream();
                    chartSupport.SaveImage(stream, ChartImageFormat.Png);
                    return stream.ToArray();
                }, lblReconcile.Visible ? lblReconcile.Text : _drill?.ReconcilesWith);
        }
    }
}
