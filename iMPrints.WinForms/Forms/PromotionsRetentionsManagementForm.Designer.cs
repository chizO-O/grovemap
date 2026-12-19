using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace iMPrints.WinForms.Forms
{
    partial class PromotionsRetentionsManagementForm
    {
        private System.ComponentModel.IContainer components = null;

        private TabControl tabs;
        private TabPage tabRetentions;
        private TabPage tabPromotions;

        // retention toolbar
        private Panel pnlRetTop;
        private TextBox txtRetSearch;
        private ComboBox cboRetStatus;
        private Button btnRetAdd;
        private Button btnRetEdit;
        private Button btnRetSend;
        private Button btnRetApprove;
        private Button btnRetConvert;
        private Button btnRetClose;
        private Button btnRetEvidence;
        private Button btnPromEvidence;
        private Button btnRetDelete;
        private Button btnRetRefresh;
        private Label lblImpact;
        private Chart chartImpact;

        private DataGridView dgvRetention;

        // promotion toolbar
        private Panel pnlPromTop;
        private TextBox txtPromSearch;
        private Button btnPromAdd;
        private Button btnPromEdit;
        private Button btnPromDelete;
        private Button btnPromRefresh;
        private DataGridView dgvPromotions;

        private Label lblStatus;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.tabs = new System.Windows.Forms.TabControl();
            this.tabRetentions = new System.Windows.Forms.TabPage();
            this.dgvRetention = new System.Windows.Forms.DataGridView();
            this.pnlRetTop = new System.Windows.Forms.Panel();
            this.txtRetSearch = new System.Windows.Forms.TextBox();
            this.cboRetStatus = new System.Windows.Forms.ComboBox();
            this.btnRetAdd = new System.Windows.Forms.Button();
            this.btnRetEdit = new System.Windows.Forms.Button();
            this.btnRetApprove = new System.Windows.Forms.Button();
            this.btnRetSend = new System.Windows.Forms.Button();
            this.btnRetConvert = new System.Windows.Forms.Button();
            this.btnRetClose = new System.Windows.Forms.Button();
            this.btnRetEvidence = new System.Windows.Forms.Button();
            this.btnRetDelete = new System.Windows.Forms.Button();
            this.btnRetRefresh = new System.Windows.Forms.Button();
            this.lblImpact = new System.Windows.Forms.Label();
            this.chartImpact = new System.Windows.Forms.DataVisualization.Charting.Chart();
            this.tabPromotions = new System.Windows.Forms.TabPage();
            this.dgvPromotions = new System.Windows.Forms.DataGridView();
            this.pnlPromTop = new System.Windows.Forms.Panel();
            this.txtPromSearch = new System.Windows.Forms.TextBox();
            this.btnPromAdd = new System.Windows.Forms.Button();
            this.btnPromEdit = new System.Windows.Forms.Button();
            this.btnPromDelete = new System.Windows.Forms.Button();
            this.btnPromRefresh = new System.Windows.Forms.Button();
            this.btnPromEvidence = new System.Windows.Forms.Button();
            this.lblStatus = new System.Windows.Forms.Label();
            this.tabs.SuspendLayout();
            this.tabRetentions.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvRetention)).BeginInit();
            this.pnlRetTop.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.chartImpact)).BeginInit();
            this.tabPromotions.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPromotions)).BeginInit();
            this.pnlPromTop.SuspendLayout();
            this.SuspendLayout();
            // 
            // tabs
            // 
            this.tabs.Controls.Add(this.tabRetentions);
            this.tabs.Controls.Add(this.tabPromotions);
            this.tabs.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabs.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.tabs.Location = new System.Drawing.Point(0, 0);
            this.tabs.Name = "tabs";
            this.tabs.SelectedIndex = 0;
            this.tabs.Size = new System.Drawing.Size(1100, 654);
            this.tabs.TabIndex = 0;
            // 
            // tabRetentions
            // 
            this.tabRetentions.Controls.Add(this.dgvRetention);
            this.tabRetentions.Controls.Add(this.pnlRetTop);
            this.tabRetentions.Location = new System.Drawing.Point(4, 26);
            this.tabRetentions.Name = "tabRetentions";
            this.tabRetentions.Size = new System.Drawing.Size(1092, 624);
            this.tabRetentions.TabIndex = 0;
            this.tabRetentions.Text = "Retention Actions";
            // 
            // dgvRetention
            // 
            this.dgvRetention.AutoGenerateColumns = false;
            this.dgvRetention.AllowUserToAddRows = false;
            this.dgvRetention.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvRetention.Location = new System.Drawing.Point(0, 122);
            this.dgvRetention.Name = "dgvRetention";
            this.dgvRetention.ReadOnly = true;
            this.dgvRetention.RowHeadersVisible = false;
            this.dgvRetention.Size = new System.Drawing.Size(1092, 502);
            this.dgvRetention.TabIndex = 0;
            this.dgvRetention.SelectionChanged += new System.EventHandler(this.dgvRetention_SelectionChanged);
            this.dgvRetention.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvRetention_CellDoubleClick);
            // 
            // pnlRetTop
            // 
            this.pnlRetTop.Controls.Add(this.txtRetSearch);
            this.pnlRetTop.Controls.Add(this.cboRetStatus);
            this.pnlRetTop.Controls.Add(this.btnRetAdd);
            this.pnlRetTop.Controls.Add(this.btnRetEdit);
            this.pnlRetTop.Controls.Add(this.btnRetApprove);
            this.pnlRetTop.Controls.Add(this.btnRetSend);
            this.pnlRetTop.Controls.Add(this.btnRetConvert);
            this.pnlRetTop.Controls.Add(this.btnRetClose);
            this.pnlRetTop.Controls.Add(this.btnRetEvidence);
            this.pnlRetTop.Controls.Add(this.btnRetDelete);
            this.pnlRetTop.Controls.Add(this.btnRetRefresh);
            this.pnlRetTop.Controls.Add(this.lblImpact);
            this.pnlRetTop.Controls.Add(this.chartImpact);
            this.pnlRetTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlRetTop.Location = new System.Drawing.Point(0, 0);
            this.pnlRetTop.Name = "pnlRetTop";
            this.pnlRetTop.Size = new System.Drawing.Size(1092, 122);
            this.pnlRetTop.TabIndex = 2;
            // 
            // txtRetSearch
            // 
            this.txtRetSearch.Location = new System.Drawing.Point(12, 12);
            this.txtRetSearch.Name = "txtRetSearch";
            this.txtRetSearch.Size = new System.Drawing.Size(220, 24);
            this.txtRetSearch.TabIndex = 0;
            this.txtRetSearch.TextChanged += new System.EventHandler(this.txtRetSearch_TextChanged);
            // 
            // cboRetStatus
            // 
            this.cboRetStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboRetStatus.Location = new System.Drawing.Point(242, 12);
            this.cboRetStatus.Name = "cboRetStatus";
            this.cboRetStatus.Size = new System.Drawing.Size(140, 25);
            this.cboRetStatus.TabIndex = 1;
            this.cboRetStatus.SelectedIndexChanged += new System.EventHandler(this.cboRetStatus_SelectedIndexChanged);
            // 
            // btnRetAdd
            // 
            this.btnRetAdd.Location = new System.Drawing.Point(396, 10);
            this.btnRetAdd.Name = "btnRetAdd";
            this.btnRetAdd.Size = new System.Drawing.Size(86, 23);
            this.btnRetAdd.TabIndex = 2;
            this.btnRetAdd.Text = "Add";
            this.btnRetAdd.Click += new System.EventHandler(this.btnRetAdd_Click);
            // 
            // btnRetEdit
            // 
            this.btnRetEdit.Location = new System.Drawing.Point(486, 10);
            this.btnRetEdit.Name = "btnRetEdit";
            this.btnRetEdit.Size = new System.Drawing.Size(86, 23);
            this.btnRetEdit.TabIndex = 3;
            this.btnRetEdit.Text = "Edit";
            this.btnRetEdit.Visible = false;
            this.btnRetEdit.Click += new System.EventHandler(this.btnRetEdit_Click);
            // 
            // btnRetApprove
            // 
            this.btnRetApprove.Location = new System.Drawing.Point(12, 82);
            this.btnRetApprove.Name = "btnRetApprove";
            this.btnRetApprove.Size = new System.Drawing.Size(100, 23);
            this.btnRetApprove.TabIndex = 4;
            this.btnRetApprove.Text = "Approve";
            this.btnRetApprove.Click += new System.EventHandler(this.btnRetApprove_Click);
            // 
            // btnRetSend
            // 
            this.btnRetSend.Location = new System.Drawing.Point(118, 82);
            this.btnRetSend.Name = "btnRetSend";
            this.btnRetSend.Size = new System.Drawing.Size(100, 23);
            this.btnRetSend.TabIndex = 5;
            this.btnRetSend.Text = "Send";
            this.btnRetSend.Click += new System.EventHandler(this.btnRetSend_Click);
            // 
            // btnRetConvert
            // 
            this.btnRetConvert.Location = new System.Drawing.Point(224, 82);
            this.btnRetConvert.Name = "btnRetConvert";
            this.btnRetConvert.Size = new System.Drawing.Size(130, 23);
            this.btnRetConvert.TabIndex = 6;
            this.btnRetConvert.Text = "Mark Converted";
            this.btnRetConvert.Click += new System.EventHandler(this.btnRetConvert_Click);
            // 
            // btnRetClose
            // 
            this.btnRetClose.Location = new System.Drawing.Point(360, 82);
            this.btnRetClose.Name = "btnRetClose";
            this.btnRetClose.Size = new System.Drawing.Size(100, 23);
            this.btnRetClose.TabIndex = 7;
            this.btnRetClose.Text = "Close";
            this.btnRetClose.Click += new System.EventHandler(this.btnRetClose_Click);
            // 
            // btnRetEvidence
            // 
            this.btnRetEvidence.Location = new System.Drawing.Point(476, 82);
            this.btnRetEvidence.Name = "btnRetEvidence";
            this.btnRetEvidence.Size = new System.Drawing.Size(188, 28);
            this.btnRetEvidence.TabIndex = 8;
            this.btnRetEvidence.Text = "View evidence & details";
            this.btnRetEvidence.UseMnemonic = false;
            this.btnRetEvidence.Click += new System.EventHandler(this.btnRetEvidence_Click);
            // 
            // btnRetDelete
            // 
            this.btnRetDelete.Location = new System.Drawing.Point(486, 10);
            this.btnRetDelete.Name = "btnRetDelete";
            this.btnRetDelete.Size = new System.Drawing.Size(86, 23);
            this.btnRetDelete.TabIndex = 9;
            this.btnRetDelete.Text = "Delete";
            this.btnRetDelete.Click += new System.EventHandler(this.btnRetDelete_Click);
            // 
            // btnRetRefresh
            // 
            this.btnRetRefresh.Location = new System.Drawing.Point(576, 10);
            this.btnRetRefresh.Name = "btnRetRefresh";
            this.btnRetRefresh.Size = new System.Drawing.Size(86, 23);
            this.btnRetRefresh.TabIndex = 10;
            this.btnRetRefresh.Text = "Refresh";
            this.btnRetRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            // 
            // lblImpact
            // 
            this.lblImpact.Location = new System.Drawing.Point(12, 44);
            this.lblImpact.Name = "lblImpact";
            this.lblImpact.Size = new System.Drawing.Size(460, 26);
            this.lblImpact.TabIndex = 11;
            this.lblImpact.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // chartImpact
            // 
            this.chartImpact.Location = new System.Drawing.Point(560, 38);
            this.chartImpact.Name = "chartImpact";
            this.chartImpact.Size = new System.Drawing.Size(282, 38);
            this.chartImpact.TabIndex = 12;
            // 
            // tabPromotions
            // 
            this.tabPromotions.Controls.Add(this.dgvPromotions);
            this.tabPromotions.Controls.Add(this.pnlPromTop);
            this.tabPromotions.Location = new System.Drawing.Point(4, 26);
            this.tabPromotions.Name = "tabPromotions";
            this.tabPromotions.Size = new System.Drawing.Size(1092, 624);
            this.tabPromotions.TabIndex = 1;
            this.tabPromotions.Text = "Promotions";
            // 
            // dgvPromotions
            // 
            this.dgvPromotions.AutoGenerateColumns = false;
            this.dgvPromotions.AllowUserToAddRows = false;
            this.dgvPromotions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvPromotions.Location = new System.Drawing.Point(0, 52);
            this.dgvPromotions.Name = "dgvPromotions";
            this.dgvPromotions.ReadOnly = true;
            this.dgvPromotions.RowHeadersVisible = false;
            this.dgvPromotions.Size = new System.Drawing.Size(1092, 572);
            this.dgvPromotions.TabIndex = 0;
            this.dgvPromotions.SelectionChanged += new System.EventHandler(this.dgvPromotions_SelectionChanged);
            this.dgvPromotions.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvPromotions_CellDoubleClick);
            // 
            // pnlPromTop
            // 
            this.pnlPromTop.Controls.Add(this.txtPromSearch);
            this.pnlPromTop.Controls.Add(this.btnPromAdd);
            this.pnlPromTop.Controls.Add(this.btnPromEdit);
            this.pnlPromTop.Controls.Add(this.btnPromDelete);
            this.pnlPromTop.Controls.Add(this.btnPromRefresh);
            this.pnlPromTop.Controls.Add(this.btnPromEvidence);
            this.pnlPromTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlPromTop.Location = new System.Drawing.Point(0, 0);
            this.pnlPromTop.Name = "pnlPromTop";
            this.pnlPromTop.Size = new System.Drawing.Size(1092, 52);
            this.pnlPromTop.TabIndex = 2;
            // 
            // txtPromSearch
            // 
            this.txtPromSearch.Location = new System.Drawing.Point(12, 12);
            this.txtPromSearch.Name = "txtPromSearch";
            this.txtPromSearch.Size = new System.Drawing.Size(240, 24);
            this.txtPromSearch.TabIndex = 0;
            this.txtPromSearch.TextChanged += new System.EventHandler(this.txtPromSearch_TextChanged);
            // 
            // btnPromAdd
            // 
            this.btnPromAdd.Location = new System.Drawing.Point(266, 10);
            this.btnPromAdd.Name = "btnPromAdd";
            this.btnPromAdd.Size = new System.Drawing.Size(86, 23);
            this.btnPromAdd.TabIndex = 1;
            this.btnPromAdd.Text = "Add";
            this.btnPromAdd.Click += new System.EventHandler(this.btnPromAdd_Click);
            // 
            // btnPromEdit
            // 
            this.btnPromEdit.Location = new System.Drawing.Point(356, 10);
            this.btnPromEdit.Name = "btnPromEdit";
            this.btnPromEdit.Size = new System.Drawing.Size(86, 23);
            this.btnPromEdit.TabIndex = 2;
            this.btnPromEdit.Text = "Edit";
            this.btnPromEdit.Click += new System.EventHandler(this.btnPromEdit_Click);
            // 
            // btnPromDelete
            // 
            this.btnPromDelete.Location = new System.Drawing.Point(446, 10);
            this.btnPromDelete.Name = "btnPromDelete";
            this.btnPromDelete.Size = new System.Drawing.Size(86, 23);
            this.btnPromDelete.TabIndex = 3;
            this.btnPromDelete.Text = "Delete";
            this.btnPromDelete.Click += new System.EventHandler(this.btnPromDelete_Click);
            // 
            // btnPromRefresh
            // 
            this.btnPromRefresh.Location = new System.Drawing.Point(536, 10);
            this.btnPromRefresh.Name = "btnPromRefresh";
            this.btnPromRefresh.Size = new System.Drawing.Size(86, 23);
            this.btnPromRefresh.TabIndex = 4;
            this.btnPromRefresh.Text = "Refresh";
            this.btnPromRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            // 
            // btnPromEvidence
            // 
            this.btnPromEvidence.Location = new System.Drawing.Point(628, 10);
            this.btnPromEvidence.Name = "btnPromEvidence";
            this.btnPromEvidence.Size = new System.Drawing.Size(188, 28);
            this.btnPromEvidence.TabIndex = 5;
            this.btnPromEvidence.Text = "View evidence & details";
            this.btnPromEvidence.UseMnemonic = false;
            this.btnPromEvidence.Click += new System.EventHandler(this.btnPromEvidence_Click);
            // 
            // lblStatus
            // 
            this.lblStatus.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lblStatus.Location = new System.Drawing.Point(0, 654);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Padding = new System.Windows.Forms.Padding(8, 4, 0, 0);
            this.lblStatus.Size = new System.Drawing.Size(1100, 26);
            this.lblStatus.TabIndex = 1;
            // 
            // PromotionsRetentionsManagementForm
            // 
            this.ClientSize = new System.Drawing.Size(1100, 680);
            this.Controls.Add(this.tabs);
            this.Controls.Add(this.lblStatus);
            this.Name = "PromotionsRetentionsManagementForm";
            this.Load += new System.EventHandler(this.PromotionsRetentionsManagementForm_Load);
            this.tabs.ResumeLayout(false);
            this.tabRetentions.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvRetention)).EndInit();
            this.pnlRetTop.ResumeLayout(false);
            this.pnlRetTop.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.chartImpact)).EndInit();
            this.tabPromotions.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvPromotions)).EndInit();
            this.pnlPromTop.ResumeLayout(false);
            this.pnlPromTop.PerformLayout();
            this.ResumeLayout(false);

        }
    }
}
