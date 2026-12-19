using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Constants;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Validation;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    /// <summary>Inquiry Management - one of the CRM main transactions (data collection).</summary>
    public partial class InquiryManagementForm : Form
    {
        private int _selectedId;
        private bool _binding;

        public InquiryManagementForm()
        {
            InitializeComponent();
            txtSearch.KeyDown += (sender, args) =>
            {
                if (args.KeyCode == Keys.Enter) { args.SuppressKeyPress = true; btnSearch.PerformClick(); }
            };
            TopLevel = false;
            FormBorderStyle = FormBorderStyle.None;
            Dock = DockStyle.Fill;
            ShowInTaskbar = false;
        }

        private async void InquiryControl_Load(object sender, EventArgs e)
        {
            if (DesignMode) return;
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;

            cmbService.Items.AddRange(Lookups.ServiceTypes);
            cmbStatus.Items.AddRange(Lookups.InquiryStatuses);
            ClearForm();

            try
            {
                var customers = await ApiClient.GetAsync<List<CustomerLookupDto>>("api/customers/lookup");
                cmbCustomer.DisplayMember = "FullName";
                cmbCustomer.ValueMember = "Id";
                cmbCustomer.DataSource = customers;
                cmbCustomer.SelectedIndex = -1;
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                UiHelper.ShowError(ex);
            }
        }

        private async Task LoadDataAsync()
        {
            string url = "api/inquiries?search=" + Uri.EscapeDataString(txtSearch.Text.Trim());
            var items = await ApiClient.GetAsync<List<InquiryDto>>(url);

            _binding = true;
            try
            {
                dgvInquiries.DataSource = new BindingList<InquiryDto>(items);
                ConfigureGrid();
                dgvInquiries.ClearSelection();
                ClearForm();
            }
            finally { _binding = false; }
        }

        private void ConfigureGrid()
        {
            if (dgvInquiries.Columns.Count == 0) return;

            dgvInquiries.Columns["Id"].Visible = false;
            dgvInquiries.Columns["CustomerId"].Visible = false;
            dgvInquiries.Columns["CustomerName"].HeaderText = "Customer";
            dgvInquiries.Columns["ServiceRequested"].HeaderText = "Service Requested";
            dgvInquiries.Columns["InquiryDate"].HeaderText = "Inquiry Date";
            dgvInquiries.Columns["InquiryDate"].DefaultCellStyle.Format = "MMM dd, yyyy";
            dgvInquiries.Columns["Description"].HeaderText = "Description";
            dgvInquiries.Columns["Description"].FillWeight = 220;
            dgvInquiries.Columns["Status"].HeaderText = "Status";
            dgvInquiries.Columns["RecordedBy"].HeaderText = "Recorded By";
        }

        private void ClearForm()
        {
            _selectedId = 0;
            cmbCustomer.SelectedIndex = -1;
            cmbService.SelectedIndex = -1;
            cmbStatus.SelectedIndex = cmbStatus.Items.Count > 0 ? 0 : -1;
            dtpDate.Value = DateTime.Today;
            txtDescription.Clear();
            dgvInquiries.ClearSelection();
        }

        private InquiryDto ReadForm()
        {
            if (cmbCustomer.SelectedValue == null) { UiHelper.Warn("Please select a customer."); return null; }
            if (cmbService.SelectedIndex < 0) { UiHelper.Warn("Please select the service requested."); return null; }
            if (cmbStatus.SelectedIndex < 0) { UiHelper.Warn("Please select a status."); return null; }

            return new InquiryDto
            {
                Id = _selectedId,
                CustomerId = (int)cmbCustomer.SelectedValue,
                ServiceRequested = cmbService.SelectedItem.ToString(),
                InquiryDate = dtpDate.Value.Date,
                Description = txtDescription.Text.Trim(),
                Status = cmbStatus.SelectedItem.ToString()
            };
        }

        private void dgvInquiries_SelectionChanged(object sender, EventArgs e)
        {
            if (_binding) return;
            if (dgvInquiries.SelectedRows.Count == 0)
            {
                if (_selectedId != 0) ClearForm();
                return;
            }
            var item = dgvInquiries.SelectedRows[0].DataBoundItem as InquiryDto;
            if (item == null) return;

            _selectedId = item.Id;
            cmbCustomer.SelectedValue = item.CustomerId;
            cmbService.SelectedItem = item.ServiceRequested;
            cmbStatus.SelectedItem = item.Status;
            dtpDate.Value = item.InquiryDate;
            txtDescription.Text = item.Description;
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
            if (_selectedId != 0) { UiHelper.Warn("Click Clear before adding a new record. Use Update for the selected record."); return; }
            var dto = ReadForm();
            if (dto == null || !UiHelper.ValidateInput(CrmInputValidation.Validate(dto))) return;
            try
            {
                await ApiClient.PostAsync<InquiryDto>("api/inquiries", dto);
                UiHelper.Info("Inquiry saved.");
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
            if (_selectedId == 0) { UiHelper.Warn("Select an inquiry from the list first."); return; }
            var dto = ReadForm();
            if (dto == null || !UiHelper.ValidateInput(CrmInputValidation.Validate(dto))) return;
            try
            {
                await ApiClient.PutAsync("api/inquiries/" + _selectedId, dto);
                UiHelper.Info("Inquiry updated.");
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
            if (_selectedId == 0) { UiHelper.Warn("Select an inquiry from the list first."); return; }
            if (!UiHelper.Confirm("Delete the selected inquiry?")) return;
            try
            {
                await ApiClient.DeleteAsync("api/inquiries/" + _selectedId);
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
