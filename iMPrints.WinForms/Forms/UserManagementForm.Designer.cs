using System.Windows.Forms;
namespace iMPrints.WinForms.Forms
{
    partial class UserManagementForm
    {
        private System.ComponentModel.IContainer components = null;
        private FlowLayoutPanel pnlTop;
        private TextBox txtSearch;
        private ComboBox cboRole;
        private Button btnAdd;
        private Button btnEdit;
        private Button btnDeactivate;
        private Button btnRefresh;
        private DataGridView dgv;
        private Label lblStatus;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.pnlTop = new FlowLayoutPanel();
            this.txtSearch = new TextBox();
            this.cboRole = new ComboBox();
            this.btnAdd = new Button(); this.btnEdit = new Button();
            this.btnDeactivate = new Button(); this.btnRefresh = new Button();
            this.dgv = new DataGridView();
            this.lblStatus = new Label();
            this.pnlTop.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgv)).BeginInit();
            this.SuspendLayout();

            this.pnlTop.Dock = DockStyle.Top;
            this.pnlTop.AutoSize = true; this.pnlTop.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this.pnlTop.FlowDirection = FlowDirection.LeftToRight; this.pnlTop.WrapContents = true;
            this.pnlTop.Padding = new Padding(8, 5, 8, 5);
            this.txtSearch.Width = 166; this.txtSearch.Margin = new Padding(4, 8, 4, 4);
            this.txtSearch.AccessibleName = "Search user by name, username or branch";
            this.cboRole.Width = 122; this.cboRole.Margin = new Padding(4, 8, 4, 4);
            this.cboRole.DropDownStyle = ComboBoxStyle.DropDownList;
            this.cboRole.AccessibleName = "Filter by role";
            this.btnAdd.Text = "Add employee"; this.btnAdd.Width = 132; this.btnAdd.Height = 34;
            this.btnEdit.Text = "Edit employee"; this.btnEdit.Width = 126; this.btnEdit.Height = 34;
            this.btnDeactivate.Text = "Deactivate"; this.btnDeactivate.Width = 106; this.btnDeactivate.Height = 34;
            this.btnRefresh.Text = "Refresh"; this.btnRefresh.Width = 88; this.btnRefresh.Height = 34;
            foreach (var button in new[] { btnAdd, btnEdit, btnDeactivate, btnRefresh }) button.Margin = new Padding(4);
            this.pnlTop.Controls.Add(this.txtSearch);
            this.pnlTop.Controls.Add(this.cboRole);
            this.pnlTop.Controls.Add(this.btnAdd);
            this.pnlTop.Controls.Add(this.btnEdit);
            this.pnlTop.Controls.Add(this.btnDeactivate);
            this.pnlTop.Controls.Add(this.btnRefresh);

            this.dgv.Dock = DockStyle.Fill;
            this.dgv.ReadOnly = true; this.dgv.RowHeadersVisible = false; this.dgv.AllowUserToAddRows = false;
            this.lblStatus.Dock = DockStyle.Bottom; this.lblStatus.Height = 42; this.lblStatus.Padding = new Padding(8, 4, 0, 0);

            this.Controls.Add(this.dgv);
            this.Controls.Add(this.lblStatus);
            this.Controls.Add(this.pnlTop);
            ((System.ComponentModel.ISupportInitialize)(this.dgv)).EndInit();
            this.pnlTop.ResumeLayout(false); this.pnlTop.PerformLayout();
            this.ResumeLayout(true);
        }
    }
}
