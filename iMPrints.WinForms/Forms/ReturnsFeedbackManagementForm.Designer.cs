using System;
using System.Drawing;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    partial class ReturnsFeedbackManagementForm
    {
        private TextBox txtSearch, txtSubject, txtDetails;
        private ComboBox cmbCustomer, cmbType, cmbStatus, _order;
        private DateTimePicker dtpDate;
        private NumericUpDown nudRating;
        private Label lblRatingHint, lblOrderEvidence;
        private Button btnSearch, btnRefresh, btnAdd, btnUpdate, btnDelete, btnClear;
        private DataGridView dgvRecords;
        private GroupBox grpDetails;
        private FlowLayoutPanel actionBar;
        private Panel editorScroll;
        private TableLayoutPanel orderPanel, detailFields;

        private void InitializeComponent()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1060, 660);
            AutoScroll = false;
            Name = "ReturnsFeedbackManagementForm";
            UiTheme.StyleForm(this);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
                Padding = new Padding(12), BackColor = UiTheme.Canvas
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 38));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var search = MakeFlow();
            txtSearch = new TextBox { Name = "txtSearch", Width = 270, Margin = new Padding(0, 8, 8, 5) };
            btnSearch = MakeButton("Search", btnSearch_Click, UiTheme.StylePrimary);
            btnRefresh = MakeButton("Refresh", btnRefresh_Click, UiTheme.StyleSecondary);
            search.Controls.AddRange(new Control[] {
                new Label { Text = "Search records or purchase orders", AutoSize = true, Margin = new Padding(0, 10, 8, 4) },
                txtSearch, btnSearch, btnRefresh });
            root.Controls.Add(search, 0, 0);

            dgvRecords = new DataGridView
            {
                Name = "dgvRecords", Dock = DockStyle.Fill, ReadOnly = true,
                AutoGenerateColumns = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ScrollBars = ScrollBars.Both, Margin = new Padding(0, 3, 0, 8)
            };
            AddColumn("OrderNumber", "Purchase order", 165, 170);
            AddColumn("OrderLinkStatus", "Evidence status", 125, 135);
            AddColumn("CustomerName", "Customer", 135, 150);
            AddColumn("Type", "Type", 85, 85);
            AddColumn("Subject", "Subject", 150, 180);
            AddColumn("Status", "Status", 100, 105);
            AddColumn("DateRecorded", "Date recorded", 110, 110);
            AddColumn("Rating", "Rating", 65, 65);
            AddColumn("RecordedBy", "Recorded by", 100, 100);
            AddColumn("Details", "Details", 180, 220);
            dgvRecords.Columns["DateRecorded"].DefaultCellStyle.Format = "MMM dd, yyyy";
            UiTheme.StyleGrid(dgvRecords);
            dgvRecords.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvRecords.ColumnHeadersHeight = 48;
            dgvRecords.SelectionChanged += dgvRecords_SelectionChanged;
            root.Controls.Add(dgvRecords, 0, 1);

            grpDetails = new GroupBox { Name = "grpDetails", Text = "Record details", Dock = DockStyle.Fill, Margin = new Padding(0), Padding = new Padding(8) };
            // A fixed evidence section above the independently scrollable detail editor.
            var detailsRoot = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(0) };
            detailsRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            detailsRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            detailsRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            orderPanel = new TableLayoutPanel { Name = "orderPanel", Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2, RowCount = 3, Padding = new Padding(2, 2, 8, 5), Margin = new Padding(0) };
            orderPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132));
            orderPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 3; i++) orderPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            cmbCustomer = MakeCombo("cmbCustomer");
            cmbCustomer.DisplayMember = nameof(CustomerLookupDto.FullName); cmbCustomer.ValueMember = nameof(CustomerLookupDto.Id);
            _order = MakeCombo("cmbPurchaseOrder");
            _order.DisplayMember = nameof(FeedbackOrderDto.DisplayLabel); _order.ValueMember = nameof(FeedbackOrderDto.Id);
            _order.MaxDropDownItems = 12;
            AddField(orderPanel, "Customer *", cmbCustomer, 0, 0);
            AddField(orderPanel, "Purchase order *", _order, 1, 0);
            lblOrderEvidence = new Label { Name = "lblOrderEvidence", AutoSize = true, Text = "Select a customer, then a purchase order.",
                ForeColor = UiTheme.TextMuted, Anchor = AnchorStyles.Left, Margin = new Padding(0, 2, 3, 4) };
            orderPanel.Controls.Add(lblOrderEvidence, 1, 2);
            detailsRoot.Controls.Add(orderPanel, 0, 0);

            editorScroll = new Panel { Name = "editorScroll", Dock = DockStyle.Fill, AutoScroll = true, Margin = new Padding(0), BackColor = Color.White };
            detailFields = new TableLayoutPanel { Name = "detailFields", Dock = DockStyle.Top, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 4, RowCount = 4, Padding = new Padding(2, 2, 8, 5) };
            detailFields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132));
            detailFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            detailFields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104));
            detailFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            for (int i = 0; i < 4; i++) detailFields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            cmbType = MakeCombo("cmbType");
            cmbStatus = MakeCombo("cmbStatus");
            txtSubject = new TextBox { Name = "txtSubject", MaxLength = 150 };
            dtpDate = new DateTimePicker { Name = "dtpDate", Format = DateTimePickerFormat.Short };
            dtpDate.MaxDate = DateTime.Today;
            nudRating = new NumericUpDown { Name = "nudRating", Maximum = 5, Minimum = 0, Width = 72, Margin = new Padding(0, 0, 6, 0) };
            lblRatingHint = new Label { Text = "0 = none", AutoSize = true, ForeColor = UiTheme.TextMuted, Margin = new Padding(0, 4, 0, 0) };
            var rating = MakeFlow();
            rating.Controls.AddRange(new Control[] { nudRating, lblRatingHint });
            AddField(detailFields, "Type *", cmbType, 0, 0);
            AddField(detailFields, "Status *", cmbStatus, 0, 2);
            AddField(detailFields, "Date recorded *", dtpDate, 1, 0);
            AddField(detailFields, "Rating", rating, 1, 2);
            AddField(detailFields, "Subject *", txtSubject, 2, 0);
            detailFields.SetColumnSpan(txtSubject, 3);
            txtDetails = new TextBox { Name = "txtDetails", Multiline = true, ScrollBars = ScrollBars.Vertical, Height = 68, MaxLength = 1000 };
            AddField(detailFields, "Details", txtDetails, 3, 0);
            detailFields.SetColumnSpan(txtDetails, 3);
            editorScroll.Controls.Add(detailFields);
            detailsRoot.Controls.Add(editorScroll, 0, 1);
            grpDetails.Controls.Add(detailsRoot);
            root.Controls.Add(grpDetails, 0, 2);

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
            cmbType.SelectedIndexChanged += cmbType_SelectedIndexChanged;
            Load += ReturnsFeedbackControl_Load;
            ResumeLayout(true);
            UiTheme.Polish(this);
            // MainForm also polishes hosted grids; the height remains at least 48.
        }

        private void AddColumn(string name, string header, int minWidth, float weight)
        {
            dgvRecords.Columns.Add(new DataGridViewTextBoxColumn {
                Name = name, DataPropertyName = name, HeaderText = header,
                MinimumWidth = minWidth, FillWeight = weight, ReadOnly = true
            });
        }

        private static FlowLayoutPanel MakeFlow() => new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight, WrapContents = true, Margin = new Padding(0)
        };

        private static ComboBox MakeCombo(string name) => new ComboBox
        { Name = name, DropDownStyle = ComboBoxStyle.DropDownList };

        private static Button MakeButton(string text, EventHandler handler, Action<Button> style)
        {
            var b = new Button { Text = text, Name = "btn" + text, UseMnemonic = false };
            style(b);
            UiTheme.PadToolbarButton(b, 94);
            b.Click += handler;
            return b;
        }

        private static void AddField(TableLayoutPanel parent, string caption, Control input, int row, int col)
        {
            var label = new Label { Text = caption, AutoSize = true, Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 4, 4, 4) };
            input.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            input.Margin = new Padding(0, 4, 8, 4);
            parent.Controls.Add(label, col, row);
            parent.Controls.Add(input, col + 1, row);
        }
    }
}
