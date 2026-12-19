using System.Windows.Forms;
using System.Drawing;
namespace iMPrints.WinForms.Forms.Dialogs
{
    partial class ReasonPromptDialog
    {
        private System.ComponentModel.IContainer components = null;
        private Label lblMessage;
        private TextBox txtReason;
        private FlowLayoutPanel pnlButtons;
        private Button btnOk;
        private Button btnCancel;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.lblMessage = new Label();
            this.txtReason = new TextBox();
            this.pnlButtons = new FlowLayoutPanel();
            this.btnOk = new Button();
            this.btnCancel = new Button();
            this.pnlButtons.SuspendLayout();
            this.SuspendLayout();

            this.lblMessage.Dock = DockStyle.Fill;
            this.lblMessage.Padding = new Padding(12, 12, 12, 6);
            this.lblMessage.Text = "Reason (minimum 10 characters, recorded in the Audit Log):";
            this.lblMessage.TextAlign = ContentAlignment.MiddleLeft;
            this.lblMessage.Margin = Padding.Empty;

            this.txtReason.Dock = DockStyle.Fill;
            this.txtReason.Multiline = true;
            this.txtReason.ScrollBars = ScrollBars.Vertical;
            this.txtReason.Padding = new Padding(8);
            this.txtReason.Font = new System.Drawing.Font("Segoe UI", 9.5F);

            this.pnlButtons.Dock = DockStyle.Fill;
            this.pnlButtons.FlowDirection = FlowDirection.RightToLeft;
            this.pnlButtons.WrapContents = false;
            this.pnlButtons.Padding = new Padding(12, 6, 12, 6);
            this.pnlButtons.Margin = Padding.Empty;
            this.btnOk.Text = "Confirm action"; this.btnOk.Width = 144; this.btnOk.Height = 38;
            this.btnCancel.Text = "Cancel"; this.btnCancel.Width = 100; this.btnCancel.Height = 38;
            this.btnCancel.DialogResult = DialogResult.Cancel;
            this.pnlButtons.Controls.Add(btnCancel); this.pnlButtons.Controls.Add(btnOk);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            txtReason.Margin = new Padding(12, 4, 12, 4);
            layout.Controls.Add(lblMessage, 0, 0); layout.Controls.Add(txtReason, 0, 1); layout.Controls.Add(pnlButtons, 0, 2);
            this.AutoScaleDimensions = new SizeF(96F, 96F);
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.ClientSize = new Size(620, 330);
            this.MinimumSize = new Size(480, 290);
            this.Controls.Add(layout);
            this.Text = "Record a reason";
            this.StartPosition = FormStartPosition.CenterParent;
            this.AcceptButton = btnOk; this.CancelButton = btnCancel;
            this.ShowInTaskbar = false; this.MinimizeBox = false; this.MaximizeBox = false;
            this.pnlButtons.ResumeLayout(false);
            this.ResumeLayout(true);
            this.PerformLayout();
        }
    }
}
