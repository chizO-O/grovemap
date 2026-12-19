using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms.Components
{
    /// <summary>Helpers shared by the navigation controls.</summary>
    internal static class NavGlyph
    {
        /// <summary>"Print Order Management" -> "PO", "Audit Log" -> "AL", "Reporting and Analytics" -> "RA".</summary>
        public static string Initials(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "?";
            var letters = new System.Text.StringBuilder();
            foreach (var word in text.Split(new[] { ' ', '-', '&' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string w = word.Trim();
                if (w.Length == 0) continue;
                string lower = w.ToLowerInvariant();
                if (lower == "and" || lower == "of" || lower == "the") continue;
                if (!char.IsLetterOrDigit(w[0])) continue;
                letters.Append(char.ToUpperInvariant(w[0]));
                if (letters.Length == 2) break;
            }
            return letters.Length == 0 ? "?" : letters.ToString();
        }
    }

    /// <summary>
    /// One sidebar entry: rounded pill, a soft badge with the module initials and the module name.
    /// The active entry is a solid white pill; hovering lightens the pill.
    /// </summary>
    public class SidebarItem : Control
    {
        private bool _hover;
        private bool _active;

        public string Module { get; private set; }

        public bool Active
        {
            get { return _active; }
            set { _active = value; Invalidate(); }
        }

        public SidebarItem(string module)
        {
            Module = module;
            Text = module.Replace(" Management","").Replace("Reporting and Analytics","Reporting & Analytics").Replace("Product and Inventory","Inventory").Replace("Lead & Pipeline","Leads & Pipeline").Replace("Customer","Customers").Replace("Print Order","Print Orders").Replace("Promotions & Retentions","Promotions &\nRetentions");
            Height = 46;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = UiTheme.Sidebar;
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(UiTheme.Sidebar);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var pill = new Rectangle(0, 2, Width - 1, Height - 5);
            if (_active || _hover)
            {
                using (var path = UiTheme.RoundedRect(pill, 12))
                using (var fill = new SolidBrush(_active ? Color.White : UiTheme.SidebarHover))
                    g.FillPath(fill, path);
            }

            // initials badge
            var badge = new Rectangle(pill.X + 10, pill.Y + (pill.Height - 28) / 2, 28, 28);
            Color badgeFill = _active ? UiTheme.CobaltSoft : Color.FromArgb(255, 53, 70, 201);
            Color badgeText = _active ? UiTheme.Cobalt : Color.White;
            using (var path = UiTheme.RoundedRect(badge, 8))
            using (var fill = new SolidBrush(badgeFill))
                g.FillPath(fill, path);
            using (var f = new Font("Segoe UI Semibold", 8.5F))
            using (var b = new SolidBrush(badgeText))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(Module=="Home"?"HM":Module.StartsWith("Customer")?"CU":Module.StartsWith("Product")?"IN":Module.StartsWith("Equipment")?"EQ":NavGlyph.Initials(Module), f, b, badge, sf);

            // label
            var textRect = new Rectangle(badge.Right + 10, pill.Y, pill.Right - badge.Right - 16, pill.Height);
            using (var f = new Font("Segoe UI" + (_active ? " Semibold" : ""), 9F))
            using (var b = new SolidBrush(_active ? UiTheme.Cobalt : Color.White))
            using (var sf = new StringFormat
            {
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = 0
            })
                g.DrawString(Text, f, b, textRect, sf);
        }
    }

    /// <summary>A clickable module card for the home screen: soft shadow, coloured badge, name and an "Open" cue.</summary>
    public class ModuleCard : Control
    {
        private bool _hover;
        private readonly Color _accent;

        public string Module { get; private set; }

        public ModuleCard(string module, int accentIndex)
        {
            Module = module;
            Text = module;
            _accent = UiTheme.CardAccent(accentIndex);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            BackColor = UiTheme.Canvas;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(UiTheme.Canvas);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var card = new Rectangle(2, 2, Width - 9, Height - 9);
            UiTheme.DrawSoftShadow(g, card, 16, _hover ? 18 : 10);
            using (var path = UiTheme.RoundedRect(card, 16))
            {
                using (var fill = new SolidBrush(UiTheme.Surface)) g.FillPath(fill, path);
                using (var border = new Pen(_hover ? _accent : UiTheme.Border, _hover ? 2F : 1F)) g.DrawPath(border, path);
            }

            var badge = new Rectangle(card.X + 18, card.Y + 18, 46, 46);
            using (var path = UiTheme.RoundedRect(badge, 14))
            using (var fill = new SolidBrush(UiTheme.Tint(_accent, 0.86)))
                g.FillPath(fill, path);
            using (var f = new Font("Segoe UI Semibold", 12F))
            using (var b = new SolidBrush(_accent))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(NavGlyph.Initials(Module), f, b, badge, sf);

            using (var f = new Font("Segoe UI Semibold", 11F))
            using (var b = new SolidBrush(UiTheme.TextPrimary))
            using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisWord })
                g.DrawString(Module, f, b, new RectangleF(card.X + 18, card.Y + 74, card.Width - 36, 44), sf);

            using (var f = new Font("Segoe UI Semibold", 9F))
            using (var b = new SolidBrush(_hover ? _accent : UiTheme.TextMuted))
                g.DrawString("Open  ›", f, b, card.X + 18, card.Bottom - 28);
        }
    }

    /// <summary>
    /// Home-screen hero banner (the "Good Day, Dr. Nicholls!" card of the reference design):
    /// blue gradient, soft decorative circles, date chip, greeting and a subtitle.
    /// </summary>
    public class WelcomeBanner : Control
    {
        public string Greeting { get; set; } = string.Empty;
        public string SubText { get; set; } = string.Empty;
        public string DateText { get; set; } = string.Empty;

        public WelcomeBanner()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            BackColor = UiTheme.Canvas;
            Height = 190;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(UiTheme.Canvas);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var card = new Rectangle(0, 0, Width - 9, Height - 9);
            UiTheme.DrawSoftShadow(g, card, 20, 12);

            using (var path = UiTheme.RoundedRect(card, 20))
            {
                using (var brush = new LinearGradientBrush(card, UiTheme.CobaltBright, UiTheme.CobaltDark, LinearGradientMode.ForwardDiagonal))
                    g.FillPath(brush, path);

                // decorative translucent circles
                g.SetClip(path);
                using (var c1 = new SolidBrush(Color.FromArgb(28, 255, 255, 255)))
                using (var c2 = new SolidBrush(Color.FromArgb(18, 255, 255, 255)))
                using (var c3 = new SolidBrush(Color.FromArgb(22, 255, 255, 255)))
                {
                    g.FillEllipse(c1, card.Right - 260, card.Y - 90, 320, 320);
                    g.FillEllipse(c2, card.Right - 420, card.Bottom - 90, 260, 260);
                    g.FillEllipse(c3, card.Right - 130, card.Bottom - 120, 150, 150);
                }
                g.ResetClip();
            }

            // date chip
            if (!string.IsNullOrEmpty(DateText))
            {
                using (var f = new Font("Segoe UI Semibold", 9.5F))
                {
                    var size = g.MeasureString(DateText, f);
                    var chip = new Rectangle(card.X + 28, card.Y + 26, (int)size.Width + 26, 30);
                    using (var path = UiTheme.RoundedRect(chip, 12))
                    using (var fill = new SolidBrush(Color.FromArgb(55, 255, 255, 255)))
                        g.FillPath(fill, path);
                    g.DrawString(DateText, f, Brushes.White, chip.X + 13, chip.Y + 6);
                }
            }

            using (var f = new Font("Segoe UI Semibold", 24F))
                g.DrawString(Greeting, f, Brushes.White, card.X + 26, card.Y + 70);
            using (var f = new Font("Segoe UI", 11F))
            using (var b = new SolidBrush(Color.FromArgb(225, 232, 255)))
                g.DrawString(SubText, f, b, card.X + 28, card.Y + 122);
        }
    }
}
