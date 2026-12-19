using System.Windows.Forms;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms.Dialogs
{
    public partial class ReasonPromptDialog : Form
    {
        public string ReasonText => txtReason.Text.Trim();

        public ReasonPromptDialog(string title, string message)
        {
            InitializeComponent();
            UiTheme.StyleForm(this);
            UiTheme.StylePrimary(btnOk);
            UiTheme.StyleSecondary(btnCancel);
            Text = title;
            lblMessage.Text = message + (message.Contains("10") ? "" : "\r\nEnter at least 10 characters.");
            btnOk.Click += (s, e) =>
            {
                if (ReasonText.Length < 10)
                {
                    UiHelper.Warn("Please enter a reason of at least 10 characters.");
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };
        }
    }
}
