using System.Drawing;
using System.Windows.Forms;
namespace iMPrints.WinForms.Forms.Dialogs
{
    partial class RetentionEditorForm
    {
        private System.ComponentModel.IContainer components = null;

        private CampaignContext contextCard;
        private Label lblTitle;
        private Label lblFrom, lblTo;
        private DateTimePicker dtpFrom, dtpTo;
        private TableLayoutPanel table;
        private Label lblCustomer;
        private ComboBox cboCustomer;
        private Label lblPromotion;
        private ComboBox cboPromotion;
        private Label lblActionType;
        private ComboBox cboActionType;
        private Label lblChannel;
        private ComboBox cboChannel;
        private Label lblTriggerType;
        private ComboBox cboTriggerType;
        private Label lblKpi;
        private TextBox txtTriggerKpiCode;
        private Label lblProblem;
        private TextBox txtProblem;
        private Label lblSolution;
        private TextBox txtSolution;
        private Label lblReason;
        private TextBox txtReason;
        private Label lblReasonCount;
        private Button btnSuggest;
        private Label lblOutcome;
        private TextBox txtExpectedOutcome;
        private Label lblEvidence;
        private TextBox txtEvidence;
        private FlowLayoutPanel pnlButtons;
        private Button btnSave;
        private Button btnCancel;
        private Label lblError;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.contextCard = new CampaignContext();
            this.lblTitle = new Label();
            this.lblFrom = new Label(); this.lblTo = new Label();
            this.dtpFrom = new DateTimePicker(); this.dtpTo = new DateTimePicker();
            this.table = new TableLayoutPanel();
            this.lblCustomer = new Label();
            this.cboCustomer = new ComboBox();
            this.lblPromotion = new Label();
            this.cboPromotion = new ComboBox();
            this.lblActionType = new Label();
            this.cboActionType = new ComboBox();
            this.lblChannel = new Label();
            this.cboChannel = new ComboBox();
            this.lblTriggerType = new Label();
            this.cboTriggerType = new ComboBox();
            this.lblKpi = new Label();
            this.txtTriggerKpiCode = new TextBox();
            this.lblProblem = new Label();
            this.txtProblem = new TextBox();
            this.lblSolution = new Label();
            this.txtSolution = new TextBox();
            this.lblReason = new Label();
            this.txtReason = new TextBox();
            this.lblReasonCount = new Label();
            this.btnSuggest = new Button();
            this.lblOutcome = new Label();
            this.txtExpectedOutcome = new TextBox();
            this.lblEvidence = new Label();
            this.txtEvidence = new TextBox();
            this.pnlButtons = new FlowLayoutPanel();
            this.btnSave = new Button();
            this.btnCancel = new Button();
            this.lblError = new Label();
            this.table.SuspendLayout();
            this.pnlButtons.SuspendLayout();
            this.SuspendLayout();

            // lblTitle
            this.lblTitle.Dock = DockStyle.Top; this.lblTitle.Height = 44;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            this.lblTitle.Padding = new Padding(12, 10, 0, 6);
            this.lblTitle.Text = "Retention Action";

            // table
            this.table.Dock = DockStyle.Fill;
            this.table.AutoScroll = true;
            this.table.Padding = new Padding(12, 4, 12, 4);
            this.table.ColumnCount = 4;
            this.table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
            this.table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this.table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
            this.table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            this.table.RowCount = 10;
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 70F));
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 70F));
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this.table.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            
            this.lblCustomer.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.lblCustomer, 0, 0);
            this.cboCustomer.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.cboCustomer, 1, 0);
            this.lblPromotion.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.lblPromotion, 2, 0);
            this.cboPromotion.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.cboPromotion, 3, 0);
            this.lblActionType.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.lblActionType, 0, 1);
            this.cboActionType.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.cboActionType, 1, 1);
            this.lblChannel.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.lblChannel, 2, 1);
            this.cboChannel.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.cboChannel, 3, 1);
            this.lblTriggerType.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.lblTriggerType, 0, 8);
            this.cboTriggerType.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.cboTriggerType, 1, 8);
            this.lblKpi.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.lblKpi, 2, 8);
            this.txtTriggerKpiCode.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.txtTriggerKpiCode, 3, 8);
            lblProblem.Text = "BI observation";
            txtProblem.ReadOnly = true; txtProblem.Multiline = true; txtProblem.ScrollBars = ScrollBars.Vertical; txtProblem.Dock = DockStyle.Fill;
            this.table.Controls.Add(lblProblem, 0, 2); this.table.Controls.Add(txtProblem, 1, 2);
            this.table.SetColumnSpan(txtProblem, 3);

            lblSolution.Text = "Proposed action *";
            txtSolution.Multiline = true; txtSolution.ScrollBars = ScrollBars.Vertical; txtSolution.Dock = DockStyle.Fill;
            this.table.Controls.Add(lblSolution, 0, 3); this.table.Controls.Add(txtSolution, 1, 3);
            this.table.SetColumnSpan(txtSolution, 3);

            lblReason.Text = "Justification *";
            txtReason.Multiline = true; txtReason.ScrollBars = ScrollBars.Vertical; txtReason.Dock = DockStyle.Fill;
            lblReasonCount.Dock = DockStyle.Right; lblReasonCount.Width = 90; lblReasonCount.TextAlign = ContentAlignment.MiddleRight;
            this.table.Controls.Add(lblReason, 0, 4);
            this.table.Controls.Add(txtReason, 1, 4);
            this.table.SetColumnSpan(txtReason, 3);
            btnSuggest.Text = "Suggest draft"; btnSuggest.Dock = DockStyle.Fill;


            lblOutcome.Text = "Expected outcome";
            txtExpectedOutcome.Dock = DockStyle.Fill;
            this.table.Controls.Add(lblOutcome, 0, 5); this.table.Controls.Add(txtExpectedOutcome, 1, 5);
            this.table.SetColumnSpan(txtExpectedOutcome, 3);

            lblEvidence.Text = "Evidence summary";
            txtEvidence.Multiline = true; txtEvidence.ScrollBars = ScrollBars.Vertical;
            txtEvidence.ReadOnly = true; txtEvidence.Dock = DockStyle.Fill;
            this.table.Controls.Add(lblEvidence, 0, 6); this.table.Controls.Add(txtEvidence, 1, 6);
            this.table.SetColumnSpan(txtEvidence, 3);

            lblTriggerType.Text = "Trigger type";
            cboTriggerType.Dock = DockStyle.Fill;
            lblKpi.Text = "Trigger KPI code";
            txtTriggerKpiCode.Dock = DockStyle.Fill;
            lblFrom.Text = "Start date"; lblTo.Text = "End date"; this.lblFrom.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.lblFrom, 0, 7);
            this.dtpFrom.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.dtpFrom, 1, 7);
            this.lblTo.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.lblTo, 2, 7);
            this.dtpTo.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.dtpTo, 3, 7);

            this.btnSuggest.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.btnSuggest, 0, 9);
            this.lblReasonCount.Dock = DockStyle.Fill;
            this.table.Controls.Add(this.lblReasonCount, 1, 9);
            this.lblError.Dock = DockStyle.Bottom;
            this.lblError.Height = 40;
            this.lblError.Padding = new Padding(16, 0, 16, 0);
            this.lblError.TextAlign = ContentAlignment.MiddleLeft;
            this.lblError.ForeColor = System.Drawing.Color.Firebrick;

            // pnlButtons
            this.pnlButtons.Dock = DockStyle.Bottom;
            this.pnlButtons.Height = 54;
            this.btnSave.Text = "Save"; this.btnSave.Width = 170; this.btnSave.Height = 32;

            this.btnCancel.Text = "Cancel"; this.btnCancel.Width = 100; this.btnCancel.Height = 32;

            this.pnlButtons.FlowDirection = FlowDirection.RightToLeft;
            this.pnlButtons.WrapContents = false;
            this.pnlButtons.Padding = new Padding(8, 4, 8, 4);
            this.pnlButtons.Controls.Add(btnCancel);
            this.pnlButtons.Controls.Add(btnSave);



            // RetentionEditorForm
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(1200, 750);
            this.Controls.Add(this.table);
            this.contextCard.Dock = DockStyle.Right;
            this.contextCard.Width = 380;
            this.Controls.Add(this.contextCard);
            this.Controls.Add(this.lblError);
            this.Controls.Add(this.pnlButtons);
            this.Controls.Add(this.lblTitle); this.table.BringToFront();
            this.MinimumSize = new System.Drawing.Size(700, 540);
            this.Text = "Retention Action Editor";
            this.StartPosition = FormStartPosition.CenterParent;
            this.AcceptButton = btnSave; this.CancelButton = btnCancel;
            this.table.ResumeLayout(false);
            this.table.PerformLayout();
            this.pnlButtons.ResumeLayout(false);
            this.ResumeLayout(false);
        }


    }
}
