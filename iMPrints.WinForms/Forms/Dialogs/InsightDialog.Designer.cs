using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace iMPrints.WinForms.Forms.Dialogs
{
    partial class InsightDialog
    {
        private System.ComponentModel.IContainer components = null;

        // status / header
        private Panel pnlStatus;
        private Label lblLoading;
        private Button btnRetry;
        private Label lblContext;
        private Label lblReconcile;

        private TabControl tabs;
        private TabPage tabAnalysis;
        private TabPage tabReport;
        private TabPage tabHow;
        private TabPage tabAction;

        // analysis tab
        private Label lblAnalysisHead;
        private TextBox txtAnalysis;
        private Label lblImplicationHead;
        private TextBox txtImplication;
        private Label lblActionHead;
        private TextBox txtAction;

        // data report tab
        private Panel pnlReportTop;
        private Panel pnlToggle;
        private Button btnViewTable;
        private Button btnViewGraph;
        private Button btnExportPdf;
        private Label lblTotals;
        private DataGridView dgvReport;
        private Chart chartSupport;

        // how it was computed tab
        private TextBox txtHow;

        // action tab
        private Label lblCustomer;
        private Button btnCreateRetention;
        private Button btnCreatePromotion;
        private Button btnPrint;
        private Label lblActionNote;

        private Button btnClose;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.pnlStatus = new Panel();
            this.lblLoading = new Label();
            this.btnRetry = new Button();
            this.lblContext = new Label();
            this.lblReconcile = new Label();
            this.tabs = new TabControl();
            this.tabAnalysis = new TabPage();
            this.lblAnalysisHead = new Label();
            this.txtAnalysis = new TextBox();
            this.lblImplicationHead = new Label();
            this.txtImplication = new TextBox();
            this.lblActionHead = new Label();
            this.txtAction = new TextBox();
            this.tabReport = new TabPage();
            this.pnlReportTop = new Panel();
            this.pnlToggle = new Panel();
            this.btnViewTable = new Button();
            this.btnViewGraph = new Button();
            this.btnExportPdf = new Button();
            this.lblTotals = new Label();
            this.dgvReport = new DataGridView();
            this.chartSupport = new Chart();
            this.tabHow = new TabPage();
            this.txtHow = new TextBox();
            this.tabAction = new TabPage();
            this.lblCustomer = new Label();
            this.btnCreateRetention = new Button();
            this.btnCreatePromotion = new Button();
            this.btnPrint = new Button();
            this.lblActionNote = new Label();
            this.btnClose = new Button();

            this.pnlStatus.SuspendLayout();
            this.tabs.SuspendLayout();
            this.tabAnalysis.SuspendLayout();
            this.tabReport.SuspendLayout();
            this.pnlReportTop.SuspendLayout();
            this.pnlToggle.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvReport)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.chartSupport)).BeginInit();
            this.tabHow.SuspendLayout();
            this.tabAction.SuspendLayout();
            this.SuspendLayout();

            // pnlStatus: loading text, or the error message with a Retry button
            this.pnlStatus.Controls.Add(this.lblLoading);
            this.pnlStatus.Controls.Add(this.btnRetry);
            this.pnlStatus.Dock = DockStyle.Top;
            this.pnlStatus.Height = 34;
            this.pnlStatus.Visible = false;
            this.pnlStatus.Name = "pnlStatus";
            this.lblLoading.Dock = DockStyle.Fill;
            this.lblLoading.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblLoading.Name = "lblLoading";
            this.lblLoading.Text = "Loading evidence from the API…";
            this.lblLoading.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.btnRetry.Dock = DockStyle.Right;
            this.btnRetry.Name = "btnRetry";
            this.btnRetry.Text = "Retry";
            this.btnRetry.Width = 100;
            this.btnRetry.Visible = false;
            this.btnRetry.Click += new System.EventHandler(this.btnRetry_Click);

            // lblContext: what was clicked, and for which period
            this.lblContext.Dock = DockStyle.Top;
            this.lblContext.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.lblContext.Height = 34;
            this.lblContext.Name = "lblContext";
            this.lblContext.Padding = new Padding(10, 8, 0, 0);

            // lblReconcile: shows whether the report total matches the clicked value
            this.lblReconcile.Dock = DockStyle.Top;
            this.lblReconcile.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblReconcile.Height = 34;
            this.lblReconcile.Name = "lblReconcile";
            this.lblReconcile.Padding = new Padding(10, 8, 0, 0);
            this.lblReconcile.Visible = false;

            // tabs
            this.tabs.Dock = DockStyle.Fill;
            this.tabs.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.tabs.Name = "tabs";
            this.tabs.TabPages.Add(this.tabAnalysis);
            this.tabs.TabPages.Add(this.tabReport);
            this.tabs.TabPages.Add(this.tabHow);
            this.tabs.TabPages.Add(this.tabAction);

            // tabAnalysis
            this.tabAnalysis.Controls.Add(this.txtAction);
            this.tabAnalysis.Controls.Add(this.lblActionHead);
            this.tabAnalysis.Controls.Add(this.txtImplication);
            this.tabAnalysis.Controls.Add(this.lblImplicationHead);
            this.tabAnalysis.Controls.Add(this.txtAnalysis);
            this.tabAnalysis.Controls.Add(this.lblAnalysisHead);
            this.tabAnalysis.Name = "tabAnalysis";
            this.tabAnalysis.Text = "Analysis";
            this.lblAnalysisHead.Dock = DockStyle.Top;
            this.lblAnalysisHead.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblAnalysisHead.Height = 26;
            this.lblAnalysisHead.Name = "lblAnalysisHead";
            this.lblAnalysisHead.Padding = new Padding(8, 6, 0, 2);
            this.lblAnalysisHead.Text = "What the number means";
            this.txtAnalysis.Dock = DockStyle.Top;
            this.txtAnalysis.Height = 130;
            this.txtAnalysis.Multiline = true;
            this.txtAnalysis.Name = "txtAnalysis";
            this.txtAnalysis.ReadOnly = true;
            this.txtAnalysis.ScrollBars = ScrollBars.Vertical;
            this.lblImplicationHead.Dock = DockStyle.Top;
            this.lblImplicationHead.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblImplicationHead.Height = 26;
            this.lblImplicationHead.Name = "lblImplicationHead";
            this.lblImplicationHead.Padding = new Padding(8, 6, 0, 2);
            this.lblImplicationHead.Text = "Business implication";
            this.txtImplication.Dock = DockStyle.Top;
            this.txtImplication.Height = 84;
            this.txtImplication.Multiline = true;
            this.txtImplication.Name = "txtImplication";
            this.txtImplication.ReadOnly = true;
            this.txtImplication.ScrollBars = ScrollBars.Vertical;
            this.lblActionHead.Dock = DockStyle.Top;
            this.lblActionHead.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblActionHead.Height = 26;
            this.lblActionHead.Name = "lblActionHead";
            this.lblActionHead.Padding = new Padding(8, 6, 0, 2);
            this.lblActionHead.Text = "Recommended action";
            this.txtAction.Dock = DockStyle.Fill;
            this.txtAction.Multiline = true;
            this.txtAction.Name = "txtAction";
            this.txtAction.ReadOnly = true;
            this.txtAction.ScrollBars = ScrollBars.Vertical;

            // tabReport: table <-> graph toggle, totals row, PDF export
            this.tabReport.Controls.Add(this.chartSupport);
            this.tabReport.Controls.Add(this.dgvReport);
            this.tabReport.Controls.Add(this.pnlReportTop);
            this.tabReport.Name = "tabReport";
            this.tabReport.Text = "Data Report";
            this.pnlReportTop.Controls.Add(this.lblTotals);
            this.pnlReportTop.Controls.Add(this.pnlToggle);
            this.pnlReportTop.Controls.Add(this.btnExportPdf);
            this.pnlReportTop.Controls.Add(this.btnPrint);
            this.btnPrint.Dock = DockStyle.Right;
            this.btnPrint.Width = 90;
            this.btnPrint.Text = "Print";
            this.btnPrint.Click += new System.EventHandler(this.btnPrint_Click);
            this.pnlReportTop.Dock = DockStyle.Top;
            this.pnlReportTop.Height = 46;
            this.pnlReportTop.Name = "pnlReportTop";
            this.pnlToggle.Controls.Add(this.btnViewGraph);
            this.pnlToggle.Controls.Add(this.btnViewTable);
            this.pnlToggle.Dock = DockStyle.Left;
            this.pnlToggle.Name = "pnlToggle";
            this.pnlToggle.Padding = new Padding(4, 6, 4, 6);
            this.pnlToggle.Width = 178;
            this.btnViewTable.Dock = DockStyle.Left;
            this.btnViewTable.Name = "btnViewTable";
            this.btnViewTable.Text = "Table";
            this.btnViewTable.Width = 84;
            this.btnViewTable.Click += new System.EventHandler(this.btnViewTable_Click);
            this.btnViewGraph.Dock = DockStyle.Left;
            this.btnViewGraph.Name = "btnViewGraph";
            this.btnViewGraph.Text = "Graph";
            this.btnViewGraph.Width = 84;
            this.btnViewGraph.Click += new System.EventHandler(this.btnViewGraph_Click);
            this.btnExportPdf.Dock = DockStyle.Right;
            this.btnExportPdf.Name = "btnExportPdf";
            this.btnExportPdf.Text = "Export PDF";
            this.btnExportPdf.Width = 120;
            this.btnExportPdf.Click += new System.EventHandler(this.btnExportPdf_Click);
            this.lblTotals.AutoEllipsis = true;
            this.lblTotals.Dock = DockStyle.Fill;
            this.lblTotals.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblTotals.Name = "lblTotals";
            this.lblTotals.Padding = new Padding(8, 14, 0, 0);
            this.dgvReport.AllowUserToAddRows = false;
            this.dgvReport.Dock = DockStyle.Fill;
            this.dgvReport.Name = "dgvReport";
            this.dgvReport.ReadOnly = true;
            this.dgvReport.RowHeadersVisible = false;
            this.chartSupport.Dock = DockStyle.Fill;
            this.chartSupport.Name = "chartSupport";
            this.chartSupport.Visible = false;

            // tabHow
            this.tabHow.Controls.Add(this.txtHow);
            this.tabHow.Name = "tabHow";
            this.tabHow.Text = "How it was computed";
            this.txtHow.Dock = DockStyle.Fill;
            this.txtHow.Font = new System.Drawing.Font("Consolas", 9.5F);
            this.txtHow.Multiline = true;
            this.txtHow.Name = "txtHow";
            this.txtHow.ReadOnly = true;
            this.txtHow.ScrollBars = ScrollBars.Both;

            // tabAction
            this.tabAction.Controls.Add(this.lblActionNote);
            this.tabAction.Controls.Add(this.btnCreateRetention);
            this.tabAction.Controls.Add(this.btnCreatePromotion);
            this.btnCreatePromotion.Dock = DockStyle.Top;
            this.btnCreatePromotion.Height = 44;
            this.btnCreatePromotion.Text = "Propose promotion from evidence";
            this.btnCreatePromotion.Click += new System.EventHandler(this.btnCreatePromotion_Click);
            this.tabAction.Controls.Add(this.lblCustomer);
            this.tabAction.Name = "tabAction";
            this.tabAction.Text = "Action";
            this.lblCustomer.Dock = DockStyle.Top;
            this.lblCustomer.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.lblCustomer.Height = 44;
            this.lblCustomer.Name = "lblCustomer";
            this.lblCustomer.Padding = new Padding(10, 14, 0, 6);
            this.btnCreateRetention.Dock = DockStyle.Top;
            this.btnCreateRetention.Height = 44;
            this.btnCreateRetention.Name = "btnCreateRetention";
            this.btnCreateRetention.Text = "Create Retention Action from this evidence";
            this.btnCreateRetention.Click += new System.EventHandler(this.btnCreateRetention_Click);
            this.lblActionNote.Dock = DockStyle.Fill;
            this.lblActionNote.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblActionNote.Name = "lblActionNote";
            this.lblActionNote.Padding = new Padding(10);

            // btnClose
            this.btnClose.Dock = DockStyle.Bottom;
            this.btnClose.DialogResult = DialogResult.OK;
            this.btnClose.Height = 38;
            this.btnClose.Name = "btnClose";
            this.btnClose.Text = "Close";

            // InsightDialog (last added is docked first, so it sits at the top)
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new System.Drawing.Size(960, 660);
            this.Controls.Add(this.tabs);
            this.Controls.Add(this.btnClose);
            this.Controls.Add(this.lblReconcile);
            this.Controls.Add(this.lblContext);
            this.Controls.Add(this.pnlStatus);
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.MinimizeBox = false;
            this.MinimumSize = new System.Drawing.Size(760, 560);
            this.Name = "InsightDialog";
            this.StartPosition = FormStartPosition.CenterParent;
            this.Text = "Insight — Analysis, Data Report, Computation Proof";
            this.Load += new System.EventHandler(this.InsightDialog_Load);

            this.pnlStatus.ResumeLayout(false);
            this.tabs.ResumeLayout(false);
            this.tabAnalysis.ResumeLayout(false);
            this.tabAnalysis.PerformLayout();
            this.tabReport.ResumeLayout(false);
            this.pnlReportTop.ResumeLayout(false);
            this.pnlToggle.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvReport)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.chartSupport)).EndInit();
            this.tabHow.ResumeLayout(false);
            this.tabHow.PerformLayout();
            this.tabAction.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
