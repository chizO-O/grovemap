using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace iMPrints.WinForms.Services
{
    /// <summary>
    /// Single source of truth for the iMPrints look and feel.
    /// Cobalt is the brand accent; slate + soft grey keep the UI calm and professional.
    /// No CSS, no images - pure WinForms drawing so the theme works on every Windows box.
    /// </summary>
    public static class UiTheme
    {
        // ---- brand palette -------------------------------------------------
        // The Cobalt* names are kept so every existing form picks up the new blue theme.
        public static readonly Color Cobalt = Color.FromArgb(67, 85, 231);         // #4355E7 deep blue (primary)
        public static readonly Color CobaltBright = Color.FromArgb(74, 144, 217);  // hover / highlights
        public static readonly Color CobaltDark = Color.FromArgb(37, 45, 74);     // headings on light backgrounds
        public static readonly Color CobaltSoft = Color.FromArgb(231, 235, 252);   // soft tint (selection, chips)

        public static readonly Color Sidebar = Cobalt;                             // blue sidebar like the reference
        public static readonly Color SidebarHover = Color.FromArgb(88, 117, 245);
        public static readonly Color Canvas = Color.FromArgb(238, 240, 250);       // page background
        public static readonly Color Surface = Color.White;
        public static readonly Color Border = Color.FromArgb(226, 231, 246);
        public static readonly Color TextPrimary = Color.FromArgb(37, 45, 74);     // deep indigo-navy
        public static readonly Color TextMuted = Color.FromArgb(104, 115, 146);

        public static readonly Color Success = Color.FromArgb(34, 197, 94);
        public static readonly Color Danger = Color.FromArgb(239, 68, 68);
        public static readonly Color Warning = Color.FromArgb(249, 115, 22);

        /// <summary>Deterministic palette used for chart points and legends.</summary>
        public static readonly Color[] ChartPalette =
        {
            Color.FromArgb(67, 85, 231),    // royal blue
            Color.FromArgb(20, 184, 166),   // teal
            Color.FromArgb(139, 92, 246),   // violet
            Color.FromArgb(251, 146, 60),   // orange
            Color.FromArgb(236, 72, 153),   // pink
            Color.FromArgb(56, 189, 248),   // sky
            Color.FromArgb(34, 197, 94),    // green
            Color.FromArgb(245, 158, 11),   // amber
            Color.FromArgb(100, 116, 139),  // slate
            Color.FromArgb(239, 68, 68)     // red
        };

        public static Font H1 { get { return new Font("Segoe UI Semibold", 17F); } }
        public static Font H2 { get { return new Font("Segoe UI Semibold", 12F); } }
        public static Font Body { get { return new Font("Segoe UI", 9.5F); } }
        public static Font BodyBold { get { return new Font("Segoe UI Semibold", 9.5F); } }

        /// <summary>Per-card accent colours (blue, teal, violet, orange, pink, green) so the six dashboard cards look distinct.</summary>
        public static readonly Color[] CardAccents =
        {
            Color.FromArgb(67, 85, 231),
            Color.FromArgb(20, 184, 166),
            Color.FromArgb(139, 92, 246),
            Color.FromArgb(251, 146, 60),
            Color.FromArgb(236, 72, 153),
            Color.FromArgb(34, 197, 94)
        };

        public static Color CardAccent(int index)
        {
            return CardAccents[((index % CardAccents.Length) + CardAccents.Length) % CardAccents.Length];
        }

        /// <summary>Rounded rectangle path used by owner-drawn cards and tiles.</summary>
        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>Soft layered drop shadow under a card. The card rectangle must leave about 7 px free on the right and bottom.</summary>
        public static void DrawSoftShadow(Graphics g, Rectangle card, int radius, int alpha)
        {
            for (int i = 3; i >= 1; i--)
            {
                var r = new Rectangle(card.X - i + 1, card.Y + i, card.Width + 2 * i - 2, card.Height + i);
                using (var path = RoundedRect(r, radius + i))
                using (var brush = new SolidBrush(Color.FromArgb(alpha, 40, 58, 160)))
                    g.FillPath(brush, path);
            }
        }

        /// <summary>Mixes a colour with white; amount 0 = original, 1 = white. Used for soft tints.</summary>
        public static Color Tint(Color c, double amount)
        {
            amount = Math.Max(0, Math.Min(1, amount));
            return Color.FromArgb(
                (int)(c.R + (255 - c.R) * amount),
                (int)(c.G + (255 - c.G) * amount),
                (int)(c.B + (255 - c.B) * amount));
        }

        public static Color PaletteColor(int index)
        {
            if (ChartPalette.Length == 0) return Cobalt;
            return ChartPalette[((index % ChartPalette.Length) + ChartPalette.Length) % ChartPalette.Length];
        }

        /// <summary>Gives a control rounded corners (used for primary buttons and chips).</summary>
        public static void Round(Control control, int radius)
        {
            if (control == null || control.Width <= 0 || control.Height <= 0) return;
            using (var path = RoundedRect(new Rectangle(0, 0, control.Width, control.Height), radius))
                control.Region = new Region(path);
        }

        // ---- forms ---------------------------------------------------------
        public static void StyleForm(Form form)
        {
            if (form == null) return;
            form.BackColor = Canvas;
            form.Font = Body;
            form.ForeColor = TextPrimary;
        }

        // ---- buttons -------------------------------------------------------
        public static void StylePrimary(Button button)
        {
            StyleButton(button, Cobalt, CobaltBright, Color.White);
        }

        public static void StyleSuccess(Button button)
        {
            StyleButton(button, Success, Color.FromArgb(34, 197, 94), Color.White);
        }

        public static void StyleDanger(Button button)
        {
            StyleButton(button, Danger, Color.FromArgb(220, 38, 38), Color.White);
        }

        public static void StyleSecondary(Button button)
        {
            if (button == null) return;
            button.BackColor = Surface;
            button.ForeColor = Cobalt;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Cobalt;
            button.FlatAppearance.MouseOverBackColor = CobaltSoft;
            button.Cursor = Cursors.Hand;
        }

        /// <summary>Use inside flow/table layouts. Never enlarge fixed-coordinate buttons in place.</summary>
        public static void PadToolbarButton(Button button, int minWidth = 90)
        {
            button.AutoSize = true;
            button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            button.Padding = new Padding(10, 5, 10, 5);
            button.MinimumSize = new Size(minWidth, Math.Max(36, button.Font.Height + 16));
            button.Margin = new Padding(0, 0, 8, 6);
            button.TextAlign = ContentAlignment.MiddleCenter;
        }

        private static void StyleButton(Button button, Color back, Color hover, Color fore)
        {
            if (button == null) return;
            button.BackColor = back;
            button.ForeColor = fore;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = hover;
            button.Cursor = Cursors.Hand;
            button.UseVisualStyleBackColor = false;
        }

        // ---- grids ---------------------------------------------------------
        /// <summary>Applies the cobalt data-grid style. Safe to call before or after binding.</summary>
        public static void StyleGrid(DataGridView grid)
        {
            if (grid == null) return;

            grid.BackgroundColor = Surface;
            grid.BorderStyle = BorderStyle.None;
            grid.GridColor = Border;
            grid.EnableHeadersVisualStyles = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            grid.RowTemplate.Height = 36;

            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersDefaultCellStyle.BackColor = CobaltSoft;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = CobaltDark;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = CobaltSoft;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = CobaltDark;
            grid.ColumnHeadersDefaultCellStyle.Font = BodyBold;
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 4, 6, 4);
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            if (grid.ColumnHeadersHeight < 38) grid.ColumnHeadersHeight = 38;

            grid.DefaultCellStyle.BackColor = Surface;
            grid.DefaultCellStyle.ForeColor = TextPrimary;
            grid.DefaultCellStyle.SelectionBackColor = CobaltSoft;
            grid.DefaultCellStyle.SelectionForeColor = CobaltDark;
            grid.DefaultCellStyle.Padding = new Padding(6, 2, 6, 2);
            grid.DefaultCellStyle.Font = Body;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 250, 255);
            grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = CobaltSoft;
        }

        // ---- charts --------------------------------------------------------
        public static void StyleChart(Chart chart)
        {
            if (chart == null) return;

            chart.BackColor = Surface;
            chart.BorderlineDashStyle = ChartDashStyle.NotSet;
            chart.AntiAliasing = AntiAliasingStyles.All;
            chart.TextAntiAliasingQuality = TextAntiAliasingQuality.High;

            foreach (ChartArea area in chart.ChartAreas)
            {
                area.BackColor = Surface;
                area.BorderDashStyle = ChartDashStyle.NotSet;
                foreach (var axis in new[] { area.AxisX, area.AxisY })
                {
                    axis.LineColor = Color.Transparent;
                    axis.MajorGrid.LineColor = Color.FromArgb(233, 237, 250);
                    axis.MajorGrid.LineDashStyle = ChartDashStyle.Dash;
                    axis.MajorTickMark.Enabled = false;
                    axis.LabelStyle.Font = new Font("Segoe UI", 9.5F);
                    axis.LabelStyle.ForeColor = TextMuted;
                    axis.TitleFont = new Font("Segoe UI Semibold", 9.5F);
                    axis.TitleForeColor = TextMuted;
                }
            }

            foreach (ChartArea a in chart.ChartAreas) a.AxisX.MajorGrid.Enabled = false;
            chart.Titles.Clear();
        }

        public static void StyleTitles(Chart chart, Color color)
        {
            foreach (Title title in chart.Titles)
                if (title.ForeColor == Color.Empty || title.ForeColor == Color.Black)
                    title.ForeColor = color;
        }

        // ---- recursive polish ---------------------------------------------
        /// <summary>
        /// Walks a loaded module and applies the theme to grids, group boxes, text boxes and
        /// any button that has not already been given an explicit brand colour.
        /// Called from MainForm.SetContent so every module inherits the theme automatically.
        /// </summary>
        public static void Polish(Control root)
        {
            if (root == null) return;

            var grid = root as DataGridView;
            if (grid != null) StyleGrid(grid);

            var group = root as GroupBox;
            if (group != null)
            {
                group.ForeColor = CobaltDark;
                group.Font = BodyBold;
                group.BackColor = Surface;
            }

            var textBox = root as TextBox;
            if (textBox != null)
            {
                textBox.BorderStyle = BorderStyle.FixedSingle;
                textBox.BackColor = Surface;
                textBox.ForeColor = TextPrimary;
                textBox.Font = Body;
            }

            var combo = root as ComboBox;
            if (combo != null)
            {
                combo.BackColor = Surface;
                combo.ForeColor = TextPrimary;
                combo.Font = Body;
            }

            var numeric = root as NumericUpDown;
            if (numeric != null)
            {
                numeric.BorderStyle = BorderStyle.FixedSingle;
                numeric.BackColor = Surface;
                numeric.ForeColor = TextPrimary;
            }

            var button = root as Button;
            if (button != null && button.FlatStyle == FlatStyle.Standard)
                StyleSecondary(button);

            foreach (Control child in root.Controls)
                Polish(child);
        }
    }
}
