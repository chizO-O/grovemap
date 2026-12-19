using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms.Components
{
    public class Paper : Panel
    {
        public Paper() { DoubleBuffered = true; BackColor = UiTheme.Canvas; Padding = new Padding(16); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(UiTheme.Canvas);
            if (Width < 24 || Height < 24) return;
            using (var shade = UiTheme.RoundedRect(new Rectangle(2, 4, Width - 5, Height - 5), 14))
            using (var shadow = new SolidBrush(Color.FromArgb(225, 229, 246))) g.FillPath(shadow, shade);
            using (var card = UiTheme.RoundedRect(new Rectangle(1, 1, Width - 4, Height - 6), 14))
            using (var edge = new Pen(UiTheme.Border)) { g.FillPath(Brushes.White, card); g.DrawPath(edge, card); }
            base.OnPaint(e);
        }
    }

    /// <summary>Draws API projections and maps every painted selection back to its stable key.</summary>
    public class VisualCard : Paper
    {
        public ReportVisual Data { get; set; }
        public string Selection { get; set; }
        public bool Expanded { get; set; }
        public event Action<string> Pick;
        readonly List<(RectangleF rect, DashboardPointDto mark)> hits = new List<(RectangleF, DashboardPointDto)>();
        readonly ToolTip tip = new ToolTip();
        readonly Color blue = UiTheme.Cobalt, ink = UiTheme.TextPrimary, muted = UiTheme.TextMuted,
            teal = Color.FromArgb(20, 184, 166), purple = Color.FromArgb(139, 92, 246), pink = Color.FromArgb(236, 72, 153),
            orange = UiTheme.Warning, pale = Color.FromArgb(196, 206, 255);
        float sx = 1, sy = 1;
        public VisualCard() { TabStop = true; Cursor = Cursors.Hand; }
        protected override void Dispose(bool disposing) { if (disposing) tip.Dispose(); base.Dispose(disposing); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Enter) Pick?.Invoke(null); base.OnKeyDown(e); }
        DashboardPointDto At(MouseEventArgs e)
        {
            var x = e.X / sx; var y = e.Y / sy;
            if (Data?.Code == "V2")
            {
                double a = x - 98, b = y - 122, r = Math.Sqrt(a * a + b * b);
                if (r >= 40 && r <= 64)
                {
                    double angle = (Math.Atan2(b, a) * 180 / Math.PI + 450) % 360;
                    foreach (var m in Data.Points) { angle -= (double)(m.SecondaryValue ?? 0) * 3.6; if (angle <= 0) return m; }
                }
            }
            return hits.LastOrDefault(h => h.rect.Contains(x, y)).mark;
        }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) Pick?.Invoke(At(e)?.EvidenceKey);
            base.OnMouseClick(e);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            var m = At(e);
            var text = m == null ? Data?.Title : m.Label + " " + m.Band + " • " + m.Value.ToString("N2") + " " + m.Description;
            if (tip.GetToolTip(this) != text) tip.SetToolTip(this, text);
            base.OnMouseMove(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (!Expanded) base.OnPaint(e); else e.Graphics.Clear(Color.White);
            var g = e.Graphics;
            hits.Clear();
            if (Width < 60 || Height < 60 || Data == null) return;
            bool small = Data.Code[0] == 'M';
            float w = small ? 180 : 372, h = small ? 136 : 260;
            sx = Width / w; sy = Height / h;
            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Expanded && Data.Code == "V3" && Width > 500) { g.TranslateTransform(0, -Height * .14f); sy = Height / 192f; }
            else if (Expanded) { float ratio = Math.Min(sx, sy); g.TranslateTransform((Width - w * ratio) / 2, (Height - h * ratio) / 2); sx = sy = ratio; }
            g.ScaleTransform(sx, sy);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            void TextAt(string text, float x, float y, float width, float size, Color c, bool bold = false, bool center = false, float height = 0)
            {
                using (var f = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", size, GraphicsUnit.Pixel))
                using (var brush = new SolidBrush(c))
                using (var sf = new StringFormat { Alignment = center ? StringAlignment.Center : StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = height == 0 ? StringFormatFlags.NoWrap : 0 })
                    g.DrawString(text ?? "", f, brush, new RectangleF(x, y, width, height == 0 ? size * 1.55f : height), sf);
            }
            void Box(float x, float y, float width, float height, Color c, float radius = 4)
            {
                if (width < 0.5 || height < 0.5) return;
                using (var brush = new SolidBrush(c))
                {
                    if (radius < 1 || width < 4 || height < 4) g.FillRectangle(brush, x, y, width, height);
                    else using (var path = UiTheme.RoundedRect(new Rectangle((int)x, (int)y, (int)width, (int)height), (int)Math.Min(radius, Math.Min(width, height) / 2))) g.FillPath(brush, path);
                }
            }
            void Stroke(PointF[] path, Color c, float thick, bool curve = false)
            {
                using (var pen = new Pen(c, thick) { LineJoin = LineJoin.Round })
                {
                    if (path.Length > 1) { if (curve) g.DrawCurve(pen, path); else g.DrawLines(pen, path); }
                    else if (path.Length == 1) g.DrawEllipse(pen, path[0].X - 2, path[0].Y - 2, 4, 4);
                }
            }
            var ps = Data.Points;
            int n = ps.Count;
            float max = n == 0 ? 1 : Math.Max(1, (float)ps.Max(m => Math.Abs(m.Value)));
            Color[] palette = { blue, teal, purple, Color.FromArgb(251, 146, 60), pink, Color.SteelBlue, Color.SeaGreen };
            bool Active(DashboardPointDto p) => string.IsNullOrEmpty(Selection) || Selection == p.EvidenceKey;
            void Hit(float x, float y, float width, float height, DashboardPointDto p) => hits.Add((new RectangleF(x, y, width, height), p));
            if (small)
            {
                TextAt(Data.Title.ToUpperInvariant(), 13, 12, 156, 11, muted, true);
                if (Data.Code != "M2") TextAt(Data.Display, 12, 29, Data.Code == "M1" ? 103 : 146, Data.Display?.Length > 8 ? 19 : 24, ink, true);
                float level = Math.Min(100, Math.Max(0, (float)(Data.Level ?? 0)));
                if (Data.Code == "M1" || Data.Code == "M2")
                {
                    bool ring = Data.Code == "M1";
                    var bounds = ring ? new Rectangle(112, 32, 46, 46) : new Rectangle(44, 41, 92, 92);
                    using (var pen = new Pen(UiTheme.CobaltSoft, ring ? 6 : 9) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        g.DrawArc(pen, bounds, ring ? -90 : 180, ring ? 360 : 180);
                        pen.Color = ring ? blue : teal;
                        if (level > 0) g.DrawArc(pen, bounds, ring ? -90 : 180, (ring ? 360 : 180) * level / 100);
                    }
                    if (ring)
                    {
                        TextAt(Data.Level.HasValue ? Data.Level.Value.ToString("0") + "%" : "N/A", 111, 45, 48, 12, ink, true, true);
                        bool negative = Data.Note?.StartsWith("-") == true;
                        Box(13, 62, 84, 19, negative ? Color.MistyRose : Color.Honeydew, 8);
                        TextAt(Data.Note, 14, 62, 82, 11, Data.Note.Contains("N/A") ? muted : negative ? UiTheme.Danger : Color.SeaGreen, true, true);
                    }
                    else TextAt(Data.Display, 41, 58, 98, 21, ink, true, true);
                }
                if (Data.Code == "M3" && n > 0)
                    Stroke(ps.Select((m, i) => new PointF(18 + 138f * i / Math.Max(1, n - 1), 89 - 28 * (float)m.Value / max)).ToArray(), purple, 2.5f);
                if (Data.Code == "M4") for (int i = 0; i < n; i++) Box(14, 62 + i * Math.Min(8, 28f / Math.Max(1, n)), 146 * (float)ps[i].Value / max, n > 4 ? 4 : 6, Color.FromArgb(Math.Max(52, 255 - i * 24), orange), 3);
                if (Data.Code == "M5")
                {
                    TextAt("/ 5", 66, 40, 55, 12, muted, true);
                    for (int i = 0; i < n; i++) { float v = 30 * (float)ps[i].Value / max; Box(14 + i * 19, 94 - v, 15, v, Color.FromArgb(85 + 40 * i, pink), 3); }
                }
                if (Data.Code == "M6")
                {
                    TextAt("uptime", 82, 40, 68, 11, muted, true);
                    float x = 14; var sum = ps.Sum(a => a.Value);
                    for (int i = 0; i < n && sum > 0; i++) { float len = (float)(150 * ps[i].Value / sum); Box(x, 68, len, 8, new[] { UiTheme.Success, orange, UiTheme.Danger }[i], 2); x += len; }
                }
                TextAt(Data.Caption, 13, Data.Code == "M6" ? 81 : 94, 154, 11.3f, muted, false, false, 31);
            }
            else
            {
                if (!Expanded)
                {
                    TextAt(Data.Title, 14, 12, 232, 14.2f, ink, true);
                    Box(260, 14, 98, 17, UiTheme.CobaltSoft, 8);
                    TextAt("Basis: " + Data.Basis, 262, 14, 94, 10.3f, blue, true, true);
                }
                if (n == 0) TextAt(Data.Note == "Unavailable" ? Data.Caption : "N/A  ·  No matching records", 15, 104, 340, 14, muted, false, true);
                if ((Data.Code == "V1" || Data.Code.StartsWith("S")) && n > 0)
                {
                    var points = ps.Select((p, i) => new PointF(n == 1 ? 186 : 16 + i * 340f / (n - 1), 185 - 128 * (float)p.Value / max)).ToArray();
                    if (n > 1) using (var path = new GraphicsPath()) using (var fill = new LinearGradientBrush(new Point(0, 48), new Point(0, 200), Color.FromArgb(72, blue), Color.FromArgb(0, blue)))
                    {
                        path.AddCurve(points); path.AddLine(356, points.Last().Y, 356, 196); path.AddLine(356, 196, 16, 196); path.CloseFigure(); g.FillPath(fill, path);
                    }
                    Stroke(points, blue, 3, true);
                    for (int i = 0; i < n; i++)
                    {
                        var pt = points[i]; Hit(pt.X - 11, pt.Y - 12, 22, 24, ps[i]);
                        if (Data.Code == "S2") Box(pt.X - 9, pt.Y, 18, 189 - pt.Y, Active(ps[i]) ? blue : pale);
                        if (Selection == ps[i].EvidenceKey) Box(pt.X - 6, pt.Y - 6, 12, 12, orange, 6);
                        if (i == 0 || i == n / 2 || i == n - 1) TextAt(ps[i].Label, Math.Max(6, Math.Min(312, pt.X - 24)), 199, 50, 10, muted, false, true);
                    }
                    TextAt(Data.Note, 220, 34, 138, 12, Data.Note.StartsWith("-") ? UiTheme.Danger : Color.SeaGreen, true, true);
                }
                if (Data.Code == "V2" && n > 0)
                {
                    float angle = -90;
                    for (int i = 0; i < n; i++)
                    {
                        var m = ps[i]; float sweep = 3.6f * (float)(m.SecondaryValue ?? 0);
                        Color color = Active(m) ? palette[i % palette.Length] : pale;
                        using (var pen = new Pen(color, 23)) if (sweep > 0) g.DrawArc(pen, 47, 71, 102, 102, angle, sweep);
                        angle += sweep;
                        if (i < 8) { float y = 60 + i * Math.Min(30, 160f / n); Box(176, y + 5, 10, 10, color, 3); TextAt(m.Label, 192, y, 112, 12, ink); TextAt(m.Description, 304, y, 58, 11, muted, true); Hit(172, y, 190, 20, m); }
                    }
                    TextAt(Data.Display, 57, 111, 82, 13, ink, true, true);
                }
                if (Data.Code == "V3" && n > 0)
                {
                    float slot = 316f / n;
                    var line = new List<PointF>();
                    string key = Selection ?? "top";
                    for (int i = 0; i < n; i++)
                    {
                        var m = ps[i]; float x = 24 + i * slot, height = 125 * (float)m.Value / max;
                        bool active = m.EvidenceKey == key;
                        if (Expanded && active) Box(x, 38, slot + 1, 151, UiTheme.CobaltSoft, 5);
                        Box(x + 3, 182 - height, slot - 6, height, active ? blue : pale, 4);
                        line.Add(new PointF(x + slot / 2, 182 - 144 * (float)(m.SecondaryValue ?? 0) / 100));
                        Hit(x, 182 - height, slot, Math.Max(height, 6), m);
                    }
                    Stroke(line.ToArray(), orange, 2.5f);
                    TextAt(key == "top" ? Data.Caption : ps.FirstOrDefault(a => a.EvidenceKey == key)?.Label, 14, 192, 345, Expanded ? 8 : 11, muted, false, true);
                    if (Expanded) TextAt("Orange line   /   Cumulative share of revenue", 14, 204, 345, 8, muted, false, true);
                }
                if (Data.Code == "V4" && n > 0)
                {
                    for (int i = 0; i < n; i++)
                    {
                        var m = ps[i]; float width = Math.Max(n > 4 ? 186 : 118, 302 * (float)m.Value / max);
                        float slot = Math.Min(41, 163f / n);
                        float x = (w - width) / 2, y = 42 + slot * i;
                        Box(x, y, width, slot - 3, Active(m) ? Color.FromArgb(Math.Max(61, 255 - i * 32), blue) : UiTheme.CobaltSoft, 5);
                        TextAt(m.Label + " " + m.Value + (i == 0 ? "" : " · " + m.Description), x, y + 3, width, n > 4 ? 9f : 11.5f, i == 0 && Active(m) ? Color.White : ink, true, true);
                        Hit(x, y, width, slot - 3, m);
                    }
                    TextAt(Data.Caption, 12, 214, 344, 11, muted, false, true);
                }
                if (Data.Code == "V5" && n > 0)
                {
                    var groups = ps.GroupBy(m => m.Label).ToArray();
                    var bands = ps.Select(m => m.Band).Distinct().ToList();
                    float slot = 336f / groups.Length, peak = Math.Max(1, (float)groups.Max(group => group.Sum(m => m.Value)));
                    for (int i = 0; i < groups.Length; i++)
                    {
                        float x = 16 + i * slot + slot * .2f, y = 194;
                        foreach (var m in groups[i])
                        {
                            float height = 145 * (float)m.Value / peak; y -= height;
                            var color = palette[bands.IndexOf(m.Band) % palette.Length];
                            Box(x, y, slot * .6f, height, Active(m) ? color : pale, 0); Hit(x, y, slot * .6f, height, m);
                        }
                        if (i % Math.Max(1, (groups.Length + 7) / 8) == 0) TextAt(groups[i].Key.Substring(5), x - 4, 195, 32, 10, muted);
                    }
                    for (int i = 0; i < Math.Min(6, bands.Count); i++)
                    {
                        float x = 15 + i % 3 * 114, y = 211 + i / 3 * 16;
                        Box(x, y + 4, 8, 8, palette[i], 1); TextAt(bands[i], x + 12, y, 101, 10, muted);
                    }
                }
                if (Data.Code == "V6" && n > 0)
                {
                    float slot = 336f / (n / 4);
                    var line = new List<PointF>();
                    g.DrawLine(Pens.Lavender, 16, 120, 355, 120);
                    for (int i = 0; i < n; i += 4)
                    {
                        float x = 16 + (i / 4) * slot + slot * .2f, top = 120;
                        for (int j = 0; j < 3; j++)
                        {
                            var m = ps[i + j]; float v = 75 * Math.Abs((float)m.Value) / max;
                            if (j < 2) top -= v;
                            var color = j == 2 ? pink : j == 1 ? purple : blue;
                            float y = j == 2 ? 120 : top;
                            if (v > 0) { Box(x, y, slot * .6f, v, Active(m) ? color : pale); Hit(x, y, slot * .6f, v, m); }
                        }
                        var net = ps[i + 3]; float cy = 120 - 75 * (float)net.Value / max;
                        line.Add(new PointF(x + slot * .3f, cy));
                        Hit(x + slot * .3f - 5, cy - 5, 10, 10, net);
                        if (i / 4 % Math.Max(1, (n / 4 + 7) / 8) == 0) TextAt(ps[i].Label, x - 6, 196, 34, 10, muted);
                    }
                    Stroke(line.ToArray(), teal, 2.6f);
                    int pos = 16;
                    foreach (var label in new[] { "New", "Lost", "Net growth", "Reactivated" })
                    {
                        Box(pos, 222, 8, 8, label == "New" ? blue : label == "Lost" ? pink : label == "Reactivated" ? purple : teal, 1);
                        TextAt(label, pos + 12, 217, 75, 10.5f, muted); pos += label.Length > 4 ? 95 : 62;
                    }
                }
            }
            g.Restore(state);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, new Rectangle(7, 7, Width - 14, Height - 15));
        }
    }
}