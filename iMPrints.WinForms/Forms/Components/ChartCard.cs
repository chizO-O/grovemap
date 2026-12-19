using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms.Components
{
    /// <summary>
    /// One dashboard graph card: rounded white surface, soft shadow, a coloured accent bar,
    /// title, subtitle, aligned-KPI badge, the chart itself and a click hint.
    /// Layout lives in ChartCard.Designer.cs; the card is painted here.
    /// </summary>
    public partial class ChartCard : UserControl
    {
        private Color _accent = UiTheme.CobaltBright;

        public Label RangeSelector => lblSubtitle;
        public Chart Chart { get { return chart; } }
        public Label EmptyLabel { get { return lblEmpty; } }

        public ChartCard()
        {
            InitializeComponent();
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            BackColor = UiTheme.Canvas;
            Padding = new Padding(26, 22, 24, 16);
            lblTitle.Font = new Font("Segoe UI Semibold", 13.5F);
            lblTitle.Height = 30;
            lblSubtitle.Font = new Font("Segoe UI", 9.5F);
            lblSubtitle.Height = 22;
            lblKpi.Font = new Font("Segoe UI Semibold", 9F);
            lblKpi.Height = 24;
            lblHint.Font = new Font("Segoe UI", 8.5F);
            lblHint.Height = 24;
            lblTitle.ForeColor = UiTheme.TextPrimary;
            lblSubtitle.ForeColor = UiTheme.TextMuted;
            lblEmpty.ForeColor = UiTheme.TextMuted;
            lblHint.ForeColor = UiTheme.TextMuted;
        }

        public void Bind(DashboardGraphDto graph, Color accent)
        {
            _accent = accent;
            lblTitle.Text = graph.Title;
            lblSubtitle.Text = graph.Subtitle + "    •    Change dates";
            lblSubtitle.Cursor = Cursors.Hand;
            lblSubtitle.ForeColor = UiTheme.Cobalt;
            lblHint.Text = "Click the chart background for totals or a point for its records.";
            lblKpi.Text = "Aligned KPI: " + graph.KpiCode;
            lblKpi.ForeColor = accent;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var card = new Rectangle(2, 2, Width - 9, Height - 9);
            UiTheme.DrawSoftShadow(g, card, 18, 10);
            using (var path = UiTheme.RoundedRect(card, 18))
            {
                using (var fill = new SolidBrush(UiTheme.Surface)) g.FillPath(fill, path);
                using (var border = new Pen(UiTheme.Border)) g.DrawPath(border, path);
            }

            // short accent bar beside the title
            var bar = new Rectangle(card.X + 14, card.Y + 24, 5, 26);
            using (var path = UiTheme.RoundedRect(bar, 2))
            using (var brush = new SolidBrush(_accent))
                g.FillPath(brush, path);
        }
    }
}
