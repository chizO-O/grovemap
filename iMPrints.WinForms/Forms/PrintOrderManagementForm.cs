using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Constants;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Pricing;
using iMPrints.Domain.Security;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    /// <summary>
    /// MAIN TRANSACTION - Printing Services.
    /// Tab 1: record the order (customer, specifications, quantity, auto-priced items).
    /// Tab 2: record payments.   Tab 3: move the order through production to completion/delivery.
    /// Borderless hosted Form; the layout is defined in PrintOrderManagementForm.Designer.cs.
    /// </summary>
    public partial class PrintOrderManagementForm : Form
    {
        private const string Peso = "\u20B1";
        private static readonly Color Primary = Color.FromArgb(0, 102, 204);

        // ---- state ----
        private readonly List<PrintServiceDto> _services = new List<PrintServiceDto>();
        private readonly BindingList<PrintOrderItemDto> _items = new BindingList<PrintOrderItemDto>();
        private PrintOrderDto _order;                       // null = a new, unsaved order
        private Guid _newSyncId = Guid.NewGuid();
        private bool _binding;

        // Controls are declared and laid out in PrintOrderManagementForm.Designer.cs.
        private Control[] _editControls;

        public PrintOrderManagementForm()
        {
            InitializeComponent();
            AddOrderTools();
            TopLevel = false;
            FormBorderStyle = FormBorderStyle.None;
            Dock = DockStyle.Fill;
            ShowInTaskbar = false;

            // Data-driven setup only; layout lives in the Designer file.
            cmbFilter.Items.Add("All");
            cmbFilter.Items.AddRange(Lookups.PrintOrderStatuses);
            cmbFilter.SelectedIndex = 0;
            cmbFulfillment.Items.AddRange(Lookups.FulfillmentMethods);
            cmbFulfillment.SelectedIndex = 0;
            cmbPayMethod.Items.AddRange(Lookups.PaymentMethods);
            cmbPayMethod.SelectedIndex = 0;

            dgvItems.DataSource = _items;
            ConfigureItemGrid();

            _editControls = new Control[]
            {
                cmbCustomer, dtpOrder, dtpDue, cmbFulfillment, txtNotes,
                cmbService, txtSpec, numQty, btnAddItem, numDiscount, btnSave, btnRemoveItem
            };
        }

        // =====================================================================
        //  Small event handlers (named so the Designer can wire them)
        // =====================================================================
        private void txtSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; btnSearch.PerformClick(); }
        }

        private void btnNew_Click(object sender, EventArgs e) { StartNewOrder(); }

        private void cmbFulfillment_SelectedIndexChanged(object sender, EventArgs e)
        {
            txtAddress.Enabled = cmbFulfillment.SelectedItem as string == "Delivery" && IsEditable();
        }

        private void cmbService_SelectedIndexChanged(object sender, EventArgs e) { OnServiceChanged(); }

        private void numUnit_ValueChanged(object sender, EventArgs e) { UpdateUnitLabel(); }

        private void numDiscount_ValueChanged(object sender, EventArgs e) { UpdateTotals(); }

        private void btnPayBalance_Click(object sender, EventArgs e)
        {
            if (_order != null) numPayAmount.Value = Math.Min(numPayAmount.Maximum, _order.TotalAmount - _order.AmountPaid);
        }

        // =====================================================================
        //  Load
        // =====================================================================
        private async void PrintOrderManagementForm_Load(object sender, EventArgs e)
        {
            if (DesignMode) return;
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;

            try
            {
                split.Panel1MinSize = 110;
                split.Panel2MinSize = 260;
                split.SplitterDistance = Math.Max(110, (int)(split.Height * 0.30));
            }
            catch { /* tiny window: keep the default splitter */ }

            try
            {
                var customers = await ApiClient.GetAsync<List<CustomerLookupDto>>("api/customers/lookup");
                cmbCustomer.DisplayMember = "FullName";
                cmbCustomer.ValueMember = "Id";
                cmbCustomer.DataSource = customers;

                _services.Clear();
                _services.AddRange(await ApiClient.GetAsync<List<PrintServiceDto>>("api/printorders/services"));
                cmbService.DisplayMember = "Name";
                cmbService.DataSource = new List<PrintServiceDto>(_services);

                StartNewOrder();
                await LoadOrdersAsync();
            }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        // =====================================================================
        //  Order list
        // =====================================================================
        private async Task LoadOrdersAsync(int selectId = 0)
        {
            string status = cmbFilter.SelectedItem as string ?? "All";
            string url = "api/printorders?search=" + Uri.EscapeDataString(txtSearch.Text.Trim())
                       + "&status=" + Uri.EscapeDataString(status);
            var list = await ApiClient.GetAsync<List<PrintOrderSummaryDto>>(url);

            _binding = true;
            try
            {
                dgvOrders.DataSource = new BindingList<PrintOrderSummaryDto>(list);
                ConfigureOrderGrid();
                dgvOrders.ClearSelection();
                if (selectId > 0)
                {
                    foreach (DataGridViewRow row in dgvOrders.Rows)
                    {
                        var item = row.DataBoundItem as PrintOrderSummaryDto;
                        if (item != null && item.Id == selectId)
                        {
                            row.Selected = true;
                            try { dgvOrders.FirstDisplayedScrollingRowIndex = row.Index; } catch { }
                            break;
                        }
                    }
                }
            }
            finally { _binding = false; }
        }

        private void ConfigureOrderGrid()
        {
            if (dgvOrders.Columns.Count == 0) return;
            Hide(dgvOrders, "Id"); Hide(dgvOrders, "CustomerId");
            Head(dgvOrders, "OrderNumber", "Order No.");
            Head(dgvOrders, "CustomerName", "Customer");
            Head(dgvOrders, "OrderDate", "Order Date", "MMM dd, yyyy");
            Head(dgvOrders, "DueDate", "Due Date", "MMM dd, yyyy");
            Head(dgvOrders, "Status", "Status");
            Head(dgvOrders, "PaymentStatus", "Payment");
            Head(dgvOrders, "TotalAmount", "Total", "N2", true);
            Head(dgvOrders, "AmountPaid", "Paid", "N2", true);
            Head(dgvOrders, "Balance", "Balance", "N2", true);
            Head(dgvOrders, "RecordedBy", "Recorded By");
        }

        private void ConfigureItemGrid()
        {
            if (dgvItems.Columns.Count == 0) return;
            Hide(dgvItems, "Id"); Hide(dgvItems, "PrintServiceId");
            Head(dgvItems, "ServiceName", "Service");
            Head(dgvItems, "Specification", "Specification");
            dgvItems.Columns["Specification"].FillWeight = 180;
            Head(dgvItems, "Quantity", "Qty", null, true);
            Head(dgvItems, "Width", "Width (ft)", "N2", true);
            Head(dgvItems, "Height", "Height (ft)", "N2", true);
            Head(dgvItems, "UnitPrice", "Unit Price", "N2", true);
            Head(dgvItems, "LineTotal", "Line Total", "N2", true);
        }

        private void ConfigurePaymentGrid()
        {
            if (dgvPayments.Columns.Count == 0) return;
            Hide(dgvPayments, "Id");
            Head(dgvPayments, "PaymentDate", "Date", "MMM dd, yyyy h:mm tt");
            Head(dgvPayments, "Amount", "Amount", "N2", true);
            Head(dgvPayments, "Method", "Method");
            Head(dgvPayments, "ReferenceNo", "Reference No.");
            Head(dgvPayments, "ReceivedBy", "Received By");
        }

        private static void Hide(DataGridView g, string col) { if (g.Columns[col] != null) g.Columns[col].Visible = false; }
        private static void Head(DataGridView g, string col, string text, string format = null, bool right = false)
        {
            var c = g.Columns[col];
            if (c == null) return;
            c.HeaderText = text;
            if (format != null) c.DefaultCellStyle.Format = format;
            if (right) c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        private void dgvOrders_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            string col = dgvOrders.Columns[e.ColumnIndex].Name;
            string v = Convert.ToString(e.Value);
            if (col == "Status")
            {
                switch (v)
                {
                    case "Pending": e.CellStyle.ForeColor = Color.DarkOrange; break;
                    case "In Production": e.CellStyle.ForeColor = Primary; break;
                    case "Ready": e.CellStyle.ForeColor = Color.Teal; break;
                    case "Completed": e.CellStyle.ForeColor = Color.SeaGreen; break;
                    case "Cancelled": e.CellStyle.ForeColor = Color.Firebrick; break;
                }
            }
            else if (col == "PaymentStatus")
            {
                e.CellStyle.ForeColor = v == "Paid" ? Color.SeaGreen : (v == "Partial" ? Color.DarkOrange : Color.Firebrick);
            }
        }

        private async void dgvOrders_SelectionChanged(object sender, EventArgs e)
        {
            if (_binding || dgvOrders.SelectedRows.Count == 0) return;
            var row = dgvOrders.SelectedRows[0].DataBoundItem as PrintOrderSummaryDto;
            if (row == null) return;
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;
            try
            {
                var full = await ApiClient.GetAsync<PrintOrderDto>("api/printorders/" + row.Id);
                ShowOrder(full);
            }
            catch (Exception ex)
            {
                StartNewOrder();
                UiHelper.ShowError(ex);
            }
        }

        private async void btnSearch_Click(object sender, EventArgs e)
        {
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;
            try { await LoadOrdersAsync(_order == null ? 0 : _order.Id); if (_order != null && dgvOrders.SelectedRows.Count == 0) StartNewOrder(); }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        private async void btnRefresh_Click(object sender, EventArgs e)
        {
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;
            try
            {
                txtSearch.Clear();
                cmbFilter.SelectedIndex = 0;
                await LoadOrdersAsync(_order == null ? 0 : _order.Id);
                if (_order != null && dgvOrders.SelectedRows.Count == 0) StartNewOrder();
            }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        // =====================================================================
        //  Show / reset the order form
        // =====================================================================
        private void StartNewOrder()
        {
            _order = null;
            _newSyncId = Guid.NewGuid();

            _binding = true;
            try { dgvOrders.ClearSelection(); } finally { _binding = false; }

            cmbCustomer.SelectedIndex = -1;
            dtpOrder.Value = DateTime.Today;
            dtpDue.Value = DateTime.Today.AddDays(3);
            dtpDue.Checked = false;
            cmbFulfillment.SelectedIndex = 0;
            txtAddress.Clear();
            txtNotes.Clear();
            numDiscount.Value = 0;
            ClearItemEntry();
            _items.Clear();
            dgvPayments.DataSource = null;
            numPayAmount.Value = 0;
            txtPayRef.Clear();

            RefreshState();
            tabs.SelectedTab = tabOrder;
        }

        private void ShowOrder(PrintOrderDto o)
        {
            _order = o;
            _binding = true;
            try
            {
                cmbCustomer.SelectedValue = o.CustomerId;
                dtpOrder.Value = o.OrderDate;
                if (o.DueDate.HasValue) { dtpDue.Value = o.DueDate.Value; dtpDue.Checked = true; }
                else dtpDue.Checked = false;
                cmbFulfillment.SelectedItem = o.FulfillmentMethod;
                txtAddress.Text = o.DeliveryAddress;
                txtNotes.Text = o.Notes;
                numDiscount.Value = Math.Min(numDiscount.Maximum, o.Discount);

                _items.Clear();
                foreach (var i in o.Items) _items.Add(i);

                dgvPayments.DataSource = new BindingList<PaymentDto>(o.Payments);
                ConfigurePaymentGrid();
            }
            finally { _binding = false; }

            ClearItemEntry();
            RefreshState();
        }

        private bool IsEditable() { return _order == null || _order.Status == "Pending"; }

        /// <summary>Enable/disable everything according to the order's status and the user's role.</summary>
        private void RefreshState()
        {
            bool editable = IsEditable();
            foreach (var c in _editControls) c.Enabled = editable;
            numWidth.Enabled = editable && IsSqFtSelected();
            numHeight.Enabled = numWidth.Enabled;
            txtAddress.Enabled = editable && (cmbFulfillment.SelectedItem as string) == "Delivery";
            btnDeleteOrder.Enabled = _order != null && Session.Role != Roles.Staff
                && (_order.Status == "Pending" || _order.Status == "Cancelled") && _order.AmountPaid <= 0m;

            UpdateTotals();
            UpdateUnitLabel();

            if (_order == null)
            {
                lblOrderInfo.Text = "NEW ORDER\r\nNot saved yet";
                lblPaySummary.Text = "Save the order first, then record payments here.";
                lblProgress.Text = "Save the order first. Its progress is tracked here.";
                pnlPayEntry.Enabled = false;
                foreach (var b in new[] { btnStart, btnReady, btnComplete, btnCancelOrder }) b.Enabled = false;
                return;
            }

            decimal balance = _order.TotalAmount - _order.AmountPaid;
            lblOrderInfo.Text = _order.OrderNumber + "\r\nStatus: " + _order.Status + "\r\nPayment: " + _order.PaymentStatus;
            lblPaySummary.Text = "Total " + Peso + _order.TotalAmount.ToString("N2")
                + "     Paid " + Peso + _order.AmountPaid.ToString("N2")
                + "     Balance " + Peso + balance.ToString("N2") + "     [" + _order.PaymentStatus + "]";
            lblProgress.Text = _order.OrderNumber + " - " + _order.CustomerName + "\r\nCurrent status: " + _order.Status
                + (_order.CompletedAt.HasValue ? "  (completed " + _order.CompletedAt.Value.ToString("MMM dd, yyyy") + ")" : "");

            pnlPayEntry.Enabled = _order.Status != "Cancelled" && balance > 0m;
            numPayAmount.Value = Math.Min(numPayAmount.Maximum, Math.Max(0m, balance));

            var next = PrintPricing.NextStatuses(_order.Status);
            foreach (var b in new[] { btnStart, btnReady, btnComplete, btnCancelOrder })
                b.Enabled = next.Contains((string)b.Tag);
        }

        // =====================================================================
        //  Items & pricing preview
        // =====================================================================
        private PrintServiceDto SelectedService() { return cmbService.SelectedItem as PrintServiceDto; }
        private bool IsSqFtSelected()
        {
            var s = SelectedService();
            return s != null && s.PricingMethod == Lookups.PricingPerSqFt;
        }

        private void OnServiceChanged()
        {
            bool sq = IsSqFtSelected();
            numWidth.Enabled = sq && IsEditable();
            numHeight.Enabled = numWidth.Enabled;
            if (!sq) { numWidth.Value = 0; numHeight.Value = 0; }
            UpdateUnitLabel();
        }

        private void UpdateUnitLabel()
        {
            var s = SelectedService();
            if (s == null) { lblUnit.Text = ""; return; }
            decimal? w = s.PricingMethod == Lookups.PricingPerSqFt ? numWidth.Value : (decimal?)null;
            decimal? h = s.PricingMethod == Lookups.PricingPerSqFt ? numHeight.Value : (decimal?)null;
            decimal line = PrintPricing.LineTotal(s.PricingMethod, (int)numQty.Value, w, h, s.UnitPrice);
            lblUnit.Text = Peso + s.UnitPrice.ToString("N2") + " per " + s.UnitLabel + "\r\nLine total: " + Peso + line.ToString("N2");
        }

        private void ClearItemEntry()
        {
            cmbService.SelectedIndex = -1;
            txtSpec.Clear();
            numQty.Value = 1;
            numWidth.Value = 0;
            numHeight.Value = 0;
            lblUnit.Text = "";
        }

        private void btnAddItem_Click(object sender, EventArgs e)
        {
            var s = SelectedService();
            if (s == null) { UiHelper.Warn("Please select a service."); return; }

            decimal? w = null, h = null;
            if (s.PricingMethod == Lookups.PricingPerSqFt)
            {
                if (numWidth.Value <= 0 || numHeight.Value <= 0) { UiHelper.Warn("Enter the width and height (in feet) for " + s.Name + "."); return; }
                w = numWidth.Value; h = numHeight.Value;
            }

            int qty = (int)numQty.Value;
            _items.Add(new PrintOrderItemDto
            {
                PrintServiceId = s.Id,
                ServiceName = s.Name,
                Specification = txtSpec.Text.Trim(),
                Quantity = qty,
                Width = w,
                Height = h,
                UnitPrice = s.UnitPrice,
                LineTotal = PrintPricing.LineTotal(s.PricingMethod, qty, w, h, s.UnitPrice)
            });

            ClearItemEntry();
            UpdateTotals();
        }

        private void btnRemoveItem_Click(object sender, EventArgs e)
        {
            if (dgvItems.SelectedRows.Count == 0) { UiHelper.Warn("Select an item from the list first."); return; }
            var item = dgvItems.SelectedRows[0].DataBoundItem as PrintOrderItemDto;
            if (item != null) _items.Remove(item);
            UpdateTotals();
        }

        private void UpdateTotals()
        {
            decimal subtotal = _items.Sum(i => i.LineTotal);
            decimal discount = numDiscount.Value;
            lblSubtotal.Text = "Subtotal: " + Peso + subtotal.ToString("N2");
            lblTotal.Text = "Total: " + Peso + Math.Max(0m, subtotal - discount).ToString("N2");
        }

        // =====================================================================
        //  Save / delete
        // =====================================================================
        private PrintOrderDto ReadOrder()
        {
            if (cmbCustomer.SelectedValue == null) { UiHelper.Warn("Please select a customer."); return null; }
            if (_items.Count == 0) { UiHelper.Warn("Add at least one item to the order."); return null; }

            string fulfillment = cmbFulfillment.SelectedItem as string ?? "Pickup";
            if (fulfillment == "Delivery" && string.IsNullOrWhiteSpace(txtAddress.Text))
            { UiHelper.Warn("Enter the delivery address."); return null; }

            decimal subtotal = _items.Sum(i => i.LineTotal);
            if (numDiscount.Value > subtotal) { UiHelper.Warn("The discount cannot be more than the subtotal."); return null; }
            if (dtpDue.Checked && dtpDue.Value.Date < dtpOrder.Value.Date) { UiHelper.Warn("The due date cannot be earlier than the order date."); return null; }

            return new PrintOrderDto
            {
                SyncId = _order != null ? _order.SyncId : _newSyncId,
                CustomerId = (int)cmbCustomer.SelectedValue,
                OrderDate = dtpOrder.Value.Date,
                DueDate = dtpDue.Checked ? dtpDue.Value.Date : (DateTime?)null,
                FulfillmentMethod = fulfillment,
                DeliveryAddress = txtAddress.Text.Trim(),
                Notes = txtNotes.Text.Trim(),
                Discount = numDiscount.Value,
                Items = _items.ToList()          // prices are re-checked by the API
            };
        }

        private async Task RefreshConfirmedOrderAsync(int id)
        {
            txtSearch.Clear();
            cmbFilter.SelectedIndex = 0;
            try { await LoadOrdersAsync(id); }
            catch (Exception ex) { UiHelper.Warn("The order change was saved, but the list could not refresh. Use Refresh; do not repeat the change. " + ex.Message); }
        }

        private async void btnSave_Click(object sender, EventArgs e)
        {
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;
            var dto = ReadOrder();
            if (dto == null) return;
            try
            {
                PrintOrderDto saved;
                if (_order == null)
                    saved = await ApiClient.PostAsync<PrintOrderDto>("api/printorders", dto);
                else
                    saved = await ApiClient.PutAsync<PrintOrderDto>("api/printorders/" + _order.Id, dto);

                ShowOrder(saved);
                await RefreshConfirmedOrderAsync(saved.Id);
                UiHelper.Info("Order " + saved.OrderNumber + " saved.\r\nTotal: " + Peso + saved.TotalAmount.ToString("N2"));
                tabs.SelectedTab = tabPayment;
            }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        private async void btnDeleteOrder_Click(object sender, EventArgs e)
        {
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;
            if (_order == null) return;
            if (!UiHelper.Confirm("Delete order " + _order.OrderNumber + "?")) return;
            try
            {
                await ApiClient.DeleteAsync("api/printorders/" + _order.Id);
                StartNewOrder();
                await LoadOrdersAsync();
            }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        // =====================================================================
        //  Payment & progress
        // =====================================================================
        private async void btnPay_Click(object sender, EventArgs e)
        {
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;
            if (_order == null) { UiHelper.Warn("Save the order first."); return; }
            if (numPayAmount.Value <= 0) { UiHelper.Warn("Enter the payment amount."); return; }
            try
            {
                var updated = await ApiClient.PostAsync<PrintOrderDto>("api/printorders/" + _order.Id + "/payments",
                    new PaymentDto
                    {
                        Amount = numPayAmount.Value,
                        Method = cmbPayMethod.SelectedItem as string,
                        ReferenceNo = txtPayRef.Text.Trim()
                    });
                txtPayRef.Clear();
                ShowOrder(updated);
                await RefreshConfirmedOrderAsync(updated.Id);
                UiHelper.Info("Payment recorded. Payment status: " + updated.PaymentStatus + ".");
            }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        private async void StatusButton_Click(object sender, EventArgs e)
        {
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;
            if (_order == null) return;
            string target = (string)((Button)sender).Tag;
            if (!UiHelper.Confirm("Change " + _order.OrderNumber + " from '" + _order.Status + "' to '" + target + "'?")) return;
            try
            {
                var updated = await ApiClient.PostAsync<PrintOrderDto>("api/printorders/" + _order.Id + "/status",
                    new StatusChangeDto { Status = target });
                ShowOrder(updated);
                await RefreshConfirmedOrderAsync(updated.Id);
            }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }
    }
}
