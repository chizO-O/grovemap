using System;
using System.Drawing;
using System.Windows.Forms;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    partial class CustomerManagementForm
    {
        private TextBox txtSearch, txtFirstName, txtMiddleName, txtLastName, txtSuffix, txtEmail, txtPhone;
        private TextBox txtHouseUnit, txtStreetName, txtBarangay, txtCity, txtProvince, txtPostalCode, txtCountry;
        private TextBox txtLegacyName, txtLegacyAddress;
        private CheckBox chkKeepLegacyName, chkKeepLegacyAddress;
        private Panel editorScroll;
        private TableLayoutPanel legacyNameRow, legacyAddressRow;
        private FlowLayoutPanel actionBar;
        private Button btnSearch, btnRefresh, btnAdd, btnUpdate, btnDelete, btnClear;
        private DataGridView dgvCustomers;

        private void InitializeComponent()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1040, 660);
            AutoScroll = false;
            Name = "CustomerManagementForm";
            UiTheme.StyleForm(this);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(12),
                BackColor = UiTheme.Canvas
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            txtSearch = new TextBox { Width = 260, Margin = new Padding(0, 8, 8, 4), Name = "txtSearch" };
            btnSearch = MakeButton("Search", btnSearch_Click, UiTheme.StylePrimary);
            btnRefresh = MakeButton("Refresh", btnRefresh_Click, UiTheme.StyleSecondary);
            var search = MakeFlow();
            search.Controls.AddRange(new Control[] { new Label { Text = "Search customers", AutoSize = true, Margin = new Padding(0, 10, 8, 4) }, txtSearch, btnSearch, btnRefresh });
            root.Controls.Add(search, 0, 0);

            dgvCustomers = new DataGridView
            {
                Name = "dgvCustomers", Dock = DockStyle.Fill, ReadOnly = true,
                AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                Margin = new Padding(0, 4, 0, 8), ScrollBars = ScrollBars.Both
            };
            AddColumn("FullName", "Customer", 135, 135);
            AddColumn("FirstName", "First name", 90, 90);
            AddColumn("LastName", "Last name", 90, 90);
            AddColumn("Email", "Email", 120, 130);
            AddColumn("Phone", "Phone", 100, 100);
            AddColumn("Address", "Address", 160, 200);
            UiTheme.StyleGrid(dgvCustomers);
            dgvCustomers.SelectionChanged += dgvCustomers_SelectionChanged;
            root.Controls.Add(dgvCustomers, 0, 1);

            var details = new GroupBox { Dock = DockStyle.Fill, Text = "Customer details", Padding = new Padding(8), Margin = new Padding(0) };
            editorScroll = new Panel { Name = "editorScroll", Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
            var fields = new TableLayoutPanel
            {
                Name = "customerFields", Dock = DockStyle.Top, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 4, RowCount = 9,
                Padding = new Padding(2, 6, 8, 6), BackColor = Color.White
            };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 19));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 31));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 19));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 31));
            for (int row = 0; row < 9; row++) fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            legacyNameRow = MakeLegacyRow("Keep original name until reviewed", out chkKeepLegacyName, out txtLegacyName);
            legacyAddressRow = MakeLegacyRow("Keep original address until reviewed", out chkKeepLegacyAddress, out txtLegacyAddress);
            fields.Controls.Add(legacyNameRow, 0, 0); fields.SetColumnSpan(legacyNameRow, 4);
            fields.Controls.Add(legacyAddressRow, 0, 1); fields.SetColumnSpan(legacyAddressRow, 4);
            legacyNameRow.Visible = false; legacyAddressRow.Visible = false;
            chkKeepLegacyName.CheckedChanged += (s, e) => UpdateEditorState();
            chkKeepLegacyAddress.CheckedChanged += (s, e) => UpdateEditorState();

            txtFirstName = AddField(fields, "First name *", 2, 0, 80, "txtFirstName");
            txtLastName = AddField(fields, "Last name *", 2, 2, 80, "txtLastName");
            txtMiddleName = AddField(fields, "Middle name", 3, 0, 80, "txtMiddleName");
            txtSuffix = AddField(fields, "Suffix", 3, 2, 20, "txtSuffix");
            txtEmail = AddField(fields, "Email", 4, 0, 150, "txtEmail");
            txtPhone = AddField(fields, "Phone", 4, 2, 30, "txtPhone");
            txtHouseUnit = AddField(fields, "House / unit no.", 5, 0, 60, "txtHouseUnit");
            txtStreetName = AddField(fields, "Street name", 5, 2, 100, "txtStreetName");
            txtBarangay = AddField(fields, "Barangay", 6, 0, 80, "txtBarangay");
            txtCity = AddField(fields, "City / municipality", 6, 2, 80, "txtCity");
            txtProvince = AddField(fields, "Province", 7, 0, 80, "txtProvince");
            txtPostalCode = AddField(fields, "Postal code", 7, 2, 12, "txtPostalCode");
            txtCountry = AddField(fields, "Country", 8, 0, 60, "txtCountry");
            editorScroll.Controls.Add(fields);
            details.Controls.Add(editorScroll);
            root.Controls.Add(details, 0, 2);

            btnAdd = MakeButton("Add", btnAdd_Click, UiTheme.StylePrimary);
            btnUpdate = MakeButton("Update", btnUpdate_Click, UiTheme.StyleSuccess);
            btnDelete = MakeButton("Delete", btnDelete_Click, UiTheme.StyleDanger);
            btnClear = MakeButton("Clear", btnClear_Click, UiTheme.StyleSecondary);
            actionBar = MakeFlow();
            actionBar.Name = "actionBar";
            actionBar.Padding = new Padding(0, 8, 0, 0);
            actionBar.Controls.AddRange(new Control[] { btnAdd, btnUpdate, btnDelete, btnClear });
            root.Controls.Add(actionBar, 0, 3);
            Controls.Add(root);
            Load += CustomerControl_Load;
            ResumeLayout(true);
            UiTheme.Polish(this);
        }

        private void AddColumn(string name, string header, int minWidth, float weight)
        {
            dgvCustomers.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = name, DataPropertyName = name, HeaderText = header,
                MinimumWidth = minWidth, FillWeight = weight, ReadOnly = true
            });
        }

        private static FlowLayoutPanel MakeFlow() => new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight, WrapContents = true, Margin = new Padding(0)
        };

        private static Button MakeButton(string text, EventHandler handler, Action<Button> style)
        {
            var button = new Button { Text = text, Name = "btn" + text, UseMnemonic = false };
            style(button);
            UiTheme.PadToolbarButton(button, 94);
            button.Click += handler;
            return button;
        }

        private static TextBox AddField(TableLayoutPanel fields, string caption, int row, int col, int maxLength, string name)
        {
            var label = new Label { Text = caption, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 5, 4, 5) };
            var input = new TextBox { MaxLength = maxLength, Name = name, Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = new Padding(0, 5, 12, 5) };
            fields.Controls.Add(label, col, row);
            fields.Controls.Add(input, col + 1, row);
            return input;
        }

        private static TableLayoutPanel MakeLegacyRow(string caption, out CheckBox keep, out TextBox original)
        {
            var row = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1, RowCount = 2, Margin = new Padding(0, 0, 8, 6)
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            row.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            row.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            keep = new CheckBox { Text = caption, AutoSize = true, Margin = new Padding(0, 3, 0, 2) };
            original = new TextBox { ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical, Height = 42, Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 2), TabStop = false };
            row.Controls.Add(keep, 0, 0);
            row.Controls.Add(original, 0, 1);
            return row;
        }
    }
}
