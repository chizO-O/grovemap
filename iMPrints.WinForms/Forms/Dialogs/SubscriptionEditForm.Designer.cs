using System.Drawing;
using System.Windows.Forms;
namespace iMPrints.WinForms.Forms.Dialogs
{
    partial class SubscriptionEditForm
    {
        private System.ComponentModel.IContainer components = null;
        private Label lblTitle;
        private TableLayoutPanel table;
        private Label lblTier; private ComboBox cboTier;
        private Label lblStatus; private ComboBox cboStatus;
        private Label lblSeats; private NumericUpDown numSeats;
        private Label lblFee; private NumericUpDown numFee;
        private Label lblEnd; private DateTimePicker dtpEnd;
        private Label lblError;
        private FlowLayoutPanel pnlButtons;
        private Button btnSave; private Button btnCancel;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.lblTitle = new Label();
            this.table = new TableLayoutPanel();
            this.lblTier = new Label(); this.cboTier = new ComboBox();
            this.lblStatus = new Label(); this.cboStatus = new ComboBox();
            this.lblSeats = new Label(); this.numSeats = new NumericUpDown();
            this.lblFee = new Label(); this.numFee = new NumericUpDown();
            this.lblEnd = new Label(); this.dtpEnd = new DateTimePicker();
            this.lblError = new Label();
            this.pnlButtons = new FlowLayoutPanel();
            this.btnSave = new Button(); this.btnCancel = new Button();
            ((System.ComponentModel.ISupportInitialize)(this.numSeats)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numFee)).BeginInit();
            this.table.SuspendLayout();
            this.pnlButtons.SuspendLayout();
            this.SuspendLayout();

            this.lblTitle.Dock = DockStyle.Fill;
            this.lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            this.lblTitle.Margin = Padding.Empty;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            this.lblTitle.Padding = new Padding(12, 10, 0, 6);

            this.table.Dock = DockStyle.Fill;
            this.table.Padding = new Padding(12, 6, 12, 6);
            this.table.ColumnCount = 2;
            this.table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
            this.table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this.table.RowCount = 5;
            for (int i = 0; i < 5; i++) this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));

            Add(0, lblTier, cboTier); Add(1, lblStatus, cboStatus);
            Add(2, lblSeats, numSeats); Add(3, lblFee, numFee); Add(4, lblEnd, dtpEnd);
            lblError.Dock = DockStyle.Fill;
            lblError.ForeColor = Color.Firebrick; lblError.Padding = new Padding(12, 0, 12, 0);
            lblError.TextAlign = ContentAlignment.MiddleLeft; lblError.Margin = Padding.Empty;

            this.pnlButtons.Dock = DockStyle.Fill;
            this.pnlButtons.FlowDirection = FlowDirection.RightToLeft;
            this.pnlButtons.WrapContents = false;
            this.pnlButtons.Padding = new Padding(12, 6, 12, 6); this.pnlButtons.Margin = Padding.Empty;
            this.btnSave.Text = "Save changes"; this.btnSave.Width = 140; this.btnSave.Height = 38;
            this.btnCancel.Text = "Cancel"; this.btnCancel.Width = 100; this.btnCancel.Height = 38;
            this.btnCancel.DialogResult = DialogResult.Cancel;
            this.pnlButtons.Controls.Add(btnCancel); this.pnlButtons.Controls.Add(btnSave);
            
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            var body = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Margin = Padding.Empty };
            table.Dock = DockStyle.Top; table.AutoSize = true; table.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            body.Controls.Add(table);
            layout.Controls.Add(lblTitle, 0, 0); layout.Controls.Add(body, 0, 1);
            layout.Controls.Add(lblError, 0, 2); layout.Controls.Add(pnlButtons, 0, 3);
            this.AutoScaleDimensions = new SizeF(96F, 96F);
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.ClientSize = new Size(620, 410);
            this.MinimumSize = new Size(490, 390);
            this.Controls.Add(layout);
            this.Text = "Edit Subscription";
            this.StartPosition = FormStartPosition.CenterParent;
            this.AcceptButton = btnSave; this.CancelButton = btnCancel;
            this.ShowInTaskbar = false; this.MinimizeBox = false; this.MaximizeBox = false;
            ((System.ComponentModel.ISupportInitialize)(this.numSeats)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numFee)).EndInit();
            this.table.ResumeLayout(false); this.table.PerformLayout();
            this.pnlButtons.ResumeLayout(false);
            this.ResumeLayout(true);
        }

        private void Add(int row, Label label, Control control)
        {
            label.Dock = DockStyle.Fill; label.TextAlign = ContentAlignment.MiddleLeft;
            control.Dock = DockStyle.Fill;
            table.Controls.Add(label, 0, row);
            table.Controls.Add(control, 1, row);
        }
    }
}
