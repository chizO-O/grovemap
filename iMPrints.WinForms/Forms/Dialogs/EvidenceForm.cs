using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Security;
using iMPrints.WinForms.Services;
using Newtonsoft.Json;

namespace iMPrints.WinForms.Forms.Dialogs
{
    public partial class EvidenceForm : Form
    {
        readonly DashboardDrilldownDto report;
        readonly bool snapshot;
        readonly Button print = new Button { Text = "Print report", Size = new Size(106, 36), Location = new Point(146, 9) };
        public EvidenceForm() : this(null, true) { }
        public EvidenceForm(DashboardDrilldownDto data, bool readOnly)
        {
            InitializeComponent();
            if (data == null) return;
            report = data; snapshot = readOnly;
            UiTheme.StyleForm(this); DoubleBuffered = true;
            WindowState = FormWindowState.Maximized; StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(720, 540);
            viewport.Dock = DockStyle.Fill; viewport.AutoScroll = true; footer.Dock = DockStyle.Bottom; viewport.BringToFront();
            Text = "Evidence & Analysis • " + data.Title + (data.BranchId.HasValue ? " • Branch #" + data.BranchId : "");
            crumb.Text = (snapshot ? "Original evidence" : "Dashboard") + "  ›  " + data.Visual.Title + (data.SelectionLabel == null ? "" : "  ›  " + data.Title);
            crumb.Cursor = Cursors.Hand; crumb.Click += (s, e) => Close();
            crumb.ForeColor = instruction.ForeColor = counter.ForeColor = UiTheme.TextMuted;
            subject.Text = data.Title;
            subject.Font = new Font("Segoe UI", 17, FontStyle.Bold);
            badge.Text = "Basis: " + (data.Kind == "G" ? "Graph G" + data.Code.Substring(1) : data.Visual.Basis) + " · " + data.From.ToString("MMM d, yyyy") + " – " + data.To.ToString("MMM d, yyyy");
            badge.Font = derive.Font = new Font("Segoe UI Semibold", 8.5f);
            badge.BackColor = derive.BackColor = UiTheme.CobaltSoft;
            badge.ForeColor = derive.ForeColor = UiTheme.Cobalt; badge.TextAlign = ContentAlignment.MiddleCenter;
            derive.FlatStyle = FlatStyle.Flat; derive.FlatAppearance.BorderSize = 0; derive.Cursor = Cursors.Hand;
            chartTitle.Text = "Evidence  ·  " + (data.Code == "V3" ? "Pareto of revenue by customer" : data.Visual.Title);
            visual.Data = data.Visual; visual.Selection = data.SelectionLabel; visual.Expanded = true;
            visual.Cursor = Cursors.Default;
            chartTitle.Font = analysisTitle.Font = dataTitle.Font = new Font("Segoe UI Semibold", 11.5f);
            foreach (var label in new[] { chartTitle, analysisTitle, subject, crumb, dataTitle, instruction, total, counter, balance })
            {
                label.TextAlign = ContentAlignment.MiddleLeft; label.AutoEllipsis = true; label.UseMnemonic = false;
            }
            story.BorderStyle = BorderStyle.None; story.AutoScroll = true; story.BackColor = Color.White; story.ForeColor = UiTheme.TextPrimary;
            story.Font = new Font("Segoe UI", 10.5f);
            var paragraph = new Label { AutoSize = true, UseMnemonic = false, BackColor = Color.White, Font = new Font("Segoe UI", 10.5f), ForeColor = UiTheme.TextPrimary };
            story.Controls.Add(paragraph);
            foreach (var l in new[] { chartTitle, analysisTitle, dataTitle, instruction }) l.BackColor = Color.White;
            paragraph.Text = string.Join("\n\n", data.AnalysisText.Split('\n').Select(s => "• " + s)) +
                (data.Code == "V3" ? "" : "\n\n" + data.ImplicationText + "\n" + data.RecommendedAction);
            balance.Text = "  " + data.ReconcilesWith; balance.BackColor = data.Balanced ? Color.FromArgb(225, 247, 232) : Color.LemonChiffon;
            balance.ForeColor = data.Balanced ? Color.FromArgb(12, 119, 63) : Color.DarkOrange;
            balance.Font = new Font("Segoe UI Semibold", 9.3f);
            dataTitle.Text = data.Code == "V3" ? "Data set  ·  Every customer behind the highlighted segment" : "Data set  ·  " + data.Title;
            instruction.Text = data.Code == "M6" || data.Code == "S2" ? "Select a row to inspect the calculation" : snapshot ? "Saved evidence • read only" : data.Code == "V3" ? "Click a row to open that customer’s full order history" : "Select a record to inspect its details";
            instruction.TextAlign = ContentAlignment.MiddleRight;
            footer.Controls.Add(print);
            counter.Left = 264; counter.Width = 170;
            foreach (var b in new[] { close, export, print, create })
            {
                b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0; b.Cursor = Cursors.Hand; b.BackColor = Color.White; b.ForeColor = UiTheme.TextPrimary;
                b.Font = new Font("Segoe UI Semibold", 10);
            }
            create.BackColor = UiTheme.Cobalt; create.ForeColor = Color.White;
            create.Visible = !snapshot && data.CanPropose && Session.CanAccess(Modules.PromotionsRetentionsManagement);
            create.Click += Propose; export.Click += Export; print.Click += PrintReport; close.Click += (s, e) => Close(); CancelButton = close;
            derive.Click += (s, e) => ShowDerivation();
            BindRows();
            Resize += (s, e) => Arrange(); Shown += (s, e) => Arrange(); Arrange();
        }

        void Arrange()
        {
            int w = Math.Max(780, viewport.ClientSize.Width - 2), h = Math.Max(692, viewport.ClientSize.Height);
            int top = Math.Max(272, (int)(h * .407)), left = (int)((w - 52) * .55);
            viewport.AutoScrollPosition = Point.Empty;
            chartPanel.SetBounds(18, 78, left, top); analysis.SetBounds(left + 32, 78, w - left - 50, top);
            table.SetBounds(18, top + 88, w - 36, h - top - 94);
            crumb.Width = subject.Width = w - 450; badge.Left = w - 425; close.Left = footer.ClientSize.Width - 107;
            int aw = analysis.Width;
            chartTitle.Width = left - 40;
            visual.SetBounds(15, 42, left - 30, top - 56);
            derive.Left = aw - 218; analysisTitle.Width = aw - 250;
            story.SetBounds(18, 44, aw - 36, top - 98);
            story.Controls[0].MaximumSize = new Size(story.Width - 20, 0);
            balance.SetBounds(18, top - 45, aw - 36, 26);
            int tw = table.Width - 36;
            dataTitle.Width = tw * 56 / 100; instruction.SetBounds(dataTitle.Right, 10, tw - dataTitle.Width, 28);
            grid.SetBounds(18, 44, tw, table.Height - 96);
            total.SetBounds(18, grid.Bottom, tw, 34);
            create.Left = footer.ClientSize.Width - 406;
            close.Top = 9;
            counter.Width = Math.Max(0, (create.Visible ? create.Left : close.Left) - counter.Left - 8);
            counter.Visible = counter.Width >= 100;
            foreach (Control c in new Control[] { balance, badge, derive, close, create, export, print }) UiTheme.Round(c, 10);
            UpdateCount();
        }
        void BindRows()
        {
            UiTheme.StyleGrid(grid);
            grid.ReadOnly = true; grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false; grid.RowHeadersVisible = false;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = 34; grid.RowTemplate.Height = 24;
            grid.ColumnHeadersDefaultCellStyle.BackColor = UiTheme.CobaltSoft;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = UiTheme.Cobalt;
            grid.ColumnHeadersDefaultCellStyle.Font = UiTheme.BodyBold;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None; grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.DefaultCellStyle.ForeColor = UiTheme.TextPrimary; grid.AlternatingRowsDefaultCellStyle.BackColor = Color.White;
            grid.DefaultCellStyle.SelectionBackColor = UiTheme.CobaltSoft; grid.DefaultCellStyle.SelectionForeColor = UiTheme.CobaltDark;
            grid.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            var keys = report.Columns.Select(c => c.Name).Where(k => k != "CustomerId" && k != "AtRisk").ToArray();
            foreach (var k in keys)
            {
                var column = grid.Columns[grid.Columns.Add(k, k)];
                column.MinimumWidth = k == "Customer" ? 160 : 86;
                column.FillWeight = k == "Customer" ? 210 : k == "Days since last order" ? 140 : 100;
                if (k == "Customer") column.DefaultCellStyle.Font = UiTheme.BodyBold;
                if (new[] { "Revenue", "Orders", "Days since last order", "Share", "Cumulative", "Quantity", "Change", "Rating" }.Contains(k))
                    column.HeaderCell.Style.Alignment = column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            foreach (var item in report.Rows)
            {
                var cells = item.Cells;
                var row = grid.Rows[grid.Rows.Add(keys.Select(k =>
                {
                    string v = cells.TryGetValue(k, out var value) ? value : "";
                    if (k == "Revenue" && decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var price)) return "₱" + price.ToString("N2");
                    return k == "Days since last order" ? v + " d" : v;
                }).ToArray())];
                row.Tag = cells;
                if (cells.TryGetValue("AtRisk", out var risk) && risk == "Yes")
                {
                    var style = row.Cells["Days since last order"].Style;
                    style.BackColor = Color.FromArgb(255, 241, 218); style.ForeColor = Color.DarkOrange;
                }
            }
            total.Text = "   Group total  ·  " + report.RowCount + (report.Code == "V3" ? " customers" : " records");
            var subtotal = new Label { Dock = DockStyle.Right, Width = 420, Text = report.GroupTotal + "        ", TextAlign = ContentAlignment.MiddleRight };
            total.Controls.Add(subtotal);
            total.BackColor = Color.FromArgb(244, 246, 255); total.Font = UiTheme.BodyBold;
            grid.ClearSelection(); grid.Scroll += (s, e) => UpdateCount(); grid.DataBindingComplete += (s, e) => UpdateCount();
            grid.CellClick += OpenRow;
        }
        void UpdateCount() { counter.Text = "Showing " + grid.DisplayedRowCount(false) + " of " + report.RowCount + " rows"; }
        async void OpenRow(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || snapshot) return;
            var cells = (Dictionary<string, string>)grid.Rows[e.RowIndex].Tag;
            try
            {
                if (cells.TryGetValue("OrderId", out string order)) await TransactionDialog.OpenAsync(this, "orders/" + order, report.BranchId, Text);
                else if (cells.TryGetValue("LeadId", out string lead)) await TransactionDialog.OpenAsync(this, "leads/" + lead, report.BranchId, Text);
                else if (cells.TryGetValue("CustomerId", out string customer))
                {
                    var history = await ApiClient.GetAsync<List<Dictionary<string, string>>>("api/dashboard/customers/" + customer + "/history" + (report.BranchId.HasValue ? "?branchId=" + report.BranchId : ""));
                    var detail = new TransactionDetail { Title = "Order history", Summary = cells.TryGetValue("Customer", out var name) ? name : "Customer #" + customer };
                    detail.Sections.Add("Customer orders", history);
                    using (var window = new TransactionDialog(detail, Text, report.BranchId)) window.ShowDialog(this);
                }
                else ShowDerivation();
            }
            catch (Exception error) { UiHelper.ShowError(error); }
        }

        void ShowDerivation()
        {
            using (var page = new Form { Text = Text + "  ›  Calculation", Size = new Size(760, 470), StartPosition = FormStartPosition.CenterParent })
            {
                UiTheme.StyleForm(page);
                var back = new Button { Text = "‹  Back to evidence", Dock = DockStyle.Bottom, Height = 44, DialogResult = DialogResult.Cancel };
                UiTheme.StylePrimary(back); page.CancelButton = back;
                page.Controls.Add(new RichTextBox
                {
                    Dock = DockStyle.Fill,
                    ReadOnly = true,
                    BorderStyle = BorderStyle.None,
                    BackColor = Color.White,
                    ForeColor = UiTheme.TextPrimary,
                    Font = UiTheme.H2,
                    Text = report.Title + "   ·   " + report.FinalValue + "\n\n" + report.FormulaText + "\n\nSource tables\n" + string.Join(", ", report.SourceTables) + "\n\n" + report.ReconcilesWith
                });
                page.Controls.Add(back); page.ShowDialog(this);
            }
        }
        void Propose(object sender, EventArgs args)
        {
            var menu = new ContextMenuStrip();
            var d = report;
            string json = JsonConvert.SerializeObject(d), type = d.Kind == "G" ? "Graph" : "KPI";
            string k = d.Code == "V1" || d.Code == "V2" ? "M1" : d.Code == "V3" || d.Code == "V6" ? "M3" : d.Code == "V4" || d.Code == "V5" ? "M4" : d.Code;
            menu.Items.Add("Create promotion", null, (s, e) =>
            {
                using (var editor = new PromotionEditorForm(new PromotionDto
                {
                    BasisType = type,
                    BasisKey = d.Code,
                    EvidencePointKey = d.SelectionLabel,
                    EvidenceFrom = d.From,
                    EvidenceTo = d.To,
                    BranchId = d.BranchId,
                    TriggerKpiCode = k,
                    BiEvidenceJson = json,
                    Problem = d.AnalysisText,
                    Solution = d.RecommendedAction,
                    ReasonText = d.ImplicationText,
                    ValidFrom = DateTime.Today,
                    ValidTo = DateTime.Today.AddDays(30)
                }, true)) editor.ShowDialog(this);
            });
            var customers = d.Rows.Where(row => row.Cells.ContainsKey("CustomerId")).GroupBy(row => row.Cells["CustomerId"]).ToList();
            if (customers.Count > 0)
            {
                var list = new ToolStripMenuItem("Create retention for…"); menu.Items.Add(list);
                foreach (var group in customers)
                {
                    string name = group.First().Cells.TryGetValue("Customer", out var label) ? label : "Customer #" + group.Key;
                    list.DropDownItems.Add(name + "  ·  " + group.Key, null, (s, e) =>
                    {
                        using (var editor = new RetentionEditorForm(new RetentionActionDto
                        {
                            CustomerId = int.Parse(group.Key),
                            CustomerName = name,
                            ActionType = "Loyalty",
                            Channel = "SMS",
                            TriggerType = "BI",
                            Status = "Planned",
                            BasisType = type,
                            BasisKey = d.Code,
                            EvidencePointKey = d.SelectionLabel,
                            EvidenceFrom = d.From,
                            EvidenceTo = d.To,
                            BranchId = d.BranchId,
                            TriggerKpiCode = k,
                            BiEvidenceJson = json,
                            ProblemStatement = d.AnalysisText,
                            SolutionStatement = d.RecommendedAction,
                            ExpectedOutcome = "Measure a repeat order from " + name + " during the selected campaign period.",
                            Reason = d.ImplicationText,
                            StartDate = DateTime.Today,
                            EndDate = DateTime.Today.AddDays(30)
                        }, true)) editor.ShowDialog(this);
                    });
                }
            }
            menu.Show(create, new Point(0, 0), ToolStripDropDownDirection.AboveLeft);
        }
        private void PrintReport(object sender, EventArgs e)
        {
            if (report == null) return;
            var lines = new List<string>
            {
                report.Title, "Basis: " + report.Code + " • Definition " + report.BasisDefinitionVersion,
                report.BranchId.HasValue ? "Branch #" + report.BranchId : "All authorized data",
                report.From.ToString("yyyy-MM-dd") + " to " + report.To.ToString("yyyy-MM-dd"),
                snapshot ? "Original decision snapshot" : "Live evidence",
                "Result: " + report.FinalValue, report.ReconcilesWith, report.FormulaText,
                "Analysis: " + report.AnalysisText, "Supporting records: " + report.RowCount
            };
            lines.AddRange(report.Rows.Select(row => string.Join(" | ", report.Columns.Select(c =>
                c.Header + ": " + (row.Cells.TryGetValue(c.Name, out var value) ? value : "")))));
            int index = 0;
            try
            {
                using var document = new System.Drawing.Printing.PrintDocument();
                using var font = new Font("Segoe UI", 9);
                using var preview = new PrintPreviewDialog { Width = 960, Height = 720 };
                document.BeginPrint += (a,b) => index = 0;
                document.PrintPage += (a,b) =>
                {
                    float y = b.MarginBounds.Top;
                    while (index < lines.Count)
                    {
                        var line = lines[index] ?? "";
                        var h = b.Graphics.MeasureString(line, font, b.MarginBounds.Width).Height + 8;
                        if (y + h > b.MarginBounds.Bottom && y > b.MarginBounds.Top) break;
                        b.Graphics.DrawString(line, font, Brushes.Black, new RectangleF(b.MarginBounds.Left, y, b.MarginBounds.Width, h));
                        index++; y += h;
                    }
                    b.HasMorePages = index < lines.Count;
                };
                preview.Document = document; preview.ShowDialog(this);
            }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        async void Export(object sender, EventArgs e)
        {
            await ReportPdfExporter.ExportAsync(this, export, report, snapshot, () => ReportPdfExporter.CaptureVisual(report));
        }
    }
}
