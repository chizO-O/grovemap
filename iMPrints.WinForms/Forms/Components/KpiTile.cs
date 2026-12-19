using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms.Components
{
    /// <summary>
    /// Owner-drawn KPI tile: rounded gradient card with a soft shadow, title, large value,
    /// target, delta chip vs the previous equal-length period and a sparkline. A tile can also
    /// render as a semicircular gauge against its target. Click raises TileClick (insight dialog).
    /// </summary>
    public partial class KpiTile : UserControl
    {
        public event Action<KpiTile> TileClick;

        public string KpiCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string ValueText { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public string TargetText { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public decimal? DeltaPercent { get; set; }
        public string Direction { get; set; } = "Flat";
        public bool HigherIsBetter { get; set; } = true;
        /// <summary>Render the tile as a semicircular gauge instead of value + sparkline.</summary>
        public bool IsGauge { get; set; }
        public decimal GaugePercent { get; set; }
        /// <summary>True when the gauge shows value / target (rather than a value that is already a percentage).</summary>
        public bool PercentOfTarget { get; set; }
        public List<decimal> Sparkline { get; } = new List<decimal>();
        public int TintIndex { get; set; }

        private bool _hover;

        public KpiTile()
        {
            InitializeComponent();
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            BackColor = UiTheme.Canvas;
            Click += (s, e) => TileClick?.Invoke(this);
            MouseEnter += (s, e) => { _hover = true; Invalidate(); };
            MouseLeave += (s, e) => { _hover = false; Invalidate(); };
        }

        public void Bind(DashboardKpiDto kpi)
        {
            KpiCode = kpi.KpiCode;
            Title = kpi.Title;
            Unit = kpi.Unit;
            HigherIsBetter = kpi.HigherIsBetter;
            IsGauge = kpi.IsGauge;
            DeltaPercent = kpi.DeltaPercent;
            Direction = kpi.TrendDirection;
            Sparkline.Clear();
            if (kpi.Sparkline != null) Sparkline.AddRange(kpi.Sparkline);

            ValueText = kpi.IsAvailable ? FormatValue(kpi.Value, kpi.Unit) : "N/A";
            TargetText = kpi.Target > 0 ? "Target " + FormatValue(kpi.Target, kpi.Unit) : string.Empty;
            PercentOfTarget = !kpi.IsGauge;
            GaugePercent = kpi.IsGauge ? Math.Max(0, Math.Min(100, kpi.Value))
                                       : (kpi.Target > 0 ? Math.Max(0, Math.Min(100, kpi.Value / kpi.Target * 100m)) : 0);
            Invalidate();
        }

        private static string FormatValue(decimal value, string unit)
        {
            switch (unit)
            {
                case "₱": return "₱" + value.ToString("N0");
                case "%": return value.ToString("N1") + "%";
                default: return value.ToString("N0");
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color accent = UiTheme.CardAccent(TintIndex);
            var card = new Rectangle(2, 2, Width - 9, Height - 9);
            UiTheme.DrawSoftShadow(g, card, 18, _hover ? 20 : 11);

            using (var path = UiTheme.RoundedRect(card, 18))
            {
                using (var fill = new SolidBrush(UiTheme.Surface)) g.FillPath(fill, path);
                using (var border = new Pen(_hover ? accent : UiTheme.Border, _hover ? 2F : 1F)) g.DrawPath(border, path);
            }

            // header: accent dot + title (+ "Analyze" cue on hover)
            using (var titleFont = FitFont(g, Title, card.Width - 48, 10F, 8F))
            using (var mutedBrush = new SolidBrush(UiTheme.TextMuted))
            using (var dot = new SolidBrush(accent))

            {
                g.FillEllipse(dot, card.X + 18, card.Y + 19, 9, 9);
                var titleRect = new RectangleF(card.X + 34, card.Y + 14, card.Width - 48, 20);
                using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                    g.DrawString(Title, titleFont, mutedBrush, titleRect, sf);
            }

            if (IsGauge) DrawGaugeTile(g, card, accent);
            else DrawValueTile(g, card, accent);
        }

        // ------------------------------------------------------------ value tile

        private void DrawValueTile(Graphics g, Rectangle card, Color accent)
        {
            bool showUnit = !string.IsNullOrEmpty(Unit) && Unit != "\u20B1" && Unit != "%";
            float maxWidth = card.Width - 36 - (showUnit ? 46 : 0);
            using (var valueFont = FitFont(g, ValueText, maxWidth, 34F, 16F))
            using (var smallFont = new Font("Segoe UI", 9F))
            using (var foreBrush = new SolidBrush(UiTheme.TextPrimary))
            using (var mutedBrush = new SolidBrush(UiTheme.TextMuted))
            {
                int valueY = card.Y + 38;
                g.DrawString(ValueText, valueFont, foreBrush, card.X + 16, valueY);
                int valueHeight = (int)valueFont.GetHeight(g);
                if (showUnit)
                {
                    float vw = g.MeasureString(ValueText, valueFont).Width;
                    g.DrawString(Unit, smallFont, mutedBrush, card.X + 16 + vw - 6, valueY + valueHeight - 24);
                }

                int chipY = valueY + valueHeight + 2;
                DrawDeltaChip(g, card.X + 18, chipY);

                if (!string.IsNullOrEmpty(TargetText))
                {
                    var ts = g.MeasureString(TargetText, smallFont);
                    g.DrawString(TargetText, smallFont, mutedBrush, card.Right - ts.Width - 16, chipY + 3);

                    // progress towards the target
                    var track = new Rectangle(card.X + 18, chipY + 30, card.Width - 36, 6);
                    using (var path = UiTheme.RoundedRect(track, 3))
                    using (var trackBrush = new SolidBrush(UiTheme.Tint(accent, 0.86)))
                        g.FillPath(trackBrush, path);
                    int fillW = (int)(track.Width * (double)Math.Max(0, Math.Min(100, GaugePercent)) / 100.0);
                    if (fillW >= 6)
                        using (var path = UiTheme.RoundedRect(new Rectangle(track.X, track.Y, fillW, track.Height), 3))
                        using (var fillBrush = new SolidBrush(accent))
                            g.FillPath(fillBrush, path);
                    chipY += 12;
                }

                var spark = new Rectangle(card.X + 18, chipY + 32, card.Width - 36, card.Bottom - 14 - (chipY + 32));
                DrawSparkline(g, spark, accent);
            }
        }

        // ------------------------------------------------------------ gauge tile

        private void DrawGaugeTile(Graphics g, Rectangle card, Color accent)
        {
            int top = card.Y + 46;
            int availH = card.Bottom - 34 - top;
            int r = Math.Max(40, Math.Min((card.Width - 56) / 2, availH));
            int cx = card.X + card.Width / 2;
            int cy = top + r + 2;
            var rect = new Rectangle(cx - r + 9, cy - r + 9, 2 * r - 18, 2 * r - 18);
            double pct = (double)Math.Max(0, Math.Min(100, GaugePercent));

            Color gaugeColor;
            if (HigherIsBetter) gaugeColor = pct >= 80 ? UiTheme.Success : pct >= 50 ? accent : UiTheme.Warning;
            else gaugeColor = pct <= 50 ? UiTheme.Success : pct <= 80 ? UiTheme.Warning : UiTheme.Danger;

            using (var bg = new Pen(UiTheme.Tint(accent, 0.86), 16) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawArc(bg, rect, 180, 180);
            if (pct > 0)
                using (var fg = new Pen(gaugeColor, 16) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawArc(fg, rect, 180, (float)(180 * pct / 100.0));

            using (var foreBrush = new SolidBrush(UiTheme.TextPrimary))
            using (var mutedBrush = new SolidBrush(UiTheme.TextMuted))
            using (var small = new Font("Segoe UI", 9F))
            {
                string main = ValueText;
                using (var vf = FitFont(g, main, 2 * r - 70, 24F, 12F))
                {
                    var ms = g.MeasureString(main, vf);
                    g.DrawString(main, vf, foreBrush, cx - ms.Width / 2, cy - ms.Height - 2);
                }
                string sub = "On-time deliveries";
                var ss = g.MeasureString(sub, small);
                g.DrawString(sub, small, mutedBrush, cx - ss.Width / 2, cy + 2);

                if (!string.IsNullOrEmpty(TargetText))
                {
                    var ts = g.MeasureString(TargetText, small);
                    g.DrawString(TargetText, small, mutedBrush, cx - ts.Width / 2, card.Bottom - 26);
                }
            }
        }

        // ------------------------------------------------------------ helpers

        private static Font FitFont(Graphics g, string text, float maxWidth, float startSize, float minSize)
        {
            Font font = null;
            for (float size = startSize; size >= minSize; size -= 1F)
            {
                if (font != null) font.Dispose();
                font = new Font("Segoe UI Semibold", size);
                if (g.MeasureString(text, font).Width <= maxWidth) break;
            }
            return font;
        }

        /// <summary>Soft-tinted delta chip (green when the change is good, red when bad) plus caption.</summary>
        private void DrawDeltaChip(Graphics g, int x, int y)
        {
            using (var caption = new Font("Segoe UI", 8.5F))
            using (var mutedBrush = new SolidBrush(UiTheme.TextMuted))
            {
                if (!DeltaPercent.HasValue || Direction == "Flat")
                {
                    g.DrawString("\u2014 flat vs prev. period", caption, mutedBrush, x, y + 2);
                    return;
                }

                bool good = Direction == "Up" ? HigherIsBetter : !HigherIsBetter;
                Color chipColor = good ? UiTheme.Success : UiTheme.Danger;
                string arrow = Direction == "Up" ? "\u25B2" : "\u25BC";
                string text = arrow + " " + Math.Abs(DeltaPercent.Value).ToString("N1") + "%";
                using (var chipFont = new Font("Segoe UI Semibold", 9F))
                {
                    var size = g.MeasureString(text, chipFont);
                    var chipRect = new Rectangle(x, y, (int)size.Width + 8, 22);
                    using (var path = UiTheme.RoundedRect(chipRect, 10))
                    using (var fill = new SolidBrush(UiTheme.Tint(chipColor, 0.86)))
                        g.FillPath(fill, path);
                    using (var textBrush = new SolidBrush(chipColor))
                        g.DrawString(text, chipFont, textBrush, chipRect.X + 4, chipRect.Y + 2);
                    g.DrawString("vs prev. period", caption, mutedBrush, chipRect.Right + 8, chipRect.Y + 3);
                }
            }
        }

        private void DrawSparkline(Graphics g, Rectangle rect, Color accent)
        {
            if (Sparkline == null || Sparkline.Count < 2 || rect.Height < 16) return;
            decimal min = Sparkline.Min(), max = Sparkline.Max();
            double span = (double)(max - min);
            if (span <= 0) span = 1;

            var points = new PointF[Sparkline.Count];
            for (int i = 0; i < Sparkline.Count; i++)
            {
                float x = rect.Left + rect.Width * i / (float)(Sparkline.Count - 1);
                float y = rect.Bottom - 5 - (float)((double)(Sparkline[i] - min) / span) * (rect.Height - 10);
                points[i] = new PointF(x, y);
            }

            // soft gradient area under a smooth curve
            var fill = new PointF[points.Length + 2];
            points.CopyTo(fill, 0);
            fill[points.Length] = new PointF(rect.Right, rect.Bottom);
            fill[points.Length + 1] = new PointF(rect.Left, rect.Bottom);
            using (var path = new GraphicsPath())
            {
                path.AddCurve(points, 0.35F);
                path.AddLine(rect.Right, rect.Bottom, rect.Left, rect.Bottom);
                path.CloseFigure();
                using (var area = new LinearGradientBrush(rect, Color.FromArgb(70, accent), Color.FromArgb(0, accent), LinearGradientMode.Vertical))
                    g.FillPath(area, path);
            }
            using (var line = new Pen(accent, 2.6F) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawCurve(line, points, 0.35F);
            var last = points[points.Length - 1];
            using (var ring = new SolidBrush(Color.White))
            using (var dot = new SolidBrush(accent))
            {
                g.FillEllipse(ring, last.X - 5F, last.Y - 5F, 10, 10);
                g.FillEllipse(dot, last.X - 3.5F, last.Y - 3.5F, 7, 7);
            }
        }
    }
}
