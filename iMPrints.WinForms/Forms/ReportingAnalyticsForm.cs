using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Forms.Components;
using iMPrints.WinForms.Forms.Dialogs;
using iMPrints.WinForms.Models;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    /// <summary>
    /// Reporting and Analytics (Command Center): date filter bar, six KPI tiles (one gauge),
    /// six large visually distinct charts, six drillable reports. All data respects From/To.
    /// </summary>
    public partial class ReportingAnalyticsForm : Form
    {
        private readonly ReportingAnalyticsModel _model = new ReportingAnalyticsModel();
        private readonly System.Windows.Forms.Timer _live = new System.Windows.Forms.Timer { Interval = 15000 };

        public ReportingAnalyticsForm()
        {
            InitializeComponent();
            TopLevel = false;
            FormBorderStyle = FormBorderStyle.None;
            Dock = DockStyle.Fill;
            ShowInTaskbar = false;

            UiTheme.StyleForm(this);
            UiTheme.StylePrimary(btnApply);
            UiTheme.StyleSecondary(btnReset);
            UiTheme.StyleSecondary(btnThisMonth);
            UiTheme.StyleSecondary(btnLast30);
            UiTheme.StyleSecondary(btnQuarter);
            UiTheme.StyleSecondary(btnYear);

            pnlFilter.BackColor = UiTheme.Surface;
            pnlError.BackColor = Color.FromArgb(255, 232, 236);
            InitFilter();

            GridHelper.EnsureColumns(dgvReports,
                new GridColumn("ReportCode", "#", "ReportCode") { Width = 60, Fill = false },
                new GridColumn("Title", "Report", "Title"),
                new GridColumn("Summary", "Summary", "Summary"),
                new GridColumn("Value", "Value", "Value") { Width = 220, Fill = false },
                new GridColumn("BusinessImplication", "Implication", "BusinessImplication"));
            UiTheme.StyleGrid(dgvReports);
            dgvReports.CellDoubleClick += (s, e) => OpenSelectedReport();

            scrollBody.MouseEnter += (s, e) => scrollBody.Focus();
            Load += async (s, e) => { await RefreshDataAsync(); if (!IsDisposed) _live.Start(); };
            _live.Tick += async (_, __) =>
            {
                if (Visible && pnlFilter.Enabled && Form.ActiveForm == TopLevelControl &&
                    dtpFrom.Value.Date == _model.From && dtpTo.Value.Date == _model.To)
                    await RefreshDataAsync();
            };
            Disposed += (_, __) => _live.Dispose();
        }

        // ---------------------------------------------------------------- page layout

        private const int TileHeight = 206;
        private const int MinTileWidth = 280;     // plus 12 px of margin
        private const int MinChartWidth = 560;    // a card is never narrower than this
        private bool _layingOut;
        private readonly List<ChartCard> _cards = new List<ChartCard>();

        private void scrollBody_SizeChanged(object sender, EventArgs e) { LayoutBody(); }

        /// <summary>
        /// Sizes the three stacked sections (KPI tiles, chart cards, reports) so the whole page
        /// scrolls vertically: large KPI tiles, 3 across when wide (2 / 1 when narrower),
        /// two chart columns when each card can stay at least 560 px wide, otherwise one.
        /// </summary>
        private void LayoutBody()
        {
            if (_layingOut || scrollBody.Width <= 0) return;
            _layingOut = true;
            try
            {
                // Always reserve the scrollbar width so showing/hiding it can never re-trigger layout.
                int w = Math.Max(MinChartWidth, scrollBody.Width - SystemInformation.VerticalScrollBarWidth - 4);

                int tileSlot = MinTileWidth + 12;
                int tileAvail = w - flTiles.Padding.Horizontal;
                int tileCols = tileAvail >= 3 * tileSlot ? 3 : tileAvail >= 2 * tileSlot ? 2 : 1;
                int tileCount = Math.Max(1, flTiles.Controls.Count);
                int tileRows = (tileCount + tileCols - 1) / tileCols;
                int tileW = tileAvail / tileCols - 12;
                foreach (Control c in flTiles.Controls) c.Size = new Size(tileW, TileHeight);
                pnlKpis.Height = tileRows * (TileHeight + 12) + flTiles.Padding.Vertical;

                int chartAvail = w - flCharts.Padding.Horizontal;
                int chartCols = chartAvail >= 2 * (MinChartWidth + 16) ? 2 : 1;
                int cardW = chartAvail / chartCols - 16;
                int cardH = chartCols == 2 ? 480 : 450;
                foreach (var card in _cards) card.Size = new Size(cardW, cardH);
                int chartRows = Math.Max(1, (_cards.Count + chartCols - 1) / chartCols);
                flCharts.Height = chartRows * (cardH + 16) + flCharts.Padding.Vertical;

                pnlContent.Height = pnlKpis.Height + flCharts.Height + pnlReports.Height;
            }
            finally { _layingOut = false; }
        }

        /// <summary>Charts swallow the mouse wheel; pass it on so the page still scrolls.</summary>
        private void ForwardWheel(object sender, MouseEventArgs e)
        {
            var pos = scrollBody.AutoScrollPosition;
            scrollBody.AutoScrollPosition = new Point(-pos.X, -pos.Y - e.Delta);
        }

        // ---------------------------------------------------------------- date filter

        private const int MaxRangeDays = 1825;                    // 5 years, same limit as the API
        private static readonly DateTime EarliestDate = new DateTime(2000, 1, 1);

        private bool _suppressFilterEvents;
        private int _requestId;
        private readonly Dictionary<string, Button> _presetButtons = new Dictionary<string, Button>();

        private void InitFilter()
        {
            _presetButtons["This Month"] = btnThisMonth;
            _presetButtons["Last 30 Days"] = btnLast30;
            _presetButtons["This Quarter"] = btnQuarter;
            _presetButtons["This Year"] = btnYear;

            _suppressFilterEvents = true;
            dtpFrom.MinDate = dtpTo.MinDate = EarliestDate;
            dtpFrom.MaxDate = dtpTo.MaxDate = DateTime.Today;       // the To date can never be in the future
            dtpFrom.Value = _model.From;
            dtpTo.Value = _model.To;
            _suppressFilterEvents = false;

            UiTheme.StyleSecondary(btnDashboardRetry);
            lblPeriod.ForeColor = UiTheme.Cobalt;
            lblStatus.ForeColor = UiTheme.TextMuted;
            lblPeriod.Text = BuildPeriodText(_model.From, _model.To, null);
            UpdateFilterState();
        }

        /// <summary>Returns the first problem with the From / To pickers, or null when the range is valid.</summary>
        private string ValidateRange()
        {
            DateTime from = dtpFrom.Value.Date, to = dtpTo.Value.Date;
            if (from > to) return "The From date cannot be later than the To date.";
            if (to > DateTime.Today) return "The To date cannot be in the future.";
            if ((to - from).Days + 1 > MaxRangeDays) return "The range cannot exceed 5 years (1,825 days).";
            return null;
        }

        /// <summary>Shows the validation error, enables/disables Apply, flags unapplied changes and highlights the active preset.</summary>
        private void UpdateFilterState()
        {
            string error = ValidateRange();
            lblFilterError.Visible = error != null;
            lblStatus.Visible = error == null;
            lblFilterError.Text = error ?? string.Empty;
            btnApply.Enabled = error == null;

            bool dirty = dtpFrom.Value.Date != _model.From || dtpTo.Value.Date != _model.To;
            if (error == null && dirty) lblStatus.Text = "Unapplied changes — press Apply.";

            string active = DetectPreset(dtpFrom.Value.Date, dtpTo.Value.Date);
            foreach (var pair in _presetButtons)
            {
                if (pair.Key == active) UiTheme.StylePrimary(pair.Value);
                else UiTheme.StyleSecondary(pair.Value);
            }
        }

        private static void GetPresetRange(string preset, out DateTime from, out DateTime to)
        {
            var today = DateTime.Today;
            to = today;
            switch (preset)
            {
                case "Last 30 Days": from = today.AddDays(-29); break;
                case "This Quarter": from = new DateTime(today.Year, (today.Month - 1) / 3 * 3 + 1, 1); break;
                case "This Year": from = new DateTime(today.Year, 1, 1); break;
                default: from = new DateTime(today.Year, today.Month, 1); break;
            }
        }

        private static string DetectPreset(DateTime from, DateTime to)
        {
            foreach (var name in new[] { "This Month", "Last 30 Days", "This Quarter", "This Year" })
            {
                GetPresetRange(name, out var f, out var t);
                if (f == from && t == to) return name;
            }
            return "Custom";
        }

        private void SetPreset(string preset)
        {
            _model.Preset = preset;
            GetPresetRange(preset, out var from, out var to);
            _suppressFilterEvents = true;
            dtpFrom.MaxDate = dtpTo.MaxDate = DateTime.Today;
            dtpFrom.Value = from;
            dtpTo.Value = to;
            _suppressFilterEvents = false;
            UpdateFilterState();
        }

        private void dtp_ValueChanged(object sender, EventArgs e)
        {
            if (_suppressFilterEvents) return;
            _model.Preset = "Custom";
            UpdateFilterState();
        }

        private void dtp_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && btnApply.Enabled) { e.SuppressKeyPress = true; btnApply.PerformClick(); }
        }

        private async void btnApply_Click(object sender, EventArgs e) { await ApplyRangeAsync(); }
        private async void btnReset_Click(object sender, EventArgs e) { SetPreset("This Month"); await ApplyRangeAsync(); }
        private async void btnThisMonth_Click(object sender, EventArgs e) { SetPreset("This Month"); await ApplyRangeAsync(); }
        private async void btnLast30_Click(object sender, EventArgs e) { SetPreset("Last 30 Days"); await ApplyRangeAsync(); }
        private async void btnQuarter_Click(object sender, EventArgs e) { SetPreset("This Quarter"); await ApplyRangeAsync(); }
        private async void btnYear_Click(object sender, EventArgs e) { SetPreset("This Year"); await ApplyRangeAsync(); }
        private async void btnDashboardRetry_Click(object sender, EventArgs e) { await RefreshDataAsync(); }

        private async Task ApplyRangeAsync()
        {
            if (ValidateRange() != null) { UpdateFilterState(); return; }
            _model.From = dtpFrom.Value.Date;
            _model.To = dtpTo.Value.Date;
            await RefreshDataAsync();
        }

        private static string FormatRange(DateTime from, DateTime to)
        {
            return from == to
                ? from.ToString("dd MMM yyyy")
                : from.ToString("dd MMM yyyy") + " – " + to.ToString("dd MMM yyyy");
        }

        /// <summary>"Showing 01 Dec 2026 – 03 Dec 2026 (3 days)  ·  compared with 28 Nov 2026 – 30 Nov 2026".</summary>
        private static string BuildPeriodText(DateTime from, DateTime to, DashboardRangeDto range)
        {
            int days = (to - from).Days + 1;
            DateTime prevTo = range != null && range.PreviousTo != default(DateTime) ? range.PreviousTo.Date : from.AddDays(-1);
            DateTime prevFrom = range != null && range.PreviousFrom != default(DateTime) ? range.PreviousFrom.Date : prevTo.AddDays(-(days - 1));
            return "Showing " + FormatRange(from, to) + " (" + days + (days == 1 ? " day" : " days") + ")" +
                   "   ·   compared with " + FormatRange(prevFrom, prevTo);
        }

        private void SetBusy(bool busy)
        {
            pnlFilter.Enabled = !busy;
            UseWaitCursor = busy;
        }

        private void ShowLoadError(string message)
        {
            lblError.Text = "Could not load the dashboard for " + FormatRange(_model.From, _model.To) + ": " + message;
            pnlError.Visible = true;
            scrollBody.Visible = false;
            lblStatus.Text = "Load failed.";
        }

        private async Task RefreshDataAsync()
        {
            int id = ++_requestId;                       // a newer request makes any older response obsolete
            DateTime from = _model.From, to = _model.To;
            dtpFrom.MaxDate = dtpTo.MaxDate = DateTime.Today;
            lblPeriod.Text = BuildPeriodText(from, to, null);
            lblStatus.Text = "Loading Command Center…";
            pnlError.Visible = false;
            SetBusy(true);
            try
            {
                var data = await ApiClient.GetDashboardAsync(from, to) ?? new DashboardDataDto();
                if (IsDisposed || id != _requestId) return;

                _model.Data = data;
                scrollBody.Visible = true;
                lblPeriod.Text = BuildPeriodText(from, to, data.Range) + (string.IsNullOrWhiteSpace(data.Scope) ? "" : " · " + data.Scope);
                BuildTiles();
                BuildChartCards();
                BindReports();

                bool noActivity = _model.Graphs.All(g => g.Points == null || g.Points.Count == 0) &&
                                  _model.Kpis.All(k => k.Value == 0m);
                lblStatus.Text = data.IsOfflineFallback ? "Offline fallback data."
                               : noActivity ? "No activity recorded in this period — try a wider range."
                               : "Updated " + DateTime.Now.ToString("HH:mm:ss");
            }
            catch (Exception ex)
            {
                if (IsDisposed || id != _requestId) return;
                ShowLoadError(ex.Message);
            }
            finally
            {
                if (!IsDisposed && id == _requestId)
                {
                    SetBusy(false);
                    UpdateFilterState();
                }
            }
        }

        // ---------------------------------------------------------------- KPI tiles

        private void BuildTiles()
        {
            flTiles.SuspendLayout();
            foreach (var old in flTiles.Controls.Cast<Control>().ToList()) { flTiles.Controls.Remove(old); old.Dispose(); }

            int i = 0;
            foreach (var kpi in _model.Kpis)
            {
                var tile = new KpiTile { TintIndex = i };
                tile.Bind(kpi);
                tile.Subtitle = kpi.Description;
                tile.TileClick += OpenKpi;
                flTiles.Controls.Add(tile);
                i++;
            }
            flTiles.ResumeLayout();
            LayoutBody();
        }

        private void OpenKpi(KpiTile tile)
        {
            var kpi = _model.Kpis.FirstOrDefault(k => k.KpiCode == tile.KpiCode);
            if (kpi == null) return;
            var req = new InsightRequest
            {
                Code = kpi.KpiCode,
                Kind = "K",
                Title = kpi.Title,
                Description = kpi.Description,
                Implication = kpi.BusinessImplication,
                EvidenceJson = kpi.DrilldownJson,
                TriggerKpiCode = kpi.KpiCode,
                ExpectedText = tile.ValueText,
                From = _model.From,
                To = _model.To
            };
            using var dlg = new InsightDialog(req);
            dlg.ShowDialog(this);
        }

        // ---------------------------------------------------------------- chart cards

        private void BuildChartCards()
        {
            flCharts.SuspendLayout();
            foreach (var old in flCharts.Controls.Cast<Control>().ToList()) { flCharts.Controls.Remove(old); old.Dispose(); }
            _cards.Clear();

            int index = 0;
            foreach (var graph in _model.Graphs)
            {
                var accent = UiTheme.CardAccent(index++);
                var card = new ChartCard();
                card.Bind(graph, accent);
                BuildChart(card.Chart, graph, card.EmptyLabel, accent);
                AttachHitTesting(card, graph, accent);
                card.Chart.MouseWheel += ForwardWheel;
                flCharts.Controls.Add(card);
                _cards.Add(card);
            }
            flCharts.ResumeLayout();
            LayoutBody();
        }

        internal static void BuildChart(Chart chart, DashboardGraphDto graph, Label emptyLabel, Color accent)
        {
            chart.Series.Clear();
            chart.Legends.Clear();
            chart.ChartAreas.Clear();
            var area = new ChartArea("Main");
            chart.ChartAreas.Add(area);
            UiTheme.StyleChart(chart);
            bool empty = graph.Points == null || graph.Points.Count == 0;
            emptyLabel.Visible = empty;
            chart.Visible = !empty;
            if (empty) return;

            Series Layer(string name, SeriesChartType type, Color color, bool legend = false)
            {
                var layer = new Series(name) { ChartType = type, Color = color, IsVisibleInLegend = legend, BorderWidth = 2 };
                chart.Series.Add(layer);
                return layer;
            }
            void Mark(Series layer, DashboardPointDto point, double x, decimal value, string label)
            {
                var dot = layer.Points[layer.Points.AddXY(x, (double)value)];
                dot.Tag = point;
                dot.Label = label;
                dot.ToolTip = point.Label + "  " + point.Band + "  " + value.ToString("N2");
            }
            var points = graph.Points;
            switch (graph.ChartType)
            {
                case "BoxPlot":
                    var box = Layer("Distribution", SeriesChartType.BoxPlot, UiTheme.CobaltSoft);
                    box.YValuesPerPoint = 6;
                    double At(string key) => (double)points.First(x => x.Label == key).Value;
                    var median = points.First(x => x.Label == "P50");
                    box.Points.AddXY(1, At("P0"), At("P100"), At("P25"), At("P75"), At("P50"), At("P50"));
                    box["BoxPlotShowAverage"] = "false";
                    box.Points[0].Tag = median;
                    var marks = Layer("Percentile", SeriesChartType.Point, accent);
                    marks.MarkerSize = 9;
                    marks.MarkerStyle = MarkerStyle.Circle;
                    area.AxisX.Minimum = 0;
                    area.AxisX.Maximum = 2;
                    area.AxisX.LabelStyle.Enabled = false;
                    area.AxisY.Title = "Order value (₱)";
                    for (int i = 0; i < points.Count; i++)
                    {
                        var p = points[i];
                        Mark(marks, p, 0.25 + i * 0.25, p.Value, p.Label);
                    }
                    break;
                case "Histogram":
                    var bars = Layer("Deliveries", SeriesChartType.Column, accent);
                    bars["PointWidth"] = "0.95";
                    area.AxisX.Title = "Calendar days";
                    area.AxisY.Title = "Deliveries";
                    foreach (var p in points.Where(x => x.Band == "Count"))
                        Mark(bars, p, double.Parse(p.EvidenceKey.Substring(1)), p.Value, "");
                    var overlay = Layer("Percentiles", SeriesChartType.Point, UiTheme.Warning);
                    overlay.YAxisType = AxisType.Secondary;
                    overlay.MarkerSize = 8;
                    overlay.MarkerStyle = MarkerStyle.Diamond;
                    area.AxisY2.Minimum = 0;
                    area.AxisY2.Maximum = 6;
                    area.AxisY2.Enabled = AxisEnabled.False;
                    int level = 0;
                    foreach (var p in points.Where(x => x.Band == "Percentile"))
                    {
                        Mark(overlay, p, (double)p.Value, ++level, p.Label);
                        overlay.Points[level - 1].ToolTip = p.Label + " • " + p.Value + " days";
                    }
                    break;
                case "Line":
                case "Area":
                    bool revenue = graph.ChartType == "Line";
                    var curve = Layer(revenue ? "Revenue" : "First orders", revenue ? SeriesChartType.Line : SeriesChartType.Area, revenue ? accent : Color.FromArgb(130, accent));
                    curve.MarkerStyle = MarkerStyle.Circle;
                    curve.MarkerSize = 8;
                    var trend = revenue ? Layer("Least squares", SeriesChartType.Line, UiTheme.TextMuted) : null;
                    if (trend != null) trend.BorderDashStyle = ChartDashStyle.Dash;
                    area.AxisY.Title = revenue ? "Order value (₱)" : "New customers";
                    for (int i = 0; i < points.Count; i++)
                    {
                        var p = points[i];
                        Mark(curve, p, i + 1, p.Value, revenue ? p.Band : p.Value.ToString());
                        curve.Points[i].AxisLabel = p.Label;
                        if (trend != null && p.SecondaryValue.HasValue)
                            Mark(trend, p, i + 1, p.SecondaryValue.Value, "");
                    }
                    break;
                case "Funnel":
                    var funnel = Layer("Stages", SeriesChartType.Funnel, accent);
                    funnel["FunnelLabelStyle"] = "OutsideInColumn";
                    funnel["FunnelPointGap"] = "3";
                    for (int i = 0; i < points.Count; i++)
                    {
                        var p = points[i];
                        Mark(funnel, p, i + 1, p.Value, p.Label + " · " + p.Value);
                        funnel.Points[i].Color = UiTheme.PaletteColor(i);
                    }
                    break;
                case "StackedBar":
                    chart.Legends.Add(new Legend { Docking = Docking.Bottom });
                    int index = 0;
                    foreach (var group in points.GroupBy(x => x.Band))
                    {
                        var layer = Layer(group.Key, SeriesChartType.StackedBar, UiTheme.PaletteColor(index++), true);
                        foreach (var p in group)
                        {
                            int i = layer.Points.Count;
                            Mark(layer, p, i + 1, p.Value, "");
                            layer.Points[i].AxisLabel = p.Label;
                        }
                    }
                    break;
            }
        }

        /// <summary>The graph point under the mouse, read from the DataPoint's Tag (series-index safe for every chart type).</summary>
        private static DashboardPointDto PointAt(Chart chart, int x, int y)
        {
            var hit = chart.HitTest(x, y);
            if (hit.ChartElementType != ChartElementType.DataPoint || hit.Series == null) return null;
            if (hit.PointIndex < 0 || hit.PointIndex >= hit.Series.Points.Count) return null;
            return hit.Series.Points[hit.PointIndex].Tag as DashboardPointDto;
        }

        private void AttachHitTesting(ChartCard card, DashboardGraphDto graph, Color accent)
        {
            var chart = card.Chart;
            var emptyLabel = card.EmptyLabel;
            DateTime from = _model.From, to = _model.To;
            card.RangeSelector.Click += async (sender, args) =>
            {
                using (var picker = new Form
                {
                    Text = "Date range • " + graph.Title,
                    StartPosition = FormStartPosition.CenterParent,
                    ClientSize = new Size(392, 132),
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    MaximizeBox = false,
                    MinimizeBox = false
                })
                {
                    UiTheme.StyleForm(picker);
                    var start = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = from, MaxDate = DateTime.Today, Width = 168, Location = new Point(16, 32) };
                    var finish = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = to, MaxDate = DateTime.Today, Width = 168, Location = new Point(204, 32) };
                    var apply = new Button { Text = "Apply dates", DialogResult = DialogResult.OK, Location = new Point(204, 78), Size = new Size(168, 36) };
                    UiTheme.StylePrimary(apply);
                    picker.Controls.AddRange(new Control[] { start, finish, apply, new Label { Text = "From", Location = new Point(16, 8) }, new Label { Text = "Through", Location = new Point(204, 8) } });
                    picker.AcceptButton = apply;
                    if (picker.ShowDialog(this) != DialogResult.OK) return;
                    card.Enabled = false;
                    card.UseWaitCursor = true;
                    try
                    {
                        var data = await ApiClient.GetDashboardAsync(start.Value.Date, finish.Value.Date);
                        if (card.IsDisposed) return;
                        var updated = data.Graphs.Single(g => g.GraphCode == graph.GraphCode);
                        BuildChart(chart, updated, emptyLabel, accent);
                        graph = updated;
                        card.Bind(updated, accent);
                        from = start.Value.Date;
                        to = finish.Value.Date;
                    }
                    catch (Exception ex) { UiHelper.ShowError(ex); }
                    finally { if (!card.IsDisposed) { card.Enabled = true; card.UseWaitCursor = false; } }
                }
            };
            chart.MouseMove += (s, e) =>
            {
                if (emptyLabel.Visible) return;
                chart.Cursor = PointAt(chart, e.X, e.Y) != null ? Cursors.Hand : Cursors.Default;
            };
            chart.MouseClick += (s, e) =>
            {
                if (emptyLabel.Visible) return;
                var p = PointAt(chart, e.X, e.Y);
                if (p == null) { using (var whole = new InsightDialog(new InsightRequest { Code = graph.GraphCode, Kind = "G", Title = graph.Title, From = from, To = to })) whole.ShowDialog(this); return; }
                var req = new InsightRequest
                {
                    Code = graph.GraphCode,
                    Kind = "G",
                    Key = p.EvidenceKey,
                    Title = graph.Title,
                    Description = p.Description,
                    Implication = p.BusinessImplication,
                    CustomerId = p.CustomerId,
                    CustomerName = p.CustomerId.HasValue ? p.Label : string.Empty,
                    ExpectedValue = p.Value,
                    EvidenceJson = p.DrilldownJson,
                    TriggerKpiCode = p.TriggerKpiCode,
                    From = from,
                    To = to
                };
                using (var dlg = new InsightDialog(req))
                    dlg.ShowDialog(this);
            };
        }

        // ---------------------------------------------------------------- reports

        private void BindReports()
        {
            GridHelper.BindList(dgvReports, _model.Reports);
        }

        private void OpenSelectedReport()
        {
            if (dgvReports.SelectedRows.Count == 0) return;
            var report = dgvReports.SelectedRows[0].DataBoundItem as DashboardReportDto;
            if (report == null) return;
            var req = new InsightRequest
            {
                Code = report.ReportCode,
                Kind = "R",
                Title = report.Title,
                Description = report.Summary,
                Implication = report.BusinessImplication,
                EvidenceJson = report.DrilldownJson,
                ExpectedText = report.Value,
                From = _model.From,
                To = _model.To
            };
            using var dlg = new InsightDialog(req);
            dlg.ShowDialog(this);
        }
    }
}
