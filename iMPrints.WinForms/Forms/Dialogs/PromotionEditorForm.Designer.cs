using System.Drawing;
using System.Windows.Forms;
namespace iMPrints.WinForms.Forms.Dialogs
{
    partial class PromotionEditorForm
    {
        private System.ComponentModel.IContainer components = null;

        private CampaignContext contextCard;
        private Label lblTitle;
        private TableLayoutPanel table;
        private Label lblCode;
        private TextBox txtCode;
        private Label lblName;
        private TextBox txtName;
        private Label lblType;
        private ComboBox cboDiscountType;
        private Label lblValue;
        private NumericUpDown numValue;
        private Label lblSegment;
        private ComboBox cboSegment;
        private CheckBox chkActive;
        private Label lblFrom;
        private DateTimePicker dtpFrom;
        private Label lblTo;
        private DateTimePicker dtpTo;
        private Label lblProblem;
        private TextBox txtProblem;
        private Label lblSolution;
        private TextBox txtSolution;
        private Label lblReason;
        private TextBox txtReason;
        private Label lblReasonCount;
        private Button btnSuggest;
        private Label lblKpi;
        private ComboBox cboKpi;
        private Label lblEvidence;
        private TextBox txtEvidence;
        private FlowLayoutPanel pnlButtons;
        private Button btnSave;
        private Button btnCancel;
        private Label lblError;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.contextCard = new CampaignContext();
            this.lblTitle = new Label();
            this.table = new TableLayoutPanel();
            this.lblCode = new Label(); this.txtCode = new TextBox();
            this.lblName = new Label(); this.txtName = new TextBox();
            this.lblType = new Label(); this.cboDiscountType = new ComboBox();
            this.lblValue = new Label(); this.numValue = new NumericUpDown();
            this.lblSegment = new Label(); this.cboSegment = new ComboBox();
            this.chkActive = new CheckBox();
            this.lblFrom = new Label(); this.dtpFrom = new DateTimePicker();
            this.lblTo = new Label(); this.dtpTo = new DateTimePicker();
            this.lblProblem = new Label(); this.txtProblem = new TextBox();
            this.lblSolution = new Label(); this.txtSolution = new TextBox();
            this.lblReason = new Label(); this.txtReason = new TextBox();
            this.lblReasonCount = new Label(); this.btnSuggest = new Button();
            this.lblKpi = new Label(); this.cboKpi = new ComboBox();
            this.lblEvidence = new Label(); this.txtEvidence = new TextBox();
            this.pnlButtons = new FlowLayoutPanel();
            this.btnSave = new Button(); this.btnCancel = new Button();
            this.lblError = new Label();
            ((System.ComponentModel.ISupportInitialize)(this.numValue)).BeginInit();
            this.table.SuspendLayout();
            this.pnlButtons.SuspendLayout();
            this.SuspendLayout();

            this.lblTitle.Dock = DockStyle.Top; this.lblTitle.Height = 44;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            this.lblTitle.Padding = new Padding(12, 10, 0, 6);
            this.lblTitle.Text = "Promotion";

            this.table.Dock = DockStyle.Fill;
            this.table.AutoScroll = true;
            this.table.Padding = new Padding(12, 4, 12, 4);
            this.table.ColumnCount = 4;
            this.table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
            this.table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this.table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
            this.table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this.table.RowCount = 9;
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 70F));
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 70F));
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            
            this.lblCode.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.lblCode, 0, 0);
            this.txtCode.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.txtCode, 1, 0);
            this.lblName.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.lblName, 2, 0);
            this.txtName.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.txtName, 3, 0);
            this.lblType.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.lblType, 0, 1);
            this.cboDiscountType.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.cboDiscountType, 1, 1);
            this.lblValue.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.lblValue, 2, 1);
            this.numValue.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.numValue, 3, 1);
            this.lblSegment.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.lblSegment, 0, 2);
            this.cboSegment.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.cboSegment, 1, 2);
            this.lblKpi.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.lblKpi, 2, 2);
            this.cboKpi.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.cboKpi, 3, 2);
            this.chkActive.Visible = false;
            lblProblem.Text = "BI observation";
            txtProblem.ReadOnly = true; txtProblem.Multiline = true; txtProblem.Dock = DockStyle.Fill; txtProblem.ScrollBars = ScrollBars.Vertical;
            table.Controls.Add(lblProblem, 0, 3); table.Controls.Add(txtProblem, 1, 3); table.SetColumnSpan(txtProblem, 3);

            lblSolution.Text = "Proposed offer *";
            txtSolution.Multiline = true; txtSolution.Dock = DockStyle.Fill; txtSolution.ScrollBars = ScrollBars.Vertical;
            table.Controls.Add(lblSolution, 0, 4); table.Controls.Add(txtSolution, 1, 4); table.SetColumnSpan(txtSolution, 3);

            lblReason.Text = "Justification *";
            txtReason.Multiline = true; txtReason.Dock = DockStyle.Fill; txtReason.ScrollBars = ScrollBars.Vertical;
            lblReasonCount.Width = 90; lblReasonCount.TextAlign = ContentAlignment.MiddleRight;
            btnSuggest.Text = "Suggest draft";
            table.Controls.Add(lblReason, 0, 5); table.Controls.Add(txtReason, 1, 5);
            table.SetColumnSpan(txtReason, 3);

            lblKpi.Text = "Trigger KPI *";
            cboKpi.Dock = DockStyle.Fill;
            lblFrom.Text = "Valid from"; dtpFrom.Dock = DockStyle.Fill;
            lblTo.Text = "Valid to"; dtpTo.Dock = DockStyle.Fill;
            this.lblFrom.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.lblFrom, 0, 6);
            this.dtpFrom.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.dtpFrom, 1, 6);
            this.lblTo.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.lblTo, 2, 6);
            this.dtpTo.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.dtpTo, 3, 6);

            lblEvidence.Text = "Evidence summary";
            txtEvidence.Multiline = true; txtEvidence.ReadOnly = true; txtEvidence.Dock = DockStyle.Fill; txtEvidence.ScrollBars = ScrollBars.Vertical;
            table.Controls.Add(lblEvidence, 0, 7); table.Controls.Add(txtEvidence, 1, 7); table.SetColumnSpan(txtEvidence, 3);

            this.btnSuggest.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.btnSuggest, 0, 8);
            this.lblReasonCount.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.lblReasonCount, 1, 8);
            this.lblError.Dock = DockStyle.Bottom;
            this.lblError.Height = 40;
            this.lblError.Padding = new Padding(16, 0, 16, 0);
            this.lblError.TextAlign = ContentAlignment.MiddleLeft;
            this.lblError.ForeColor = System.Drawing.Color.Firebrick;

            this.pnlButtons.Dock = DockStyle.Bottom; this.pnlButtons.Height = 54;
            this.btnSave.Text = "Save"; this.btnSave.Width = 170; this.btnSave.Height = 32;

            this.btnCancel.Text = "Cancel"; this.btnCancel.Width = 100; this.btnCancel.Height = 32;

            this.pnlButtons.FlowDirection = FlowDirection.RightToLeft;
            this.pnlButtons.WrapContents = false;
            this.pnlButtons.Padding = new Padding(8, 4, 8, 4);
            this.pnlButtons.Controls.Add(btnCancel);
            this.pnlButtons.Controls.Add(btnSave);

            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(1200, 750);
            this.Controls.Add(this.table);
            this.contextCard.Dock = DockStyle.Right;
            this.contextCard.Width = 380;
            this.Controls.Add(this.contextCard);
            this.Controls.Add(this.lblError); this.Controls.Add(pnlButtons); this.Controls.Add(lblTitle); this.table.BringToFront();
            this.MinimumSize = new System.Drawing.Size(700, 540);
            this.Text = "Promotion Editor";
            this.StartPosition = FormStartPosition.CenterParent;
            ((System.ComponentModel.ISupportInitialize)(this.numValue)).EndInit();
            this.AcceptButton = btnSave; this.CancelButton = btnCancel;
            this.table.ResumeLayout(false); this.table.PerformLayout();
            this.pnlButtons.ResumeLayout(false);
            this.ResumeLayout(false);
        }


    }
}
