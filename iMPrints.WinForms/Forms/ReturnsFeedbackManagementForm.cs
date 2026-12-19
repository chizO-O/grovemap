using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Constants;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Validation;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    /// <summary>Returns &amp; Feedback Management - Returns, Complaints and Feedback (CRM main transactions).</summary>
    public partial class ReturnsFeedbackManagementForm : Form
    {
        private int _selectedId;
        private int? _linkedOrderId;
        private bool _binding;
        private readonly bool _loadFromApi;
        private List<FeedbackOrderDto> _orders = new List<FeedbackOrderDto>();

        private void BindOrders(int? selected = null)
        {
            int customer = cmbCustomer.SelectedValue is int id ? id : -1;
            var available = _orders.Where(o => o.CustomerId == customer &&
                (o.Id == _linkedOrderId || (o.Status != "Cancelled" && o.OrderDate.Date <= dtpDate.Value.Date))).ToList();
            bool previous = _binding;
            _binding = true;
            try
            {
                _order.DataSource = available;
                _order.SelectedIndex = -1;
                if (selected.HasValue && available.Any(o => o.Id == selected.Value))
                    _order.SelectedValue = selected.Value;
            }
            finally { _binding = previous; }
        }

        public ReturnsFeedbackManagementForm() : this(true) { }

        internal ReturnsFeedbackManagementForm(bool loadFromApi)
        {
            _loadFromApi = loadFromApi;
            InitializeComponent();
            txtSearch.KeyDown += (sender, args) =>
            {
                if (args.KeyCode == Keys.Enter) { args.SuppressKeyPress = true; btnSearch.PerformClick(); }
            };
            cmbType.Items.AddRange(Lookups.FeedbackTypes);
            cmbStatus.Items.AddRange(Lookups.FeedbackStatuses);
            cmbCustomer.SelectedValueChanged += (_, __) =>
            {
                if (_binding) return;
                BindOrders();
                UpdateOrderHint();
            };
            dtpDate.ValueChanged += (_, __) =>
            {
                if (_binding) return;
                BindOrders(_linkedOrderId ?? (_order.SelectedValue is int orderId ? (int?)orderId : null));
                UpdateOrderHint();
            };
            _order.SelectedValueChanged += (_, __) => { if (!_binding) UpdateOrderHint(); };

            TopLevel = false;
            FormBorderStyle = FormBorderStyle.None;
            Dock = DockStyle.Fill;
            ShowInTaskbar = false;
            ClearForm();
        }

        private async void ReturnsFeedbackControl_Load(object sender, EventArgs e)
        {
            if (DesignMode || !_loadFromApi) return;
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;
            try { await LoadDataAsync(); }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        private async Task LoadDataAsync()
        {
            string url = "api/returnsfeedback?search=" + Uri.EscapeDataString(txtSearch.Text.Trim());
            var customers = await ApiClient.GetAsync<List<CustomerLookupDto>>("api/customers/lookup");
            var orders = await ApiClient.GetAsync<List<FeedbackOrderDto>>("api/returnsfeedback/orders");
            var items = await ApiClient.GetAsync<List<ReturnFeedbackDto>>(url);
            BindData(customers, orders, items);
        }

        // All three data sets belong to the same workspace; never select a default order.
        internal void BindData(List<CustomerLookupDto> customers, List<FeedbackOrderDto> orders, List<ReturnFeedbackDto> items)
        {
            _binding = true;
            try
            {
                _orders = orders ?? new List<FeedbackOrderDto>();
                cmbCustomer.DataSource = customers ?? new List<CustomerLookupDto>();
                dgvRecords.DataSource = new BindingList<ReturnFeedbackDto>(items ?? new List<ReturnFeedbackDto>());
                ClearForm();
            }
            finally { _binding = false; }
        }

        private void ClearForm()
        {
            bool previous = _binding;
            _binding = true;
            try
            {
                _selectedId = 0;
                _linkedOrderId = null;
                cmbCustomer.SelectedIndex = -1;
                cmbCustomer.Enabled = true;
                _order.Enabled = false;
                cmbType.SelectedIndex = cmbType.Items.Count > 0 ? 0 : -1;
                cmbStatus.SelectedIndex = cmbStatus.Items.Count > 0 ? 0 : -1;
                txtSubject.Clear();
                dtpDate.MaxDate = DateTime.Today;
                dtpDate.Value = DateTime.Today;
                nudRating.Value = 0;
                txtDetails.Clear();
                BindOrders();
                UpdateRatingState();
                dgvRecords.ClearSelection();
                editorScroll.AutoScrollPosition = Point.Empty;
            }
            finally { _binding = previous; }
            UpdateOrderHint();
            UpdateActions();
        }

        private void UpdateActions()
        {
            btnAdd.Enabled = _selectedId == 0;
            btnUpdate.Enabled = btnDelete.Enabled = _selectedId != 0;
        }

        private void UpdateOrderHint()
        {
            if (lblOrderEvidence == null) return;
            bool hasCustomer = cmbCustomer.SelectedValue is int;
            _order.Enabled = hasCustomer && !_linkedOrderId.HasValue;
            if (_order.SelectedItem is FeedbackOrderDto order)
            {
                lblOrderEvidence.Text = order.OrderDate.Date > dtpDate.Value.Date
                    ? "Record date cannot precede the purchase order."
                    : order.Status == "Cancelled" ? "Linked purchase order was cancelled later."
                    : _linkedOrderId.HasValue ? "Saved purchase order (locked)." : "Purchase order selected.";
            }
            else if (_linkedOrderId.HasValue)
                lblOrderEvidence.Text = "Linked order unavailable in this workspace.";
            else if (!hasCustomer)
                lblOrderEvidence.Text = "Select a customer, then a purchase order.";
            else if (_order.Items.Count == 0)
                lblOrderEvidence.Text = "No eligible purchase orders on or before this date.";
            else
                lblOrderEvidence.Text = _selectedId == 0 ? "Choose the purchase order for this record." : "Confirm the original purchase order before updating.";
        }

        // Rating only applies to the "Feedback" type.
        private void UpdateRatingState()
        {
            bool isFeedback = cmbType.SelectedItem != null && cmbType.SelectedItem.ToString() == "Feedback";
            nudRating.Enabled = isFeedback;
            if (!isFeedback) nudRating.Value = 0;
        }

        private void cmbType_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateRatingState();
        }

        private ReturnFeedbackDto ReadForm()
        {
            if (cmbCustomer.SelectedValue == null) { UiHelper.Warn("Please select a customer."); return null; }
            if (!(_order.SelectedValue is int) || !(_order.SelectedItem is FeedbackOrderDto selectedOrder))
            { UiHelper.Warn("Select a valid purchase order."); return null; }
            if (selectedOrder.OrderDate.Date > dtpDate.Value.Date)
            { UiHelper.Warn("The record date cannot precede the purchase order."); return null; }
            if (cmbType.SelectedIndex < 0) { UiHelper.Warn("Please select a type."); return null; }
            if (string.IsNullOrWhiteSpace(txtSubject.Text)) { UiHelper.Warn("Please enter a subject."); return null; }
            if (cmbStatus.SelectedIndex < 0) { UiHelper.Warn("Please select a status."); return null; }

            return new ReturnFeedbackDto
            {
                Id = _selectedId,
                CustomerId = (int)cmbCustomer.SelectedValue,
                PrintOrderId = (int)_order.SelectedValue,
                Type = cmbType.SelectedItem.ToString(),
                Subject = txtSubject.Text.Trim(),
                Details = txtDetails.Text.Trim(),
                Rating = (int)nudRating.Value,
                Status = cmbStatus.SelectedItem.ToString(),
                DateRecorded = dtpDate.Value.Date
            };
        }

        private void dgvRecords_SelectionChanged(object sender, EventArgs e)
        {
            if (_binding) return;
            if (dgvRecords.SelectedRows.Count == 0)
            {
                if (_selectedId != 0) ClearForm();
                return;
            }
            var item = dgvRecords.SelectedRows[0].DataBoundItem as ReturnFeedbackDto;
            if (item == null) return;

            _binding = true;
            try
            {
                _selectedId = item.Id;
                _linkedOrderId = item.PrintOrderId;
                cmbCustomer.SelectedValue = item.CustomerId;
                cmbCustomer.Enabled = false;
                cmbType.SelectedItem = item.Type;
                txtSubject.Text = item.Subject;
                cmbStatus.SelectedItem = item.Status;
                dtpDate.MaxDate = item.DateRecorded.Date > DateTime.Today ? item.DateRecorded.Date : DateTime.Today;
                dtpDate.Value = item.DateRecorded.Date < dtpDate.MinDate ? dtpDate.MinDate : item.DateRecorded.Date;
                UpdateRatingState();
                nudRating.Value = Math.Min(nudRating.Maximum, Math.Max(nudRating.Minimum, item.Rating));
                txtDetails.Text = item.Details;
                BindOrders(item.PrintOrderId);
                editorScroll.AutoScrollPosition = Point.Empty;
            }
            finally { _binding = false; }
            UpdateOrderHint();
            if (item.PrintOrderId.HasValue)
            {
                lblOrderEvidence.Text = _order.SelectedValue is int
                    ? item.OrderLinkStatus == "Verified" ? "Verified purchase order (locked)." : item.OrderLinkStatus + " (locked)."
                    : "Linked order unavailable in this workspace.";
            }
            UpdateActions();
        }

        private async void btnSearch_Click(object sender, EventArgs e)
        {
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;
            try { await LoadDataAsync(); }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        private async void btnRefresh_Click(object sender, EventArgs e)
        {
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;
            try
            {
                txtSearch.Clear();
                await LoadDataAsync();
            }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        private async void btnAdd_Click(object sender, EventArgs e)
        {
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;
            if (_selectedId != 0) { UiHelper.Warn("Clear the selected record before adding a new one."); return; }
            var dto = ReadForm();
            if (dto == null || !UiHelper.ValidateInput(CrmInputValidation.Validate(dto))) return;
            try
            {
                await ApiClient.PostAsync<ReturnFeedbackDto>("api/returnsfeedback", dto);
                UiHelper.Info("Record saved.");
                ClearForm();
                txtSearch.Clear();
                await LoadDataAsync();
            }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        private async void btnUpdate_Click(object sender, EventArgs e)
        {
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;
            if (_selectedId == 0) { UiHelper.Warn("Select a record from the list first."); return; }
            var dto = ReadForm();
            if (dto == null || !UiHelper.ValidateInput(CrmInputValidation.Validate(dto))) return;
            try
            {
                await ApiClient.PutAsync("api/returnsfeedback/" + _selectedId, dto);
                UiHelper.Info("Record updated.");
                ClearForm();
                txtSearch.Clear();
                await LoadDataAsync();
            }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        private async void btnDelete_Click(object sender, EventArgs e)
        {
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;
            if (_selectedId == 0) { UiHelper.Warn("Select a record from the list first."); return; }
            if (!UiHelper.Confirm("Delete the selected record?")) return;
            try
            {
                await ApiClient.DeleteAsync("api/returnsfeedback/" + _selectedId);
                ClearForm();
                await LoadDataAsync();
            }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            ClearForm();
        }
    }
}
