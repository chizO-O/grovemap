using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace iMPrints.WinForms.Forms
{
    partial class ReportingAnalyticsForm
    {
        private System.ComponentModel.IContainer components = null;

        private Panel pnlFilter;
        private Panel pnlFilterRow1;
        private Label lblFrom;
        private DateTimePicker dtpFrom;
        private Label lblTo;
        private DateTimePicker dtpTo;
        private Button btnApply;
        private Button btnReset;
        private Label lblStatus;
        private Panel pnlFilterRow2;
        private Label lblPreset;
        private Button btnThisMonth;
        private Button btnLast30;
        private Button btnQuarter;
        private Button btnYear;
        private Panel pnlFilterRow3;
        private Label lblPeriod;
        private Label lblFilterError;

        private Panel pnlError;
        private Label lblError;
        private Button btnDashboardRetry;

        private Panel pnlKpis;
        private FlowLayoutPanel flTiles;

        private Panel scrollBody;
        private Panel pnlContent;
        private FlowLayoutPanel flCharts;

        private Panel pnlReports;
        private Label lblReportsHead;
        private DataGridView dgvReports;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.pnlFilter = new Panel();
            this.pnlFilterRow1 = new Panel();
            this.lblFrom = new Label(); this.dtpFrom = new DateTimePicker();
            this.lblTo = new Label(); this.dtpTo = new DateTimePicker();
            this.btnApply = new Button(); this.btnReset = new Button();
            this.lblStatus = new Label();
            this.pnlFilterRow2 = new Panel();
            this.lblPreset = new Label();
            this.btnThisMonth = new Button(); this.btnLast30 = new Button();
            this.btnQuarter = new Button(); this.btnYear = new Button();
            this.pnlFilterRow3 = new Panel();
            this.lblPeriod = new Label();
            this.lblFilterError = new Label();
            this.pnlError = new Panel();
            this.lblError = new Label();
            this.btnDashboardRetry = new Button();

            this.pnlKpis = new Panel();
            this.flTiles = new FlowLayoutPanel();

            this.scrollBody = new Panel();
            this.pnlContent = new Panel();
            this.flCharts = new FlowLayoutPanel();

            this.pnlReports = new Panel();
            this.lblReportsHead = new Label();
            this.dgvReports = new DataGridView();

            this.pnlFilter.SuspendLayout();
            this.pnlFilterRow1.SuspendLayout();
            this.pnlFilterRow2.SuspendLayout();
            this.pnlFilterRow3.SuspendLayout();
            this.pnlError.SuspendLayout();
            this.pnlKpis.SuspendLayout();
            this.pnlContent.SuspendLayout();
            this.scrollBody.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvReports)).BeginInit();
            this.SuspendLayout();

            // filter panel: row 1 = From / To / Apply / Reset, row 2 = quick ranges, row 3 = active period header
            this.pnlFilter.Dock = DockStyle.Top;
            this.pnlFilter.Height = 128;
            this.pnlFilter.Controls.Add(this.pnlFilterRow3);
            this.pnlFilter.Controls.Add(this.pnlFilterRow2);
            this.pnlFilter.Controls.Add(this.pnlFilterRow1);

            this.pnlFilterRow1.Dock = DockStyle.Top; this.pnlFilterRow1.Height = 46;
            this.lblFrom.Text = "From:"; this.lblFrom.Left = 12; this.lblFrom.Top = 13; this.lblFrom.AutoSize = true;
            this.dtpFrom.Left = 56; this.dtpFrom.Top = 10; this.dtpFrom.Width = 130;
            this.dtpFrom.Format = DateTimePickerFormat.Short;
            this.dtpFrom.ValueChanged += new System.EventHandler(this.dtp_ValueChanged);
            this.dtpFrom.KeyDown += new KeyEventHandler(this.dtp_KeyDown);
            this.lblTo.Text = "To:"; this.lblTo.Left = 204; this.lblTo.Top = 13; this.lblTo.AutoSize = true;
            this.dtpTo.Left = 230; this.dtpTo.Top = 10; this.dtpTo.Width = 130;
            this.dtpTo.Format = DateTimePickerFormat.Short;
            this.dtpTo.ValueChanged += new System.EventHandler(this.dtp_ValueChanged);
            this.dtpTo.KeyDown += new KeyEventHandler(this.dtp_KeyDown);
            this.btnApply.Text = "Apply"; this.btnApply.Width = 90; this.btnApply.Height = 32; this.btnApply.Top = 7; this.btnApply.Left = 384;
            this.btnApply.Click += new System.EventHandler(this.btnApply_Click);
            this.btnReset.Text = "Reset"; this.btnReset.Width = 76; this.btnReset.Height = 32; this.btnReset.Top = 7; this.btnReset.Left = 480;
            this.btnReset.Click += new System.EventHandler(this.btnReset_Click);
            this.lblStatus.Left = 580; this.lblStatus.Top = 13; this.lblStatus.Width = 420; this.lblStatus.Height = 22;
            this.lblStatus.AutoSize = false; this.lblStatus.AutoEllipsis = true;
            this.lblFilterError.Left = 580; this.lblFilterError.Top = 13; this.lblFilterError.Width = 520; this.lblFilterError.Height = 22;
            this.lblFilterError.AutoSize = false; this.lblFilterError.AutoEllipsis = true; this.lblFilterError.Visible = false;
            this.lblFilterError.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblFilterError.ForeColor = System.Drawing.Color.FromArgb(185, 28, 28);
            this.pnlFilterRow1.Controls.Add(this.lblFrom);
            this.pnlFilterRow1.Controls.Add(this.dtpFrom);
            this.pnlFilterRow1.Controls.Add(this.lblTo);
            this.pnlFilterRow1.Controls.Add(this.dtpTo);
            this.pnlFilterRow1.Controls.Add(this.btnApply);
            this.pnlFilterRow1.Controls.Add(this.btnReset);
            this.pnlFilterRow1.Controls.Add(this.lblStatus);
            this.pnlFilterRow1.Controls.Add(this.lblFilterError);

            this.pnlFilterRow2.Dock = DockStyle.Top; this.pnlFilterRow2.Height = 44;
            this.lblPreset.Text = "Quick range:"; this.lblPreset.Left = 12; this.lblPreset.Top = 13; this.lblPreset.AutoSize = true;
            this.btnThisMonth.Text = "This Month"; this.btnThisMonth.Width = 104; this.btnThisMonth.Height = 30; this.btnThisMonth.Top = 5; this.btnThisMonth.Left = 100;
            this.btnThisMonth.Click += new System.EventHandler(this.btnThisMonth_Click);
            this.btnLast30.Text = "Last 30 Days"; this.btnLast30.Width = 112; this.btnLast30.Height = 30; this.btnLast30.Top = 5; this.btnLast30.Left = 210;
            this.btnLast30.Click += new System.EventHandler(this.btnLast30_Click);
            this.btnQuarter.Text = "This Quarter"; this.btnQuarter.Width = 108; this.btnQuarter.Height = 30; this.btnQuarter.Top = 5; this.btnQuarter.Left = 328;
            this.btnQuarter.Click += new System.EventHandler(this.btnQuarter_Click);
            this.btnYear.Text = "This Year"; this.btnYear.Width = 96; this.btnYear.Height = 30; this.btnYear.Top = 5; this.btnYear.Left = 442;
            this.btnYear.Click += new System.EventHandler(this.btnYear_Click);
            this.pnlFilterRow2.Controls.Add(this.lblPreset);
            this.pnlFilterRow2.Controls.Add(this.btnThisMonth);
            this.pnlFilterRow2.Controls.Add(this.btnLast30);
            this.pnlFilterRow2.Controls.Add(this.btnQuarter);
            this.pnlFilterRow2.Controls.Add(this.btnYear);

            this.pnlFilterRow3.Dock = DockStyle.Top; this.pnlFilterRow3.Height = 34;
            this.lblPeriod.Dock = DockStyle.Fill;
            this.lblPeriod.AutoEllipsis = true;
            this.lblPeriod.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this.lblPeriod.Padding = new Padding(12, 4, 0, 0);
            this.pnlFilterRow3.Controls.Add(this.lblPeriod);

            // error panel: shown instead of the dashboard when loading fails
            this.pnlError.Dock = DockStyle.Top; this.pnlError.Height = 48; this.pnlError.Visible = false;
            this.pnlError.BackColor = System.Drawing.Color.FromArgb(254, 226, 226);
            this.btnDashboardRetry.Dock = DockStyle.Right; this.btnDashboardRetry.Width = 110; this.btnDashboardRetry.Text = "Retry";
            this.btnDashboardRetry.Click += new System.EventHandler(this.btnDashboardRetry_Click);
            this.lblError.Dock = DockStyle.Fill; this.lblError.AutoEllipsis = true;
            this.lblError.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblError.ForeColor = System.Drawing.Color.FromArgb(153, 27, 27);
            this.lblError.Padding = new Padding(12, 14, 0, 0);
            this.pnlError.Controls.Add(this.lblError);
            this.pnlError.Controls.Add(this.btnDashboardRetry);

            // KPI tiles panel (height and tile size are set by LayoutBody)
            this.pnlKpis.Dock = DockStyle.Top; this.pnlKpis.Height = 192;
            this.flTiles.Dock = DockStyle.Fill;
            this.flTiles.WrapContents = true;
            this.flTiles.AutoScroll = false;
            this.flTiles.FlowDirection = FlowDirection.LeftToRight;
            this.flTiles.Padding = new Padding(4);
            this.pnlKpis.Controls.Add(this.flTiles);

            // chart cards: one ChartCard per graph is added at runtime because the cards come from API data
            this.flCharts.Dock = DockStyle.Top; this.flCharts.Height = 900;
            this.flCharts.WrapContents = true;
            this.flCharts.AutoScroll = false;
            this.flCharts.FlowDirection = FlowDirection.LeftToRight;
            this.flCharts.Padding = new Padding(6);

            // reports panel
            this.pnlReports.Dock = DockStyle.Top; this.pnlReports.Height = 300;
            this.lblReportsHead.Dock = DockStyle.Top; this.lblReportsHead.Height = 28;
            this.lblReportsHead.Text = "Reports — double-click a row to open its data report";
            this.lblReportsHead.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold);
            this.lblReportsHead.Padding = new Padding(8, 4, 0, 0);
            this.dgvReports.Dock = DockStyle.Fill;
            this.dgvReports.ReadOnly = true; this.dgvReports.RowHeadersVisible = false;
            this.dgvReports.AllowUserToAddRows = false;
            this.pnlReports.Controls.Add(this.dgvReports);
            this.pnlReports.Controls.Add(this.lblReportsHead);

            // scrolling page: tiles, then charts, then reports (last added is docked first = topmost)
            this.pnlContent.Dock = DockStyle.Top; this.pnlContent.Height = 1600;
            this.pnlContent.Controls.Add(this.pnlReports);
            this.pnlContent.Controls.Add(this.flCharts);
            this.pnlContent.Controls.Add(this.pnlKpis);

            this.scrollBody.Dock = DockStyle.Fill;
            this.scrollBody.AutoScroll = true;
            this.scrollBody.Controls.Add(this.pnlContent);
            this.scrollBody.SizeChanged += new System.EventHandler(this.scrollBody_SizeChanged);

            this.Controls.Add(this.scrollBody);
            this.Controls.Add(this.pnlError);
            this.Controls.Add(this.pnlFilter);

            this.pnlFilter.ResumeLayout(false); this.pnlFilter.PerformLayout();
            this.pnlFilterRow1.ResumeLayout(false); this.pnlFilterRow1.PerformLayout();
            this.pnlFilterRow2.ResumeLayout(false); this.pnlFilterRow2.PerformLayout();
            this.pnlFilterRow3.ResumeLayout(false);
            this.pnlError.ResumeLayout(false);
            this.pnlKpis.ResumeLayout(false);
            this.pnlContent.ResumeLayout(false);
            this.scrollBody.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvReports)).EndInit();
            this.pnlReports.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
