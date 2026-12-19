namespace iMPrints.WinForms.Forms.Components
{
    partial class ChartCard
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.chart = new System.Windows.Forms.DataVisualization.Charting.Chart();
            this.lblEmpty = new System.Windows.Forms.Label();
            this.lblHint = new System.Windows.Forms.Label();
            this.lblKpi = new System.Windows.Forms.Label();
            this.lblSubtitle = new System.Windows.Forms.Label();
            this.lblTitle = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.chart)).BeginInit();
            this.SuspendLayout();
            //
            // chart
            //
            this.chart.BackColor = System.Drawing.Color.White;
            this.chart.Dock = System.Windows.Forms.DockStyle.Fill;
            this.chart.Location = new System.Drawing.Point(16, 84);
            this.chart.Name = "chart";
            this.chart.Size = new System.Drawing.Size(526, 270);
            this.chart.TabIndex = 0;
            //
            // lblEmpty
            //
            this.lblEmpty.BackColor = System.Drawing.Color.Transparent;
            this.lblEmpty.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblEmpty.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.lblEmpty.Location = new System.Drawing.Point(16, 84);
            this.lblEmpty.Name = "lblEmpty";
            this.lblEmpty.Size = new System.Drawing.Size(526, 270);
            this.lblEmpty.TabIndex = 1;
            this.lblEmpty.Text = "No data for this period — adjust the From / To range.";
            this.lblEmpty.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblEmpty.Visible = false;
            //
            // lblHint
            //
            this.lblHint.BackColor = System.Drawing.Color.Transparent;
            this.lblHint.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lblHint.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Italic);
            this.lblHint.Location = new System.Drawing.Point(16, 354);
            this.lblHint.Name = "lblHint";
            this.lblHint.Size = new System.Drawing.Size(526, 22);
            this.lblHint.TabIndex = 2;
            this.lblHint.Text = "Click any bar, slice or point to open its analysis and data report ›";
            this.lblHint.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // lblKpi
            //
            this.lblKpi.BackColor = System.Drawing.Color.Transparent;
            this.lblKpi.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblKpi.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblKpi.Location = new System.Drawing.Point(16, 62);
            this.lblKpi.Name = "lblKpi";
            this.lblKpi.Size = new System.Drawing.Size(526, 22);
            this.lblKpi.TabIndex = 3;
            this.lblKpi.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // lblSubtitle
            //
            this.lblSubtitle.AutoEllipsis = true;
            this.lblSubtitle.BackColor = System.Drawing.Color.Transparent;
            this.lblSubtitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblSubtitle.Location = new System.Drawing.Point(16, 42);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.Size = new System.Drawing.Size(526, 20);
            this.lblSubtitle.TabIndex = 4;
            this.lblSubtitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // lblTitle
            //
            this.lblTitle.AutoEllipsis = true;
            this.lblTitle.BackColor = System.Drawing.Color.Transparent;
            this.lblTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            this.lblTitle.Location = new System.Drawing.Point(16, 18);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(526, 24);
            this.lblTitle.TabIndex = 5;
            this.lblTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // ChartCard
            //
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.Controls.Add(this.chart);
            this.Controls.Add(this.lblEmpty);
            this.Controls.Add(this.lblHint);
            this.Controls.Add(this.lblKpi);
            this.Controls.Add(this.lblSubtitle);
            this.Controls.Add(this.lblTitle);
            this.Margin = new System.Windows.Forms.Padding(8);
            this.Name = "ChartCard";
            this.Padding = new System.Windows.Forms.Padding(16, 18, 18, 20);
            this.Size = new System.Drawing.Size(560, 410);
            ((System.ComponentModel.ISupportInitialize)(this.chart)).EndInit();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.DataVisualization.Charting.Chart chart;
        private System.Windows.Forms.Label lblEmpty;
        private System.Windows.Forms.Label lblHint;
        private System.Windows.Forms.Label lblKpi;
        private System.Windows.Forms.Label lblSubtitle;
        private System.Windows.Forms.Label lblTitle;
    }
}
