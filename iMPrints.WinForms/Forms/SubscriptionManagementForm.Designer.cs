using System;
using System.Drawing;
using System.Windows.Forms;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    partial class SubscriptionManagementForm
    {
        private TabControl tabs;
        private TabPage plansPage, tenantsPage, incomePage;
        private TableLayoutPanel planCards;
        private Button btnRefresh, btnEdit, btnActivate, btnFeatures, btnIncomeLoad, btnRecordPayment, btnVoidPayment, btnExportIncome;
        private ComboBox cboTierFilter;
        private DateTimePicker dtpFrom, dtpTo;
        private DataGridView dgv, dgvPayments;
        private Label lblStatus, lblIncomeSummary;

        private void InitializeComponent()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1060, 660);
            AutoScroll = false;
            UiTheme.StyleForm(this);
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 3
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var top = Flow();
            btnRefresh = ButtonFor("Refresh subscriptions", UiTheme.StyleSecondary);
            top.Controls.Add(btnRefresh);
            root.Controls.Add(top, 0, 0);
            tabs = new TabControl { Dock = DockStyle.Fill, Name = "tabs", Margin = new Padding(0) };
            plansPage = new TabPage("Plans & features") { BackColor = UiTheme.Canvas };
            tenantsPage = new TabPage("Tenant subscriptions") { BackColor = UiTheme.Canvas };
            incomePage = new TabPage("Income & payments") { BackColor = UiTheme.Canvas };
            tabs.TabPages.AddRange(new[] { plansPage, tenantsPage, incomePage });

            // Equal-width cards, each with its own scrolling content and fixed action.
            planCards = new TableLayoutPanel { Name = "planCards", Dock = DockStyle.Fill, ColumnCount = 3,
                RowCount = 1, Padding = new Padding(6), BackColor = UiTheme.Canvas, Margin = new Padding(0) };
            for (int i = 0; i < 3; i++) planCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
            planCards.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            plansPage.Controls.Add(planCards);

            var tenantGrid = PageLayout(2);
            var tenantActions = Flow();
            cboTierFilter = new ComboBox { Name = "cboTierFilter", Width = 145, DropDownStyle = ComboBoxStyle.DropDownList,
                Margin = new Padding(0, 6, 8, 4) };
            cboTierFilter.Items.AddRange(new object[] { "All tiers", "Basic", "Analytics", "Enterprise" });
            cboTierFilter.SelectedIndex = 0;
            btnEdit = ButtonFor("Edit subscription", UiTheme.StylePrimary);
            btnActivate = ButtonFor("Activate / renew", UiTheme.StyleSecondary);
            btnFeatures = ButtonFor("View role permissions", UiTheme.StyleSecondary);
            tenantActions.Controls.AddRange(new Control[] { cboTierFilter, btnEdit, btnActivate, btnFeatures });
            dgv = Grid("dgv");
            tenantGrid.Controls.Add(tenantActions, 0, 0);
            tenantGrid.Controls.Add(dgv, 0, 1);
            tenantsPage.Controls.Add(tenantGrid);

            var incomeGrid = PageLayout(4);
            var range = Flow();
            dtpFrom = DateControl("dtpFrom", new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1));
            dtpTo = DateControl("dtpTo", DateTime.Today);
            btnIncomeLoad = ButtonFor("Load period", UiTheme.StylePrimary);
            range.Controls.AddRange(new Control[] { Caption("From"), dtpFrom, Caption("To"), dtpTo, btnIncomeLoad });
            var incomeActions = Flow();
            btnRecordPayment = ButtonFor("Record payment", UiTheme.StyleSuccess);
            btnVoidPayment = ButtonFor("Void erroneous receipt", UiTheme.StyleSecondary);
            btnExportIncome = ButtonFor("Export PDF", UiTheme.StylePrimary);
            incomeActions.Controls.AddRange(new Control[] { btnRecordPayment, btnVoidPayment, btnExportIncome });
            lblIncomeSummary = new Label { Name = "lblIncomeSummary", Dock = DockStyle.Fill, Height = 76, AutoSize = false,
                Padding = new Padding(10, 8, 10, 8), BackColor = Color.White, ForeColor = UiTheme.TextPrimary,
                Text = "Load a period to view recorded subscription collections.", Margin = new Padding(0, 4, 0, 6) };
            dgvPayments = Grid("dgvPayments");
            incomeGrid.Controls.Add(range, 0, 0);
            incomeGrid.Controls.Add(incomeActions, 0, 1);
            incomeGrid.Controls.Add(lblIncomeSummary, 0, 2);
            incomeGrid.Controls.Add(dgvPayments, 0, 3);
            incomePage.Controls.Add(incomeGrid);

            root.Controls.Add(tabs, 0, 1);
            lblStatus = new Label { Name = "lblStatus", Dock = DockStyle.Fill, Height = 42, TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(4), ForeColor = UiTheme.TextMuted, Margin = new Padding(0) };
            root.Controls.Add(lblStatus, 0, 2);
            Controls.Add(root);
            ResumeLayout(true);
        }

        private static TableLayoutPanel PageLayout(int rows)
        {
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = rows, Padding = new Padding(8) };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < rows - 1; i++) panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            return panel;
        }

        private static FlowLayoutPanel Flow() => new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true, Margin = new Padding(0) };
        private static Label Caption(string text) => new Label { Text = text, AutoSize = true, Margin = new Padding(0, 9, 6, 0) };
        private static Button ButtonFor(string text, Action<Button> style)
        {
            var b = new Button { Text = text, UseMnemonic = false }; style(b); UiTheme.PadToolbarButton(b); return b;
        }
        private static DateTimePicker DateControl(string name, DateTime date) => new DateTimePicker {
            Name = name, Value = date, MaxDate = DateTime.Today, Format = DateTimePickerFormat.Short, Width = 128,
            Margin = new Padding(0, 6, 8, 4) };
        private static DataGridView Grid(string name) => new DataGridView { Name = name, Dock = DockStyle.Fill,
            ReadOnly = true, AutoGenerateColumns = false, AllowUserToAddRows = false, ScrollBars = ScrollBars.Both, Margin = new Padding(0) };
    }
}
