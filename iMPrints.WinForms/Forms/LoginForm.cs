using System;
using System.Windows.Forms;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    public partial class LoginForm : Form
    {
        public LoginForm()
        {
            InitializeComponent();

            UiTheme.StyleForm(this);
            BackColor = UiTheme.Surface;
            pnlHeader.BackColor = UiTheme.Cobalt;
            lblBrand.BackColor = System.Drawing.Color.Transparent;
            lblSubtitle.BackColor = System.Drawing.Color.Transparent;
            lblBrand.ForeColor = System.Drawing.Color.White;
            lblBrand.Font = new System.Drawing.Font("Segoe UI Semibold", 26F);
            lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(219, 228, 255);

            // blue gradient header with soft decorative circles (same look as the home banner)
            pnlHeader.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                var r = pnlHeader.ClientRectangle;
                using (var brush = new System.Drawing.Drawing2D.LinearGradientBrush(r, UiTheme.CobaltBright, UiTheme.CobaltDark,
                    System.Drawing.Drawing2D.LinearGradientMode.ForwardDiagonal))
                    g.FillRectangle(brush, r);
                using (var c1 = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(26, 255, 255, 255)))
                using (var c2 = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(18, 255, 255, 255)))
                {
                    g.FillEllipse(c1, r.Right - 150, r.Y - 70, 220, 220);
                    g.FillEllipse(c2, r.X - 60, r.Bottom - 60, 160, 160);
                }
            };

            lblUsername.ForeColor = UiTheme.TextPrimary;
            lblPassword.ForeColor = UiTheme.TextPrimary;
            txtUsername.ForeColor = UiTheme.TextPrimary;
            txtPassword.ForeColor = UiTheme.TextPrimary;
            btnLogin.Text = "LOG IN";
            UiTheme.StylePrimary(btnLogin);
            btnLogin.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Bold);
            lblError.ForeColor = UiTheme.Danger;
            lblHint.ForeColor = UiTheme.TextMuted;
            btnLogin.SizeChanged += (s, e) => UiTheme.Round(btnLogin, 12);
            UiTheme.Round(btnLogin, 12);
        }

        private async void btnLogin_Click(object sender, EventArgs e)
        {
            lblError.Text = string.Empty;

            if (string.IsNullOrWhiteSpace(txtUsername.Text) || string.IsNullOrEmpty(txtPassword.Text))
            {
                lblError.Text = "Please enter your username and password.";
                return;
            }

            btnLogin.Enabled = false;
            btnLogin.Text = "SIGNING IN...";
            try
            {
                var response = await ApiClient.LoginAsync(txtUsername.Text.Trim(), txtPassword.Text);
                Session.Start(response);
                DialogResult = DialogResult.OK;
            }
            catch (ApiException ex)
            {
                lblError.Text = ex.Message;
                txtPassword.Clear();
                txtPassword.Focus();
            }
            catch (Exception ex)
            {
                lblError.Text = ex.Message;
            }
            finally
            {
                btnLogin.Enabled = true;
                btnLogin.Text = "LOG IN";
            }
        }
    }
}
