using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Validation;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    /// <summary>Customer Management - one central customer record shared by all modules.</summary>
    public partial class CustomerManagementForm : Form
    {
        private int _selectedId;
        private bool _binding;
        private bool _hasLegacyName, _hasLegacyAddress;
        private readonly bool _loadFromApi;

        public CustomerManagementForm() : this(true) { }

        internal CustomerManagementForm(bool loadFromApi)
        {
            _loadFromApi = loadFromApi;
            InitializeComponent();
            txtSearch.KeyDown += (sender, args) =>
            {
                if (args.KeyCode == Keys.Enter) { args.SuppressKeyPress = true; btnSearch.PerformClick(); }
            };
            TopLevel = false;
            FormBorderStyle = FormBorderStyle.None;
            Dock = DockStyle.Fill;
            ShowInTaskbar = false;
            ClearForm();
        }

        private async void CustomerControl_Load(object sender, EventArgs e)
        {
            if (DesignMode || !_loadFromApi) return;
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;
            try { await LoadDataAsync(); }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        private async Task LoadDataAsync()
        {
            var items = await ApiClient.GetAsync<List<CustomerDto>>("api/customers?search=" + Uri.EscapeDataString(txtSearch.Text.Trim()));
            _binding = true;
            try
            {
                dgvCustomers.DataSource = new BindingList<CustomerDto>(items);
                dgvCustomers.ClearSelection();
                ClearForm();
            }
            finally { _binding = false; }
        }

        private TextBox[] NameFields => new[] { txtFirstName, txtMiddleName, txtLastName, txtSuffix };
        private TextBox[] AddressFields => new[] { txtHouseUnit, txtStreetName, txtBarangay, txtCity, txtProvince, txtPostalCode, txtCountry };

        private void UpdateEditorState()
        {
            if (txtCountry == null || btnAdd == null) return;
            foreach (var field in NameFields)
                field.Enabled = !(_hasLegacyName && chkKeepLegacyName.Checked);
            foreach (var field in AddressFields)
                field.Enabled = !(_hasLegacyAddress && chkKeepLegacyAddress.Checked);
            btnAdd.Enabled = _selectedId == 0;
            btnUpdate.Enabled = btnDelete.Enabled = _selectedId != 0;
        }

        private void ClearForm()
        {
            _selectedId = 0;
            _hasLegacyName = _hasLegacyAddress = false;
            foreach (var input in NameFields) input.Clear();
            foreach (var input in AddressFields) input.Clear();
            txtEmail.Clear();
            txtPhone.Clear();
            txtLegacyName.Clear();
            txtLegacyAddress.Clear();
            chkKeepLegacyName.Checked = chkKeepLegacyAddress.Checked = false;
            legacyNameRow.Visible = legacyAddressRow.Visible = false;
            dgvCustomers.ClearSelection();
            editorScroll.AutoScrollPosition = System.Drawing.Point.Empty;
            UpdateEditorState();
        }

        private CustomerDto ReadForm() => new CustomerDto
        {
            Id = _selectedId,
            FirstName = txtFirstName.Text.Trim(),
            MiddleName = txtMiddleName.Text.Trim(),
            LastName = txtLastName.Text.Trim(),
            Suffix = txtSuffix.Text.Trim(),
            Email = txtEmail.Text.Trim(),
            Phone = txtPhone.Text.Trim(),
            HouseUnit = txtHouseUnit.Text.Trim(),
            StreetName = txtStreetName.Text.Trim(),
            Barangay = txtBarangay.Text.Trim(),
            City = txtCity.Text.Trim(),
            Province = txtProvince.Text.Trim(),
            PostalCode = txtPostalCode.Text.Trim(),
            Country = txtCountry.Text.Trim(),
            KeepLegacyName = _hasLegacyName && chkKeepLegacyName.Checked,
            KeepLegacyAddress = _hasLegacyAddress && chkKeepLegacyAddress.Checked
        };

        private void dgvCustomers_SelectionChanged(object sender, EventArgs e)
        {
            if (_binding || txtCountry == null) return;
            if (dgvCustomers.SelectedRows.Count == 0)
            {
                if (_selectedId != 0) ClearForm();
                return;
            }
            var item = dgvCustomers.SelectedRows[0].DataBoundItem as CustomerDto;
            if (item == null) return;
            _selectedId = item.Id;
            _hasLegacyName = item.KeepLegacyName;
            _hasLegacyAddress = item.KeepLegacyAddress;
            txtFirstName.Text = item.FirstName ?? "";
            txtMiddleName.Text = item.MiddleName ?? "";
            txtLastName.Text = item.LastName ?? "";
            txtSuffix.Text = item.Suffix ?? "";
            txtEmail.Text = item.Email ?? "";
            txtPhone.Text = item.Phone ?? "";
            txtHouseUnit.Text = item.HouseUnit ?? "";
            txtStreetName.Text = item.StreetName ?? "";
            txtBarangay.Text = item.Barangay ?? "";
            txtCity.Text = item.City ?? "";
            txtProvince.Text = item.Province ?? "";
            txtPostalCode.Text = item.PostalCode ?? "";
            txtCountry.Text = item.Country ?? "";
            txtLegacyName.Text = item.LegacyFullName ?? "";
            txtLegacyAddress.Text = item.LegacyAddress ?? "";
            legacyNameRow.Visible = chkKeepLegacyName.Checked = _hasLegacyName;
            legacyAddressRow.Visible = chkKeepLegacyAddress.Checked = _hasLegacyAddress;
            editorScroll.AutoScrollPosition = System.Drawing.Point.Empty;
            UpdateEditorState();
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
            try { txtSearch.Clear(); await LoadDataAsync(); }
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
                await ApiClient.PostAsync<CustomerDto>("api/customers", dto);
                UiHelper.Info("Customer saved.");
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
            if (_selectedId == 0) { UiHelper.Warn("Select a customer from the list first."); return; }
            var dto = ReadForm();
            if (dto == null || !UiHelper.ValidateInput(CrmInputValidation.Validate(dto))) return;
            if (_hasLegacyAddress && !dto.KeepLegacyAddress &&
                Array.TrueForAll(AddressFields, field => string.IsNullOrWhiteSpace(field.Text)) &&
                !UiHelper.Confirm("Replace the original address with an empty address?")) return;
            try
            {
                await ApiClient.PutAsync("api/customers/" + _selectedId, dto);
                UiHelper.Info("Customer updated.");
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
            if (_selectedId == 0) { UiHelper.Warn("Select a customer from the list first."); return; }
            if (!UiHelper.Confirm("Delete the selected customer?")) return;
            try
            {
                await ApiClient.DeleteAsync("api/customers/" + _selectedId);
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
