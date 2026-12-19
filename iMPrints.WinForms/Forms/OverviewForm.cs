using System;
using System.Linq;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Services;
using iMPrints.WinForms.Forms.Dialogs;
using iMPrints.WinForms.Forms.Components;

namespace iMPrints.WinForms.Forms
{
    /// <summary>Primary reporting module hosted by the authenticated main window.</summary>
    public partial class OverviewForm : Form
    {
        readonly VisualCard[] cards;
        DateTime from = new DateTime(DateTime.Today.Year, 1, 1), to = DateTime.Today;
        ReportOverview model;
        readonly System.Windows.Forms.Timer _live = new System.Windows.Forms.Timer { Interval = 10000 };
        bool _refreshing;
        string _rangeLabel = "This year";
        public OverviewForm()
        {
            InitializeComponent();
            TopLevel = false; FormBorderStyle = FormBorderStyle.None; AutoScroll = false; DoubleBuffered = true;
            UiTheme.StyleForm(this);
            surface.BackColor = UiTheme.Canvas;
            cards = new[] { card0, card1, card2, card3, card4, card5, card6, card7, card8, card9, card10, card11 };
            foreach (var card in cards) card.Pick += key => Open(card, key);
            heading.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            context.Font = new Font("Segoe UI", 8.5f);
            context.ForeColor = UiTheme.TextMuted;
            foreach (var b in new[] { range, profile, reports })
            {
                b.UseVisualStyleBackColor = false; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0;
                b.BackColor = Color.White; b.ForeColor = UiTheme.TextPrimary; b.Cursor = Cursors.Hand;
                b.Font = new Font("Segoe UI", 9f);
            }
            profile.Text = NavGlyph.Initials(Session.FullName ?? Session.Username);
            profile.BackColor = UiTheme.Cobalt; profile.ForeColor = Color.White;
            profile.Click += (s, e) =>
            {
                var menu = new ContextMenuStrip(); menu.Items.Add(Session.FullName ?? Session.Username).Enabled = false;
                menu.Items.Add(Session.Company ?? "").Enabled = false; menu.Items.Add("Log out", null, (a, b) => ((MainForm)Parent.TopLevelControl).RequestLogout()); menu.Show(profile, 0, profile.Height);
            };
            reports.Click += (s, e) =>
            {
                var menu = new ContextMenuStrip();
                menu.Items.Add("Additional KPI and distribution reports", null, (sender, args) =>
                {
                    using (var window = new Form { Text = "More reports • KPI details and distribution charts", WindowState = FormWindowState.Maximized })
                    {
                        var report = new ReportingAnalyticsForm(); window.Controls.Add(report); report.Dock = DockStyle.Fill; report.Show(); window.ShowDialog(this);
                    }
                });
                if (model != null) foreach (var extra in model.Additional) menu.Items.Add(extra.Title, null, (sender, args) =>
                {
                    using (var window = new Form { Text = extra.Title + " • " + context.Text, Size = new Size(880, 608), StartPosition = FormStartPosition.CenterParent })
                    {
                        var plot = new VisualCard { Data = extra, Dock = DockStyle.Fill }; plot.Pick += key => Open(plot, key); window.Controls.Add(plot); window.ShowDialog(this);
                    }
                });
                menu.Show(reports, 0, reports.Height);
            };
            range.Click += (s, e) =>
            {
                var menu = new ContextMenuStrip();
                var today = DateTime.Today;
                void Option(string label, DateTime date) => menu.Items.Add(label, null, async (a, b) => await RefreshOverview(date, today, label));
                Option("This year", new DateTime(today.Year, 1, 1)); Option("This quarter", new DateTime(today.Year, 1 + 3 * ((today.Month - 1) / 3), 1));
                Option("This month", new DateTime(today.Year, today.Month, 1)); Option("Last 30 days", today.AddDays(-29));
                menu.Items.Add("Custom dates…", null, async (a, b) =>
                {
                    using (var dialog = new Form { Text = "Reporting period", ClientSize = new Size(380, 128), StartPosition = FormStartPosition.CenterParent, BackColor = UiTheme.Canvas })
                    {
                        var start = new DateTimePicker { Value = from, Format = DateTimePickerFormat.Short, Width = 162, Location = new Point(16, 24) };
                        var end = new DateTimePicker { Value = to, Format = DateTimePickerFormat.Short, Width = 162, Location = new Point(198, 24) };
                        var apply = new Button { Location = new Point(198, 66), Size = new Size(162, 38), DialogResult = DialogResult.OK, Text = "Apply dates" };
                        UiTheme.StylePrimary(apply); dialog.Controls.AddRange(new Control[] { start, end, apply });
                        if (dialog.ShowDialog(this) == DialogResult.OK) await RefreshOverview(start.Value.Date, end.Value.Date, "Custom");
                    }
                }); menu.Show(range, 0, range.Height);
            };
            _live.Tick += async (_, __) => { if (Visible && surface.Enabled && !_refreshing && model != null && Form.ActiveForm == TopLevelControl) await RefreshOverview(from, to, _rangeLabel, true); };
            Disposed += (_, __) => _live.Dispose();
            _live.Start();
            Resize += (s, e) => Arrange();
            Load += async (s, e) => { Arrange(); if (model == null) await RefreshOverview(from, to, "This year"); };
        }
        void Arrange()
        {
            int w = Math.Max(660, ClientSize.Width);
            int columns = w >= 1010 ? 3 : 2;
            int pad = 18, gap = 8;
            int tileHeight = Math.Max(128, Math.Min(164, (int)(ClientSize.Height * .18)));
            int first = 74, second = first + (columns == 3 ? 1 : 2) * (tileHeight + gap);
            int chartHeight = Math.Max(222, (ClientSize.Height - second - 22) / (6 / columns) - gap);
            surface.Dock = DockStyle.Fill;
            surface.AutoScroll = true;
            if (second + (chartHeight + gap) * (6 / columns) > ClientSize.Height) w -= SystemInformation.VerticalScrollBarWidth;
            profile.SetBounds(w - 57, 20, 36, 36); range.SetBounds(w - 176, 21, 108, 34); reports.SetBounds(w - 292, 21, 108, 34);
            context.Width = w - 330; heading.Width = w - 330;
            UiTheme.Round(profile, 18); UiTheme.Round(range, 11); UiTheme.Round(reports, 11);
            for (int i = 0; i < cards.Length; i++)
            {
                int count = i < 6 ? (columns == 3 ? 6 : 3) : columns;
                int index = i % 6, h = i < 6 ? tileHeight : chartHeight;
                int slot = (w - 2 * pad + gap) / count;
                cards[i].SetBounds(pad + (index % count) * slot, (i < 6 ? first : second) + (index / count) * (h + gap), slot - gap, h);
            }
        }
        async Task RefreshOverview(DateTime a, DateTime b, string label, bool quiet = false)
        {
            if (_refreshing && quiet) return;
            while (_refreshing && !IsDisposed) await Task.Delay(100);
            if (IsDisposed) return;
            _refreshing = true;
            if (!quiet) { surface.Enabled = false; context.Text = "Loading branch records…"; }
            try
            {
                var data = await ApiClient.GetAsync<ReportOverview>($"api/dashboard/overview?from={a:yyyy-MM-dd}&to={b:yyyy-MM-dd}");
                if (IsDisposed || quiet && !surface.Enabled) return;
                Bind(data, a, b); _rangeLabel = label; range.Text = label + "  ▾";
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceError(ex.ToString()); context.Text = "Could not refresh. Check the date range and API connection. Choose dates to retry."; }
            finally { _refreshing = false; if (!IsDisposed && !quiet) surface.Enabled = true; }
        }
        public void Bind(ReportOverview data, DateTime a, DateTime b)
        {
            model = data; from = a; to = b;
            context.Text = $"{a:MMM d, yyyy} – {b:MMM d, yyyy} · {data.Scope} · click any card to open its analysis";
            for (int i = 0; i < cards.Length; i++) { cards[i].Data = model.Cards[i]; cards[i].AccessibleName = cards[i].Data.Title; cards[i].Invalidate(); }
            Arrange();
        }
        async void Open(VisualCard card, string key)
        {
            if (model == null || card.Data == null) return;
            surface.Enabled = false; UseWaitCursor = true;
            try
            {
                var visual = card.Data;
                var detail = await ApiClient.GetDrilldownAsync(visual.Code, visual.Code.StartsWith("M") ? "K" : "G", key, from, to, model.BranchId);
                if (IsDisposed) return;
                UseWaitCursor = false;
                using (var view = new EvidenceForm(detail, false)) view.ShowDialog(this);
            }
            catch (Exception ex) { UiHelper.ShowError(ex); }
            finally { if (!IsDisposed) { UseWaitCursor = false; surface.Enabled = true; } }
        }
    }
}