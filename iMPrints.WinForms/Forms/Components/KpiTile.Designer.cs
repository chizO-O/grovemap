namespace iMPrints.WinForms.Forms.Components
{
    partial class KpiTile
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.SuspendLayout();
            //
            // KpiTile
            //
            // KpiTile is an owner-drawn control (see OnPaint in KpiTile.cs): it has no child
            // controls, so only its base properties are declared here.
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.Cursor = System.Windows.Forms.Cursors.Hand;
            this.BackColor = System.Drawing.Color.FromArgb(244, 247, 252);
            this.ClientSize = new System.Drawing.Size(264, 172);
            this.Margin = new System.Windows.Forms.Padding(6);
            this.MinimumSize = new System.Drawing.Size(250, 150);
            this.Name = "KpiTile";
            this.ResumeLayout(false);
        }
    }
}
