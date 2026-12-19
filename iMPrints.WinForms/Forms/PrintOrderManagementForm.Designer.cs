using System;

namespace iMPrints.WinForms.Forms
{
    partial class PrintOrderManagementForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(PrintOrderManagementForm));
            this.split = new System.Windows.Forms.SplitContainer();
            this.dgvOrders = new System.Windows.Forms.DataGridView();
            this.pnlTop = new System.Windows.Forms.Panel();
            this.lblSearch = new System.Windows.Forms.Label();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.lblStatus = new System.Windows.Forms.Label();
            this.cmbFilter = new System.Windows.Forms.ComboBox();
            this.btnSearch = new System.Windows.Forms.Button();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.btnNew = new System.Windows.Forms.Button();
            this.tabs = new System.Windows.Forms.TabControl();
            this.tabOrder = new System.Windows.Forms.TabPage();
            this.dgvItems = new System.Windows.Forms.DataGridView();
            this.pnlTotals = new System.Windows.Forms.Panel();
            this.lblDiscount = new System.Windows.Forms.Label();
            this.numDiscount = new System.Windows.Forms.NumericUpDown();
            this.lblSubtotal = new System.Windows.Forms.Label();
            this.lblTotal = new System.Windows.Forms.Label();
            this.flowActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnSave = new System.Windows.Forms.Button();
            this.btnDeleteOrder = new System.Windows.Forms.Button();
            this.btnRemoveItem = new System.Windows.Forms.Button();
            this.grpEntry = new System.Windows.Forms.GroupBox();
            this.lblService = new System.Windows.Forms.Label();
            this.cmbService = new System.Windows.Forms.ComboBox();
            this.lblSpec = new System.Windows.Forms.Label();
            this.txtSpec = new System.Windows.Forms.TextBox();
            this.lblQty = new System.Windows.Forms.Label();
            this.numQty = new System.Windows.Forms.NumericUpDown();
            this.lblWidth = new System.Windows.Forms.Label();
            this.numWidth = new System.Windows.Forms.NumericUpDown();
            this.lblHeight = new System.Windows.Forms.Label();
            this.numHeight = new System.Windows.Forms.NumericUpDown();
            this.lblUnit = new System.Windows.Forms.Label();
            this.btnAddItem = new System.Windows.Forms.Button();
            this.pnlHeader = new System.Windows.Forms.Panel();
            this.lblCustomer = new System.Windows.Forms.Label();
            this.cmbCustomer = new System.Windows.Forms.ComboBox();
            this.lblOrderDate = new System.Windows.Forms.Label();
            this.dtpOrder = new System.Windows.Forms.DateTimePicker();
            this.lblDueDate = new System.Windows.Forms.Label();
            this.dtpDue = new System.Windows.Forms.DateTimePicker();
            this.lblFulfillment = new System.Windows.Forms.Label();
            this.cmbFulfillment = new System.Windows.Forms.ComboBox();
            this.lblAddress = new System.Windows.Forms.Label();
            this.txtAddress = new System.Windows.Forms.TextBox();
            this.lblNotes = new System.Windows.Forms.Label();
            this.txtNotes = new System.Windows.Forms.TextBox();
            this.lblOrderInfo = new System.Windows.Forms.Label();
            this.tabPayment = new System.Windows.Forms.TabPage();
            this.dgvPayments = new System.Windows.Forms.DataGridView();
            this.pnlPayEntry = new System.Windows.Forms.Panel();
            this.lblAmount = new System.Windows.Forms.Label();
            this.numPayAmount = new System.Windows.Forms.NumericUpDown();
            this.lblMethod = new System.Windows.Forms.Label();
            this.cmbPayMethod = new System.Windows.Forms.ComboBox();
            this.lblRef = new System.Windows.Forms.Label();
            this.txtPayRef = new System.Windows.Forms.TextBox();
            this.btnPayBalance = new System.Windows.Forms.Button();
            this.btnPay = new System.Windows.Forms.Button();
            this.pnlSummary = new System.Windows.Forms.Panel();
            this.lblPaySummary = new System.Windows.Forms.Label();
            this.tabProgress = new System.Windows.Forms.TabPage();
            this.lblProgress = new System.Windows.Forms.Label();
            this.btnStart = new System.Windows.Forms.Button();
            this.btnReady = new System.Windows.Forms.Button();
            this.btnComplete = new System.Windows.Forms.Button();
            this.btnCancelOrder = new System.Windows.Forms.Button();
            this.lblWorkflowHint = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.split)).BeginInit();
            this.split.Panel1.SuspendLayout();
            this.split.Panel2.SuspendLayout();
            this.split.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvOrders)).BeginInit();
            this.pnlTop.SuspendLayout();
            this.tabs.SuspendLayout();
            this.tabOrder.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvItems)).BeginInit();
            this.pnlTotals.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numDiscount)).BeginInit();
            this.flowActions.SuspendLayout();
            this.grpEntry.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numQty)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numWidth)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numHeight)).BeginInit();
            this.pnlHeader.SuspendLayout();
            this.tabPayment.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPayments)).BeginInit();
            this.pnlPayEntry.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numPayAmount)).BeginInit();
            this.pnlSummary.SuspendLayout();
            this.tabProgress.SuspendLayout();
            this.SuspendLayout();
            // 
            // split
            // 
            this.split.Dock = System.Windows.Forms.DockStyle.Fill;
            this.split.Location = new System.Drawing.Point(0, 0);
            this.split.Name = "split";
            this.split.Orientation = System.Windows.Forms.Orientation.Horizontal;
            // 
            // split.Panel1
            // 
            this.split.Panel1.Controls.Add(this.dgvOrders);
            this.split.Panel1.Controls.Add(this.pnlTop);
            // 
            // split.Panel2
            // 
            this.split.Panel2.Controls.Add(this.tabs);
            this.split.Size = new System.Drawing.Size(284, 261);
            this.split.SplitterDistance = 130;
            this.split.TabIndex = 0;
            // 
            // dgvOrders
            // 
            this.dgvOrders.AllowUserToAddRows = false;
            this.dgvOrders.AllowUserToDeleteRows = false;
            this.dgvOrders.AllowUserToResizeRows = false;
            this.dgvOrders.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvOrders.BackgroundColor = System.Drawing.Color.White;
            this.dgvOrders.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.dgvOrders.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvOrders.Location = new System.Drawing.Point(0, 44);
            this.dgvOrders.MultiSelect = false;
            this.dgvOrders.Name = "dgvOrders";
            this.dgvOrders.ReadOnly = true;
            this.dgvOrders.RowHeadersVisible = false;
            this.dgvOrders.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvOrders.Size = new System.Drawing.Size(284, 86);
            this.dgvOrders.TabIndex = 0;
            this.dgvOrders.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvOrders_CellFormatting);
            this.dgvOrders.SelectionChanged += new System.EventHandler(this.dgvOrders_SelectionChanged);
            // 
            // pnlTop
            // 
            this.pnlTop.Controls.Add(this.lblSearch);
            this.pnlTop.Controls.Add(this.txtSearch);
            this.pnlTop.Controls.Add(this.lblStatus);
            this.pnlTop.Controls.Add(this.cmbFilter);
            this.pnlTop.Controls.Add(this.btnSearch);
            this.pnlTop.Controls.Add(this.btnRefresh);
            this.pnlTop.Controls.Add(this.btnNew);
            this.pnlTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTop.Location = new System.Drawing.Point(0, 0);
            this.pnlTop.Name = "pnlTop";
            this.pnlTop.Size = new System.Drawing.Size(284, 44);
            this.pnlTop.TabIndex = 1;
            // 
            // lblSearch
            // 
            this.lblSearch.AutoSize = true;
            this.lblSearch.Location = new System.Drawing.Point(10, 13);
            this.lblSearch.Name = "lblSearch";
            this.lblSearch.Size = new System.Drawing.Size(45, 15);
            this.lblSearch.TabIndex = 0;
            this.lblSearch.Text = "Search:";
            // 
            // txtSearch
            // 
            this.txtSearch.Location = new System.Drawing.Point(68, 10);
            this.txtSearch.Name = "txtSearch";
            this.txtSearch.Size = new System.Drawing.Size(200, 23);
            this.txtSearch.TabIndex = 1;
            this.txtSearch.KeyDown += new System.Windows.Forms.KeyEventHandler(this.txtSearch_KeyDown);
            // 
            // lblStatus
            // 
            this.lblStatus.AutoSize = true;
            this.lblStatus.Location = new System.Drawing.Point(285, 13);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(42, 15);
            this.lblStatus.TabIndex = 2;
            this.lblStatus.Text = "Status:";
            // 
            // cmbFilter
            // 
            this.cmbFilter.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbFilter.FormattingEnabled = true;
            this.cmbFilter.Location = new System.Drawing.Point(335, 10);
            this.cmbFilter.Name = "cmbFilter";
            this.cmbFilter.Size = new System.Drawing.Size(130, 23);
            this.cmbFilter.TabIndex = 3;
            // 
            // btnSearch
            // 
            this.btnSearch.Location = new System.Drawing.Point(480, 8);
            this.btnSearch.Name = "btnSearch";
            this.btnSearch.Size = new System.Drawing.Size(80, 28);
            this.btnSearch.TabIndex = 4;
            this.btnSearch.Text = "Search";
            this.btnSearch.UseMnemonic = false;
            this.btnSearch.UseVisualStyleBackColor = true;
            this.btnSearch.Click += new System.EventHandler(this.btnSearch_Click);
            // 
            // btnRefresh
            // 
            this.btnRefresh.Location = new System.Drawing.Point(566, 8);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(80, 28);
            this.btnRefresh.TabIndex = 5;
            this.btnRefresh.Text = "Refresh";
            this.btnRefresh.UseMnemonic = false;
            this.btnRefresh.UseVisualStyleBackColor = true;
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            // 
            // btnNew
            // 
            this.btnNew.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(102)))), ((int)(((byte)(204)))));
            this.btnNew.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnNew.ForeColor = System.Drawing.Color.White;
            this.btnNew.Location = new System.Drawing.Point(660, 8);
            this.btnNew.Name = "btnNew";
            this.btnNew.Size = new System.Drawing.Size(120, 28);
            this.btnNew.TabIndex = 6;
            this.btnNew.Text = "+ New Order";
            this.btnNew.UseMnemonic = false;
            this.btnNew.UseVisualStyleBackColor = false;
            this.btnNew.Click += new System.EventHandler(this.btnNew_Click);
            // 
            // tabs
            // 
            this.tabs.Controls.Add(this.tabOrder);
            this.tabs.Controls.Add(this.tabPayment);
            this.tabs.Controls.Add(this.tabProgress);
            this.tabs.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabs.Location = new System.Drawing.Point(0, 0);
            this.tabs.Name = "tabs";
            this.tabs.SelectedIndex = 0;
            this.tabs.Size = new System.Drawing.Size(284, 127);
            this.tabs.TabIndex = 0;
            // 
            // tabOrder
            // 
            this.tabOrder.Controls.Add(this.dgvItems);
            this.tabOrder.Controls.Add(this.pnlTotals);
            this.tabOrder.Controls.Add(this.grpEntry);
            this.tabOrder.Controls.Add(this.pnlHeader);
            this.tabOrder.Location = new System.Drawing.Point(4, 24);
            this.tabOrder.Name = "tabOrder";
            this.tabOrder.Size = new System.Drawing.Size(276, 99);
            this.tabOrder.TabIndex = 0;
            this.tabOrder.Text = "1. Order && Items";
            // 
            // dgvItems
            // 
            this.dgvItems.AllowUserToAddRows = false;
            this.dgvItems.AllowUserToDeleteRows = false;
            this.dgvItems.AllowUserToResizeRows = false;
            this.dgvItems.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvItems.BackgroundColor = System.Drawing.Color.White;
            this.dgvItems.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.dgvItems.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvItems.Location = new System.Drawing.Point(0, 168);
            this.dgvItems.MultiSelect = false;
            this.dgvItems.Name = "dgvItems";
            this.dgvItems.ReadOnly = true;
            this.dgvItems.RowHeadersVisible = false;
            this.dgvItems.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvItems.Size = new System.Drawing.Size(276, 0);
            this.dgvItems.TabIndex = 0;
            // 
            // pnlTotals
            // 
            this.pnlTotals.Controls.Add(this.lblDiscount);
            this.pnlTotals.Controls.Add(this.numDiscount);
            this.pnlTotals.Controls.Add(this.lblSubtotal);
            this.pnlTotals.Controls.Add(this.lblTotal);
            this.pnlTotals.Controls.Add(this.flowActions);
            this.pnlTotals.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlTotals.Location = new System.Drawing.Point(0, 51);
            this.pnlTotals.Name = "pnlTotals";
            this.pnlTotals.Size = new System.Drawing.Size(276, 48);
            this.pnlTotals.TabIndex = 1;
            // 
            // lblDiscount
            // 
            this.lblDiscount.AutoSize = true;
            this.lblDiscount.Location = new System.Drawing.Point(8, 16);
            this.lblDiscount.Name = "lblDiscount";
            this.lblDiscount.Size = new System.Drawing.Size(57, 15);
            this.lblDiscount.TabIndex = 0;
            this.lblDiscount.Text = "Discount:";
            // 
            // numDiscount
            // 
            this.numDiscount.DecimalPlaces = 2;
            this.numDiscount.Location = new System.Drawing.Point(70, 13);
            this.numDiscount.Maximum = new decimal(new int[] {
            10000000,
            0,
            0,
            0});
            this.numDiscount.Name = "numDiscount";
            this.numDiscount.Size = new System.Drawing.Size(90, 23);
            this.numDiscount.TabIndex = 1;
            this.numDiscount.ValueChanged += new System.EventHandler(this.numDiscount_ValueChanged);
            // 
            // lblSubtotal
            // 
            this.lblSubtotal.Location = new System.Drawing.Point(175, 16);
            this.lblSubtotal.Name = "lblSubtotal";
            this.lblSubtotal.Size = new System.Drawing.Size(160, 23);
            this.lblSubtotal.TabIndex = 2;
            this.lblSubtotal.Text = "Subtotal: ₱0.00";
            // 
            // lblTotal
            // 
            this.lblTotal.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold);
            this.lblTotal.Location = new System.Drawing.Point(335, 12);
            this.lblTotal.Name = "lblTotal";
            this.lblTotal.Size = new System.Drawing.Size(190, 23);
            this.lblTotal.TabIndex = 3;
            this.lblTotal.Text = "Total: ₱0.00";
            // 
            // flowActions
            // 
            this.flowActions.Controls.Add(this.btnSave);
            this.flowActions.Controls.Add(this.btnDeleteOrder);
            this.flowActions.Controls.Add(this.btnRemoveItem);
            this.flowActions.Dock = System.Windows.Forms.DockStyle.Right;
            this.flowActions.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.flowActions.Location = new System.Drawing.Point(-94, 0);
            this.flowActions.Name = "flowActions";
            this.flowActions.Padding = new System.Windows.Forms.Padding(0, 8, 6, 0);
            this.flowActions.Size = new System.Drawing.Size(370, 48);
            this.flowActions.TabIndex = 4;
            // 
            // btnSave
            // 
            this.btnSave.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(102)))), ((int)(((byte)(204)))));
            this.btnSave.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSave.ForeColor = System.Drawing.Color.White;
            this.btnSave.Location = new System.Drawing.Point(251, 11);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(110, 28);
            this.btnSave.TabIndex = 0;
            this.btnSave.Text = "Save Order";
            this.btnSave.UseMnemonic = false;
            this.btnSave.UseVisualStyleBackColor = false;
            this.btnSave.Click += new System.EventHandler(this.btnSave_Click);
            // 
            // btnDeleteOrder
            // 
            this.btnDeleteOrder.Location = new System.Drawing.Point(135, 11);
            this.btnDeleteOrder.Name = "btnDeleteOrder";
            this.btnDeleteOrder.Size = new System.Drawing.Size(110, 28);
            this.btnDeleteOrder.TabIndex = 1;
            this.btnDeleteOrder.Text = "Delete Order";
            this.btnDeleteOrder.UseMnemonic = false;
            this.btnDeleteOrder.UseVisualStyleBackColor = true;
            this.btnDeleteOrder.Click += new System.EventHandler(this.btnDeleteOrder_Click);
            // 
            // btnRemoveItem
            // 
            this.btnRemoveItem.Location = new System.Drawing.Point(19, 11);
            this.btnRemoveItem.Name = "btnRemoveItem";
            this.btnRemoveItem.Size = new System.Drawing.Size(110, 28);
            this.btnRemoveItem.TabIndex = 2;
            this.btnRemoveItem.Text = "Remove Item";
            this.btnRemoveItem.UseMnemonic = false;
            this.btnRemoveItem.UseVisualStyleBackColor = true;
            this.btnRemoveItem.Click += new System.EventHandler(this.btnRemoveItem_Click);
            // 
            // grpEntry
            // 
            this.grpEntry.Controls.Add(this.lblService);
            this.grpEntry.Controls.Add(this.cmbService);
            this.grpEntry.Controls.Add(this.lblSpec);
            this.grpEntry.Controls.Add(this.txtSpec);
            this.grpEntry.Controls.Add(this.lblQty);
            this.grpEntry.Controls.Add(this.numQty);
            this.grpEntry.Controls.Add(this.lblWidth);
            this.grpEntry.Controls.Add(this.numWidth);
            this.grpEntry.Controls.Add(this.lblHeight);
            this.grpEntry.Controls.Add(this.numHeight);
            this.grpEntry.Controls.Add(this.lblUnit);
            this.grpEntry.Controls.Add(this.btnAddItem);
            this.grpEntry.Dock = System.Windows.Forms.DockStyle.Top;
            this.grpEntry.Location = new System.Drawing.Point(0, 98);
            this.grpEntry.Name = "grpEntry";
            this.grpEntry.Size = new System.Drawing.Size(276, 70);
            this.grpEntry.TabIndex = 2;
            this.grpEntry.TabStop = false;
            this.grpEntry.Text = "Add item (specifications)";
            // 
            // lblService
            // 
            this.lblService.AutoSize = true;
            this.lblService.Font = new System.Drawing.Font("Segoe UI", 8F);
            this.lblService.ForeColor = System.Drawing.Color.DimGray;
            this.lblService.Location = new System.Drawing.Point(10, 18);
            this.lblService.Name = "lblService";
            this.lblService.Size = new System.Drawing.Size(42, 13);
            this.lblService.TabIndex = 0;
            this.lblService.Text = "Service";
            // 
            // cmbService
            // 
            this.cmbService.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbService.FormattingEnabled = true;
            this.cmbService.Location = new System.Drawing.Point(10, 36);
            this.cmbService.Name = "cmbService";
            this.cmbService.Size = new System.Drawing.Size(200, 23);
            this.cmbService.TabIndex = 1;
            this.cmbService.SelectedIndexChanged += new System.EventHandler(this.cmbService_SelectedIndexChanged);
            // 
            // lblSpec
            // 
            this.lblSpec.AutoSize = true;
            this.lblSpec.Font = new System.Drawing.Font("Segoe UI", 8F);
            this.lblSpec.ForeColor = System.Drawing.Color.DimGray;
            this.lblSpec.Location = new System.Drawing.Point(220, 18);
            this.lblSpec.Name = "lblSpec";
            this.lblSpec.Size = new System.Drawing.Size(112, 13);
            this.lblSpec.TabIndex = 2;
            this.lblSpec.Text = "Specification / notes";
            // 
            // txtSpec
            // 
            this.txtSpec.Location = new System.Drawing.Point(220, 36);
            this.txtSpec.MaxLength = 500;
            this.txtSpec.Name = "txtSpec";
            this.txtSpec.Size = new System.Drawing.Size(170, 23);
            this.txtSpec.TabIndex = 3;
            // 
            // lblQty
            // 
            this.lblQty.AutoSize = true;
            this.lblQty.Font = new System.Drawing.Font("Segoe UI", 8F);
            this.lblQty.ForeColor = System.Drawing.Color.DimGray;
            this.lblQty.Location = new System.Drawing.Point(400, 18);
            this.lblQty.Name = "lblQty";
            this.lblQty.Size = new System.Drawing.Size(24, 13);
            this.lblQty.TabIndex = 4;
            this.lblQty.Text = "Qty";
            // 
            // numQty
            // 
            this.numQty.Location = new System.Drawing.Point(400, 36);
            this.numQty.Maximum = new decimal(new int[] {
            100000,
            0,
            0,
            0});
            this.numQty.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.numQty.Name = "numQty";
            this.numQty.Size = new System.Drawing.Size(55, 23);
            this.numQty.TabIndex = 5;
            this.numQty.Value = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.numQty.ValueChanged += new System.EventHandler(this.numUnit_ValueChanged);
            // 
            // lblWidth
            // 
            this.lblWidth.AutoSize = true;
            this.lblWidth.Font = new System.Drawing.Font("Segoe UI", 8F);
            this.lblWidth.ForeColor = System.Drawing.Color.DimGray;
            this.lblWidth.Location = new System.Drawing.Point(465, 18);
            this.lblWidth.Name = "lblWidth";
            this.lblWidth.Size = new System.Drawing.Size(56, 13);
            this.lblWidth.TabIndex = 6;
            this.lblWidth.Text = "Width (ft)";
            // 
            // numWidth
            // 
            this.numWidth.DecimalPlaces = 2;
            this.numWidth.Enabled = false;
            this.numWidth.Location = new System.Drawing.Point(465, 36);
            this.numWidth.Maximum = new decimal(new int[] {
            1000,
            0,
            0,
            0});
            this.numWidth.Name = "numWidth";
            this.numWidth.Size = new System.Drawing.Size(60, 23);
            this.numWidth.TabIndex = 7;
            this.numWidth.ValueChanged += new System.EventHandler(this.numUnit_ValueChanged);
            // 
            // lblHeight
            // 
            this.lblHeight.AutoSize = true;
            this.lblHeight.Font = new System.Drawing.Font("Segoe UI", 8F);
            this.lblHeight.ForeColor = System.Drawing.Color.DimGray;
            this.lblHeight.Location = new System.Drawing.Point(535, 18);
            this.lblHeight.Name = "lblHeight";
            this.lblHeight.Size = new System.Drawing.Size(59, 13);
            this.lblHeight.TabIndex = 8;
            this.lblHeight.Text = "Height (ft)";
            // 
            // numHeight
            // 
            this.numHeight.DecimalPlaces = 2;
            this.numHeight.Enabled = false;
            this.numHeight.Location = new System.Drawing.Point(535, 36);
            this.numHeight.Maximum = new decimal(new int[] {
            1000,
            0,
            0,
            0});
            this.numHeight.Name = "numHeight";
            this.numHeight.Size = new System.Drawing.Size(60, 23);
            this.numHeight.TabIndex = 9;
            this.numHeight.ValueChanged += new System.EventHandler(this.numUnit_ValueChanged);
            // 
            // lblUnit
            // 
            this.lblUnit.ForeColor = System.Drawing.Color.DimGray;
            this.lblUnit.Location = new System.Drawing.Point(605, 30);
            this.lblUnit.Name = "lblUnit";
            this.lblUnit.Size = new System.Drawing.Size(195, 34);
            this.lblUnit.TabIndex = 10;
            // 
            // btnAddItem
            // 
            this.btnAddItem.Location = new System.Drawing.Point(805, 33);
            this.btnAddItem.Name = "btnAddItem";
            this.btnAddItem.Size = new System.Drawing.Size(90, 28);
            this.btnAddItem.TabIndex = 11;
            this.btnAddItem.Text = "Add Item";
            this.btnAddItem.UseMnemonic = false;
            this.btnAddItem.UseVisualStyleBackColor = true;
            this.btnAddItem.Click += new System.EventHandler(this.btnAddItem_Click);
            // 
            // pnlHeader
            // 
            this.pnlHeader.Controls.Add(this.lblCustomer);
            this.pnlHeader.Controls.Add(this.cmbCustomer);
            this.pnlHeader.Controls.Add(this.lblOrderDate);
            this.pnlHeader.Controls.Add(this.dtpOrder);
            this.pnlHeader.Controls.Add(this.lblDueDate);
            this.pnlHeader.Controls.Add(this.dtpDue);
            this.pnlHeader.Controls.Add(this.lblFulfillment);
            this.pnlHeader.Controls.Add(this.cmbFulfillment);
            this.pnlHeader.Controls.Add(this.lblAddress);
            this.pnlHeader.Controls.Add(this.txtAddress);
            this.pnlHeader.Controls.Add(this.lblNotes);
            this.pnlHeader.Controls.Add(this.txtNotes);
            this.pnlHeader.Controls.Add(this.lblOrderInfo);
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Location = new System.Drawing.Point(0, 0);
            this.pnlHeader.Name = "pnlHeader";
            this.pnlHeader.Size = new System.Drawing.Size(276, 98);
            this.pnlHeader.TabIndex = 3;
            // 
            // lblCustomer
            // 
            this.lblCustomer.AutoSize = true;
            this.lblCustomer.Location = new System.Drawing.Point(10, 11);
            this.lblCustomer.Name = "lblCustomer";
            this.lblCustomer.Size = new System.Drawing.Size(62, 15);
            this.lblCustomer.TabIndex = 0;
            this.lblCustomer.Text = "Customer:";
            // 
            // cmbCustomer
            // 
            this.cmbCustomer.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbCustomer.FormattingEnabled = true;
            this.cmbCustomer.Location = new System.Drawing.Point(85, 8);
            this.cmbCustomer.Name = "cmbCustomer";
            this.cmbCustomer.Size = new System.Drawing.Size(200, 23);
            this.cmbCustomer.TabIndex = 1;
            // 
            // lblOrderDate
            // 
            this.lblOrderDate.AutoSize = true;
            this.lblOrderDate.Location = new System.Drawing.Point(295, 11);
            this.lblOrderDate.Name = "lblOrderDate";
            this.lblOrderDate.Size = new System.Drawing.Size(66, 15);
            this.lblOrderDate.TabIndex = 2;
            this.lblOrderDate.Text = "Order date:";
            // 
            // dtpOrder
            // 
            this.dtpOrder.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpOrder.Location = new System.Drawing.Point(370, 8);
            this.dtpOrder.Name = "dtpOrder";
            this.dtpOrder.Size = new System.Drawing.Size(105, 23);
            this.dtpOrder.TabIndex = 3;
            // 
            // lblDueDate
            // 
            this.lblDueDate.AutoSize = true;
            this.lblDueDate.Location = new System.Drawing.Point(485, 11);
            this.lblDueDate.Name = "lblDueDate";
            this.lblDueDate.Size = new System.Drawing.Size(57, 15);
            this.lblDueDate.TabIndex = 4;
            this.lblDueDate.Text = "Due date:";
            // 
            // dtpDue
            // 
            this.dtpDue.Checked = false;
            this.dtpDue.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpDue.Location = new System.Drawing.Point(545, 8);
            this.dtpDue.Name = "dtpDue";
            this.dtpDue.ShowCheckBox = true;
            this.dtpDue.Size = new System.Drawing.Size(125, 23);
            this.dtpDue.TabIndex = 5;
            // 
            // lblFulfillment
            // 
            this.lblFulfillment.AutoSize = true;
            this.lblFulfillment.Location = new System.Drawing.Point(10, 41);
            this.lblFulfillment.Name = "lblFulfillment";
            this.lblFulfillment.Size = new System.Drawing.Size(67, 15);
            this.lblFulfillment.TabIndex = 6;
            this.lblFulfillment.Text = "Fulfillment:";
            // 
            // cmbFulfillment
            // 
            this.cmbFulfillment.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbFulfillment.FormattingEnabled = true;
            this.cmbFulfillment.Location = new System.Drawing.Point(85, 38);
            this.cmbFulfillment.Name = "cmbFulfillment";
            this.cmbFulfillment.Size = new System.Drawing.Size(100, 23);
            this.cmbFulfillment.TabIndex = 7;
            this.cmbFulfillment.SelectedIndexChanged += new System.EventHandler(this.cmbFulfillment_SelectedIndexChanged);
            // 
            // lblAddress
            // 
            this.lblAddress.AutoSize = true;
            this.lblAddress.Location = new System.Drawing.Point(205, 41);
            this.lblAddress.Name = "lblAddress";
            this.lblAddress.Size = new System.Drawing.Size(52, 15);
            this.lblAddress.TabIndex = 8;
            this.lblAddress.Text = "Address:";
            // 
            // txtAddress
            // 
            this.txtAddress.Enabled = false;
            this.txtAddress.Location = new System.Drawing.Point(270, 38);
            this.txtAddress.Name = "txtAddress";
            this.txtAddress.Size = new System.Drawing.Size(400, 23);
            this.txtAddress.TabIndex = 9;
            // 
            // lblNotes
            // 
            this.lblNotes.AutoSize = true;
            this.lblNotes.Location = new System.Drawing.Point(10, 71);
            this.lblNotes.Name = "lblNotes";
            this.lblNotes.Size = new System.Drawing.Size(41, 15);
            this.lblNotes.TabIndex = 10;
            this.lblNotes.Text = "Notes:";
            // 
            // txtNotes
            // 
            this.txtNotes.Location = new System.Drawing.Point(85, 68);
            this.txtNotes.Name = "txtNotes";
            this.txtNotes.Size = new System.Drawing.Size(585, 23);
            this.txtNotes.TabIndex = 11;
            // 
            // lblOrderInfo
            // 
            this.lblOrderInfo.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblOrderInfo.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(102)))), ((int)(((byte)(204)))));
            this.lblOrderInfo.Location = new System.Drawing.Point(685, 8);
            this.lblOrderInfo.Name = "lblOrderInfo";
            this.lblOrderInfo.Size = new System.Drawing.Size(225, 80);
            this.lblOrderInfo.TabIndex = 12;
            // 
            // tabPayment
            // 
            this.tabPayment.Controls.Add(this.dgvPayments);
            this.tabPayment.Controls.Add(this.pnlPayEntry);
            this.tabPayment.Controls.Add(this.pnlSummary);
            this.tabPayment.Location = new System.Drawing.Point(4, 24);
            this.tabPayment.Name = "tabPayment";
            this.tabPayment.Size = new System.Drawing.Size(142, 18);
            this.tabPayment.TabIndex = 1;
            this.tabPayment.Text = "2. Payment";
            // 
            // dgvPayments
            // 
            this.dgvPayments.AllowUserToAddRows = false;
            this.dgvPayments.AllowUserToDeleteRows = false;
            this.dgvPayments.AllowUserToResizeRows = false;
            this.dgvPayments.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvPayments.BackgroundColor = System.Drawing.Color.White;
            this.dgvPayments.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.dgvPayments.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvPayments.Location = new System.Drawing.Point(0, 116);
            this.dgvPayments.MultiSelect = false;
            this.dgvPayments.Name = "dgvPayments";
            this.dgvPayments.ReadOnly = true;
            this.dgvPayments.RowHeadersVisible = false;
            this.dgvPayments.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvPayments.Size = new System.Drawing.Size(142, 0);
            this.dgvPayments.TabIndex = 0;
            // 
            // pnlPayEntry
            // 
            this.pnlPayEntry.Controls.Add(this.lblAmount);
            this.pnlPayEntry.Controls.Add(this.numPayAmount);
            this.pnlPayEntry.Controls.Add(this.lblMethod);
            this.pnlPayEntry.Controls.Add(this.cmbPayMethod);
            this.pnlPayEntry.Controls.Add(this.lblRef);
            this.pnlPayEntry.Controls.Add(this.txtPayRef);
            this.pnlPayEntry.Controls.Add(this.btnPayBalance);
            this.pnlPayEntry.Controls.Add(this.btnPay);
            this.pnlPayEntry.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlPayEntry.Location = new System.Drawing.Point(0, 54);
            this.pnlPayEntry.Name = "pnlPayEntry";
            this.pnlPayEntry.Size = new System.Drawing.Size(142, 62);
            this.pnlPayEntry.TabIndex = 1;
            // 
            // lblAmount
            // 
            this.lblAmount.AutoSize = true;
            this.lblAmount.Font = new System.Drawing.Font("Segoe UI", 8F);
            this.lblAmount.ForeColor = System.Drawing.Color.DimGray;
            this.lblAmount.Location = new System.Drawing.Point(10, 10);
            this.lblAmount.Name = "lblAmount";
            this.lblAmount.Size = new System.Drawing.Size(63, 13);
            this.lblAmount.TabIndex = 0;
            this.lblAmount.Text = "Amount (₱)";
            // 
            // numPayAmount
            // 
            this.numPayAmount.DecimalPlaces = 2;
            this.numPayAmount.Location = new System.Drawing.Point(10, 28);
            this.numPayAmount.Maximum = new decimal(new int[] {
            10000000,
            0,
            0,
            0});
            this.numPayAmount.Name = "numPayAmount";
            this.numPayAmount.Size = new System.Drawing.Size(120, 23);
            this.numPayAmount.TabIndex = 1;
            // 
            // lblMethod
            // 
            this.lblMethod.AutoSize = true;
            this.lblMethod.Font = new System.Drawing.Font("Segoe UI", 8F);
            this.lblMethod.ForeColor = System.Drawing.Color.DimGray;
            this.lblMethod.Location = new System.Drawing.Point(145, 10);
            this.lblMethod.Name = "lblMethod";
            this.lblMethod.Size = new System.Drawing.Size(48, 13);
            this.lblMethod.TabIndex = 2;
            this.lblMethod.Text = "Method";
            // 
            // cmbPayMethod
            // 
            this.cmbPayMethod.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbPayMethod.FormattingEnabled = true;
            this.cmbPayMethod.Location = new System.Drawing.Point(145, 28);
            this.cmbPayMethod.Name = "cmbPayMethod";
            this.cmbPayMethod.Size = new System.Drawing.Size(140, 23);
            this.cmbPayMethod.TabIndex = 3;
            // 
            // lblRef
            // 
            this.lblRef.AutoSize = true;
            this.lblRef.Font = new System.Drawing.Font("Segoe UI", 8F);
            this.lblRef.ForeColor = System.Drawing.Color.DimGray;
            this.lblRef.Location = new System.Drawing.Point(300, 10);
            this.lblRef.Name = "lblRef";
            this.lblRef.Size = new System.Drawing.Size(195, 13);
            this.lblRef.TabIndex = 4;
            this.lblRef.Text = "Reference no. (GCash / bank / check)";
            // 
            // txtPayRef
            // 
            this.txtPayRef.Location = new System.Drawing.Point(300, 28);
            this.txtPayRef.MaxLength = 100;
            this.txtPayRef.Name = "txtPayRef";
            this.txtPayRef.Size = new System.Drawing.Size(200, 23);
            this.txtPayRef.TabIndex = 5;
            // 
            // btnPayBalance
            // 
            this.btnPayBalance.Location = new System.Drawing.Point(515, 26);
            this.btnPayBalance.Name = "btnPayBalance";
            this.btnPayBalance.Size = new System.Drawing.Size(100, 28);
            this.btnPayBalance.TabIndex = 6;
            this.btnPayBalance.Text = "Pay Balance";
            this.btnPayBalance.UseMnemonic = false;
            this.btnPayBalance.UseVisualStyleBackColor = true;
            this.btnPayBalance.Click += new System.EventHandler(this.btnPayBalance_Click);
            // 
            // btnPay
            // 
            this.btnPay.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(102)))), ((int)(((byte)(204)))));
            this.btnPay.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnPay.ForeColor = System.Drawing.Color.White;
            this.btnPay.Location = new System.Drawing.Point(625, 26);
            this.btnPay.Name = "btnPay";
            this.btnPay.Size = new System.Drawing.Size(130, 28);
            this.btnPay.TabIndex = 7;
            this.btnPay.Text = "Record Payment";
            this.btnPay.UseMnemonic = false;
            this.btnPay.UseVisualStyleBackColor = false;
            this.btnPay.Click += new System.EventHandler(this.btnPay_Click);
            // 
            // pnlSummary
            // 
            this.pnlSummary.Controls.Add(this.lblPaySummary);
            this.pnlSummary.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlSummary.Location = new System.Drawing.Point(0, 0);
            this.pnlSummary.Name = "pnlSummary";
            this.pnlSummary.Size = new System.Drawing.Size(142, 54);
            this.pnlSummary.TabIndex = 2;
            // 
            // lblPaySummary
            // 
            this.lblPaySummary.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold);
            this.lblPaySummary.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(102)))), ((int)(((byte)(204)))));
            this.lblPaySummary.Location = new System.Drawing.Point(10, 8);
            this.lblPaySummary.Name = "lblPaySummary";
            this.lblPaySummary.Size = new System.Drawing.Size(900, 40);
            this.lblPaySummary.TabIndex = 0;
            this.lblPaySummary.Text = "Select or save an order to record payments.";
            // 
            // tabProgress
            // 
            this.tabProgress.Controls.Add(this.lblProgress);
            this.tabProgress.Controls.Add(this.btnStart);
            this.tabProgress.Controls.Add(this.btnReady);
            this.tabProgress.Controls.Add(this.btnComplete);
            this.tabProgress.Controls.Add(this.btnCancelOrder);
            this.tabProgress.Controls.Add(this.lblWorkflowHint);
            this.tabProgress.Location = new System.Drawing.Point(4, 24);
            this.tabProgress.Name = "tabProgress";
            this.tabProgress.Size = new System.Drawing.Size(142, 18);
            this.tabProgress.TabIndex = 2;
            this.tabProgress.Text = "3. Production && Delivery";
            // 
            // lblProgress
            // 
            this.lblProgress.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            this.lblProgress.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(102)))), ((int)(((byte)(204)))));
            this.lblProgress.Location = new System.Drawing.Point(15, 15);
            this.lblProgress.Name = "lblProgress";
            this.lblProgress.Size = new System.Drawing.Size(880, 60);
            this.lblProgress.TabIndex = 0;
            this.lblProgress.Text = "Select or save an order to manage its progress.";
            // 
            // btnStart
            // 
            this.btnStart.Location = new System.Drawing.Point(15, 90);
            this.btnStart.Name = "btnStart";
            this.btnStart.Size = new System.Drawing.Size(160, 28);
            this.btnStart.TabIndex = 1;
            this.btnStart.Tag = "In Production";
            this.btnStart.Text = "Start Production";
            this.btnStart.UseMnemonic = false;
            this.btnStart.UseVisualStyleBackColor = true;
            this.btnStart.Click += new System.EventHandler(this.StatusButton_Click);
            // 
            // btnReady
            // 
            this.btnReady.Location = new System.Drawing.Point(185, 90);
            this.btnReady.Name = "btnReady";
            this.btnReady.Size = new System.Drawing.Size(160, 28);
            this.btnReady.TabIndex = 2;
            this.btnReady.Tag = "Ready";
            this.btnReady.Text = "Mark Ready";
            this.btnReady.UseMnemonic = false;
            this.btnReady.UseVisualStyleBackColor = true;
            this.btnReady.Click += new System.EventHandler(this.StatusButton_Click);
            // 
            // btnComplete
            // 
            this.btnComplete.Location = new System.Drawing.Point(355, 90);
            this.btnComplete.Name = "btnComplete";
            this.btnComplete.Size = new System.Drawing.Size(200, 28);
            this.btnComplete.TabIndex = 3;
            this.btnComplete.Tag = "Completed";
            this.btnComplete.Text = "Mark Completed / Delivered";
            this.btnComplete.UseMnemonic = false;
            this.btnComplete.UseVisualStyleBackColor = true;
            this.btnComplete.Click += new System.EventHandler(this.StatusButton_Click);
            // 
            // btnCancelOrder
            // 
            this.btnCancelOrder.Location = new System.Drawing.Point(565, 90);
            this.btnCancelOrder.Name = "btnCancelOrder";
            this.btnCancelOrder.Size = new System.Drawing.Size(140, 28);
            this.btnCancelOrder.TabIndex = 4;
            this.btnCancelOrder.Tag = "Cancelled";
            this.btnCancelOrder.Text = "Cancel Order";
            this.btnCancelOrder.UseMnemonic = false;
            this.btnCancelOrder.UseVisualStyleBackColor = true;
            this.btnCancelOrder.Click += new System.EventHandler(this.StatusButton_Click);
            // 
            // lblWorkflowHint
            // 
            this.lblWorkflowHint.ForeColor = System.Drawing.Color.DimGray;
            this.lblWorkflowHint.Location = new System.Drawing.Point(15, 140);
            this.lblWorkflowHint.Name = "lblWorkflowHint";
            this.lblWorkflowHint.Size = new System.Drawing.Size(880, 90);
            this.lblWorkflowHint.TabIndex = 5;
            this.lblWorkflowHint.Text = resources.GetString("lblWorkflowHint.Text");
            // 
            // PrintOrderManagementForm
            // 
            this.ClientSize = new System.Drawing.Size(284, 261);
            this.Controls.Add(this.split);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.Name = "PrintOrderManagementForm";
            this.Load += new System.EventHandler(this.PrintOrderManagementForm_Load);
            this.split.Panel1.ResumeLayout(false);
            this.split.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.split)).EndInit();
            this.split.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvOrders)).EndInit();
            this.pnlTop.ResumeLayout(false);
            this.pnlTop.PerformLayout();
            this.tabs.ResumeLayout(false);
            this.tabOrder.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvItems)).EndInit();
            this.pnlTotals.ResumeLayout(false);
            this.pnlTotals.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numDiscount)).EndInit();
            this.flowActions.ResumeLayout(false);
            this.grpEntry.ResumeLayout(false);
            this.grpEntry.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numQty)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numWidth)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numHeight)).EndInit();
            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.tabPayment.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvPayments)).EndInit();
            this.pnlPayEntry.ResumeLayout(false);
            this.pnlPayEntry.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numPayAmount)).EndInit();
            this.pnlSummary.ResumeLayout(false);
            this.tabProgress.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.SplitContainer split;
        private System.Windows.Forms.DataGridView dgvOrders;
        private System.Windows.Forms.Panel pnlTop;
        private System.Windows.Forms.Label lblSearch;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.ComboBox cmbFilter;
        private System.Windows.Forms.Button btnSearch;
        private System.Windows.Forms.Button btnRefresh;
        private System.Windows.Forms.Button btnNew;
        private System.Windows.Forms.TabControl tabs;
        private System.Windows.Forms.TabPage tabOrder;
        private System.Windows.Forms.TabPage tabPayment;
        private System.Windows.Forms.TabPage tabProgress;
        private System.Windows.Forms.DataGridView dgvItems;
        private System.Windows.Forms.Panel pnlTotals;
        private System.Windows.Forms.GroupBox grpEntry;
        private System.Windows.Forms.Panel pnlHeader;
        private System.Windows.Forms.Label lblCustomer;
        private System.Windows.Forms.ComboBox cmbCustomer;
        private System.Windows.Forms.Label lblOrderDate;
        private System.Windows.Forms.DateTimePicker dtpOrder;
        private System.Windows.Forms.Label lblDueDate;
        private System.Windows.Forms.DateTimePicker dtpDue;
        private System.Windows.Forms.Label lblFulfillment;
        private System.Windows.Forms.ComboBox cmbFulfillment;
        private System.Windows.Forms.Label lblAddress;
        private System.Windows.Forms.TextBox txtAddress;
        private System.Windows.Forms.Label lblNotes;
        private System.Windows.Forms.TextBox txtNotes;
        private System.Windows.Forms.Label lblOrderInfo;
        private System.Windows.Forms.Label lblService;
        private System.Windows.Forms.ComboBox cmbService;
        private System.Windows.Forms.Label lblSpec;
        private System.Windows.Forms.TextBox txtSpec;
        private System.Windows.Forms.Label lblQty;
        private System.Windows.Forms.NumericUpDown numQty;
        private System.Windows.Forms.Label lblWidth;
        private System.Windows.Forms.NumericUpDown numWidth;
        private System.Windows.Forms.Label lblHeight;
        private System.Windows.Forms.NumericUpDown numHeight;
        private System.Windows.Forms.Label lblUnit;
        private System.Windows.Forms.Button btnAddItem;
        private System.Windows.Forms.Label lblDiscount;
        private System.Windows.Forms.NumericUpDown numDiscount;
        private System.Windows.Forms.Label lblSubtotal;
        private System.Windows.Forms.Label lblTotal;
        private System.Windows.Forms.FlowLayoutPanel flowActions;
        private System.Windows.Forms.Button btnSave;
        private System.Windows.Forms.Button btnDeleteOrder;
        private System.Windows.Forms.Button btnRemoveItem;
        private System.Windows.Forms.DataGridView dgvPayments;
        private System.Windows.Forms.Panel pnlPayEntry;
        private System.Windows.Forms.Panel pnlSummary;
        private System.Windows.Forms.Label lblPaySummary;
        private System.Windows.Forms.Label lblAmount;
        private System.Windows.Forms.NumericUpDown numPayAmount;
        private System.Windows.Forms.Label lblMethod;
        private System.Windows.Forms.ComboBox cmbPayMethod;
        private System.Windows.Forms.Label lblRef;
        private System.Windows.Forms.TextBox txtPayRef;
        private System.Windows.Forms.Button btnPayBalance;
        private System.Windows.Forms.Button btnPay;
        private System.Windows.Forms.Label lblProgress;
        private System.Windows.Forms.Button btnStart;
        private System.Windows.Forms.Button btnReady;
        private System.Windows.Forms.Button btnComplete;
        private System.Windows.Forms.Button btnCancelOrder;
        private System.Windows.Forms.Label lblWorkflowHint;
    }
}
