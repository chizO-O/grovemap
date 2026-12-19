using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Validation;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    /// <summary>
    /// Equipment Management.
    /// Full CRUD (Create / Read / Update / Delete) against api/equipment.
    /// </summary>
    public partial class EquipmentManagementForm : Form
    {
        private int _selectedId;
        private bool _binding;

        public EquipmentManagementForm()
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

            UiTheme.Polish(this);
            UiTheme.StylePrimary(btnAdd);
            UiTheme.StyleSuccess(btnUpdate);
            UiTheme.StyleDanger(btnDelete);
            UiTheme.StyleSecondary(btnClear);
            UiTheme.StyleSecondary(btnRefresh);
            if (Session.Role == "Staff")
                btnAdd.Enabled = btnUpdate.Enabled = btnDelete.Enabled = false;
        }

        private async void EquipmentControl_Load(object sender, EventArgs e)
        {
            if (DesignMode) return;
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;

            cmbType.Items.AddRange(new object[] { "Printer", "Copier", "Cutter", "Laminator" });
            cmbStatus.Items.AddRange(new object[] { "Operational", "Down", "Maintenance", "Retired" });
            if (cmbType.Items.Count > 0) cmbType.SelectedIndex = 0;
            if (cmbStatus.Items.Count > 0) cmbStatus.SelectedIndex = 0;
            ClearForm();

            try { await LoadDataAsync(); }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        private async Task LoadDataAsync()
        {
            var items = await ApiClient.GetAsync<List<EquipmentDto>>("api/equipment?search=" + Uri.EscapeDataString(txtSearch.Text.Trim()));

            _binding = true;
            try
            {
                GridHelper.BindList(dgvEquipment, items);
                ConfigureGrid();
                ClearForm();
            }
            finally { _binding = false; }
        }

        private void ConfigureGrid()
        {
            if (dgvEquipment.Columns.Count == 0) return;

            Hide("Id");
            Header("EquipmentCode", "Equipment Code");
            Header("Name", "Name");
            Header("Type", "Type");
            Header("Model", "Model");
            Header("Status", "Status");
            Header("NextMaintenanceDue", "Next Maintenance");

            Format("NextMaintenanceDue", "d");
        }

        private void Hide(string name)
        {
            if (dgvEquipment.Columns[name] != null) dgvEquipment.Columns[name].Visible = false;
        }

        private void Header(string name, string text)
        {
            if (dgvEquipment.Columns[name] != null) dgvEquipment.Columns[name].HeaderText = text;
        }

        private void Format(string name, string format)
        {
            if (dgvEquipment.Columns[name] != null)
                dgvEquipment.Columns[name].DefaultCellStyle.Format = format;
        }

        private void ClearForm()
        {
            _selectedId = 0;
            txtEquipmentCode.Clear();
            txtName.Clear();
            txtModel.Clear();
            if (cmbType.Items.Count > 0) cmbType.SelectedIndex = 0;
            if (cmbStatus.Items.Count > 0) cmbStatus.SelectedIndex = 0;
            dtpNextMaintenance.Checked = false;
            dgvEquipment.ClearSelection();
        }

        private EquipmentDto ReadForm()
        {
            if (string.IsNullOrWhiteSpace(txtEquipmentCode.Text))
            {
                UiHelper.Warn("Please enter the equipment code.");
                return null;
            }
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                UiHelper.Warn("Please enter the equipment name.");
                return null;
            }

            return new EquipmentDto
            {
                Id = _selectedId,
                EquipmentCode = txtEquipmentCode.Text.Trim(),
                Name = txtName.Text.Trim(),
                Type = cmbType.SelectedItem == null ? "Printer" : cmbType.SelectedItem.ToString(),
                Model = txtModel.Text.Trim(),
                Status = cmbStatus.SelectedItem == null ? "Operational" : cmbStatus.SelectedItem.ToString(),
                NextMaintenanceDue = dtpNextMaintenance.Checked
                    ? (DateTime?)dtpNextMaintenance.Value.Date
                    : null
            };
        }

        private void dgvEquipment_SelectionChanged(object sender, EventArgs e)
        {
            if (_binding) return;
            if (dgvEquipment.SelectedRows.Count == 0)
            {
                if (_selectedId != 0) ClearForm();
                return;
            }

            var item = dgvEquipment.SelectedRows[0].DataBoundItem as EquipmentDto;
            if (item == null) return;

            _selectedId = item.Id;
            txtEquipmentCode.Text = item.EquipmentCode;
            txtName.Text = item.Name;
            txtModel.Text = item.Model;
            SelectCombo(cmbType, item.Type);
            SelectCombo(cmbStatus, item.Status);

            dtpNextMaintenance.Checked = item.NextMaintenanceDue.HasValue;
            if (item.NextMaintenanceDue.HasValue)
                dtpNextMaintenance.Value = item.NextMaintenanceDue.Value;
        }

        private static void SelectCombo(ComboBox combo, string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            int index = combo.FindStringExact(value);
            if (index >= 0) combo.SelectedIndex = index;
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
            try { txtSearch.Clear(); ClearForm(); await LoadDataAsync(); }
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
                await ApiClient.PostAsync<EquipmentDto>("api/equipment", dto);
                UiHelper.Info("Equipment created.");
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
            if (_selectedId == 0) { UiHelper.Warn("Select equipment from the list first."); return; }

            var dto = ReadForm();
            if (dto == null || !UiHelper.ValidateInput(CrmInputValidation.Validate(dto))) return;

            try
            {
                await ApiClient.PutAsync("api/equipment/" + _selectedId, dto);
                UiHelper.Info("Equipment updated.");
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
            if (_selectedId == 0) { UiHelper.Warn("Select equipment from the list first."); return; }
            if (!UiHelper.Confirm("Delete the selected equipment? This cannot be undone.")) return;

            try
            {
                await ApiClient.DeleteAsync("api/equipment/" + _selectedId);
                UiHelper.Info("Equipment deleted.");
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
