using System.Drawing;
using System.Windows.Forms;

namespace iMPrints.WinForms.Forms.Dialogs
{
    partial class UserEditForm
    {
        private System.ComponentModel.IContainer components;
        private TableLayoutPanel layout;
        private Panel body;
        private Label lblTitle;
        private TableLayoutPanel table;
        private Label lblUsername; private TextBox txtUsername;
        private Label lblFullName; private TextBox txtFullName;
        private Label lblRole; private ComboBox cboRole;
        private Label lblEmail; private TextBox txtEmail;
        private Label lblPassword; private TextBox txtPassword;
        private Label lblBranch; private ComboBox cboBranch;
        private TableLayoutPanel branchEditor; private Button btnRetryBranches;
        private CheckBox chkActive;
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
            components = new System.ComponentModel.Container();
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(620, 486);
            MinimumSize = new Size(490, 390);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MaximizeBox = false;
            MinimizeBox = false;
            Text = "Employee details";

            layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));

            lblTitle = new Label { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                Padding = new Padding(16, 0, 16, 0), TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty };
            body = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Margin = Padding.Empty };
            table = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(16, 4, 16, 4), ColumnCount = 2, RowCount = 7, GrowStyle = TableLayoutPanelGrowStyle.FixedSize };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 128F));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (int i = 0; i < 7; i++) table.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));

            lblUsername = new Label(); txtUsername = new TextBox { MaxLength = 256, AccessibleName = "Username" };
            lblFullName = new Label(); txtFullName = new TextBox { AccessibleName = "Full name" };
            lblRole = new Label(); cboRole = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "Role" };
            lblEmail = new Label(); txtEmail = new TextBox { MaxLength = 256, AccessibleName = "Email" };
            lblPassword = new Label(); txtPassword = new TextBox { UseSystemPasswordChar = true, AccessibleName = "Password" };
            lblBranch = new Label(); cboBranch = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList,
                AccessibleName = "Branch", Dock = DockStyle.Fill, Margin = new Padding(0, 6, 6, 4) };
            btnRetryBranches = new Button { Text = "Reload", Dock = DockStyle.Fill, Margin = new Padding(0, 3, 0, 3), AccessibleName = "Reload active branches" };
            branchEditor = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = 2, RowCount = 1 };
            branchEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            branchEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 94F));
            branchEditor.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            branchEditor.Controls.Add(cboBranch, 0, 0);
            branchEditor.Controls.Add(btnRetryBranches, 1, 0);
            chkActive = new CheckBox { Dock = DockStyle.Fill, Text = "Active account", Padding = new Padding(0, 0, 0, 0) };
            Add(0, lblUsername, txtUsername); Add(1, lblFullName, txtFullName); Add(2, lblRole, cboRole);
            Add(3, lblEmail, txtEmail); Add(4, lblPassword, txtPassword); Add(5, lblBranch, branchEditor);
            table.Controls.Add(chkActive, 1, 6);
            body.Controls.Add(table);

            lblError = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(16, 2, 16, 2), ForeColor = Color.Firebrick, Margin = Padding.Empty };

            // Flow layout owns the actual positions; children never anchor against a default-size panel.
            pnlButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false, Padding = new Padding(12, 6, 12, 6), Margin = Padding.Empty };
            btnSave = new Button { Text = "Add employee", Width = 154, Height = 38, Margin = new Padding(4) };
            btnCancel = new Button { Text = "Cancel", Width = 100, Height = 38, Margin = new Padding(4), DialogResult = DialogResult.Cancel };
            pnlButtons.Controls.Add(btnCancel);
            pnlButtons.Controls.Add(btnSave);
            layout.Controls.Add(lblTitle, 0, 0);
            layout.Controls.Add(body, 0, 1);
            layout.Controls.Add(lblError, 0, 2);
            layout.Controls.Add(pnlButtons, 0, 3);
            Controls.Add(layout);
            AcceptButton = btnSave;             // Enter validates, then waits for the API.
            CancelButton = btnCancel;           // Escape cancels before any mutation.
            ResumeLayout(true);
        }

        private void Add(int row, Label label, Control control)
        {
            label.Dock = DockStyle.Fill; label.TextAlign = ContentAlignment.MiddleLeft;
            label.Margin = new Padding(0, 0, 8, 0);
            control.Dock = DockStyle.Fill;
            if (control != branchEditor) control.Margin = new Padding(0, 6, 0, 4);
            table.Controls.Add(label, 0, row);
            table.Controls.Add(control, 1, row);
        }
    }
}
