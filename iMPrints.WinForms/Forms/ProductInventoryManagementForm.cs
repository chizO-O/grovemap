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
    /// Product &amp; Inventory Management.
    /// Full CRUD (Create / Read / Update / Delete) against api/inventory.
    /// </summary>
    public partial class ProductInventoryManagementForm : Form
    {
        private int _selectedId;
        private bool _binding;

        public ProductInventoryManagementForm()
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

        private async void InventoryControl_Load(object sender, EventArgs e)
        {
            if (DesignMode) return;
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;

            cmbCategory.Items.AddRange(new object[] { "Paper", "Ink", "Consumable", "Other" });
            cmbUnit.Items.AddRange(new object[] { "pc", "ream", "sheet", "carton", "bottle", "litre" });
            if (cmbCategory.Items.Count > 0) cmbCategory.SelectedIndex = 0;
            if (cmbUnit.Items.Count > 0) cmbUnit.SelectedIndex = 0;
            ClearForm();

            try { await LoadDataAsync(); }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        private async Task LoadDataAsync()
        {
            var items = await ApiClient.GetAsync<List<InventoryItemDto>>("api/inventory?search=" + Uri.EscapeDataString(txtSearch.Text.Trim()));

            _binding = true;
            try
            {
                GridHelper.BindList(dgvInventory, items);
                ConfigureGrid();
                ClearForm();
            }
            finally { _binding = false; }
        }

        private void ConfigureGrid()
        {
            if (dgvInventory.Columns.Count == 0) return;

            Hide("Id");
            Header("ItemCode", "Item Code");
            Header("Name", "Name");
            Header("Category", "Category");
            Header("Unit", "Unit");
            Header("UnitPrice", "Unit Price");
            Header("QuantityOnHand", "On Hand");
            Header("ReorderLevel", "Reorder At");

            Format("UnitPrice", "N2");
            Format("QuantityOnHand", "N2");
            Format("ReorderLevel", "N2");
        }

        private void Hide(string name)
        {
            if (dgvInventory.Columns[name] != null) dgvInventory.Columns[name].Visible = false;
        }

        private void Header(string name, string text)
        {
            if (dgvInventory.Columns[name] != null) dgvInventory.Columns[name].HeaderText = text;
        }

        private void Format(string name, string format)
        {
            if (dgvInventory.Columns[name] != null)
                dgvInventory.Columns[name].DefaultCellStyle.Format = format;
        }

        private void ClearForm()
        {
            _selectedId = 0;
            txtItemCode.Clear();
            txtName.Clear();
            numUnitPrice.Value = 0m;
            numQuantity.Value = 0m;
            numReorder.Value = 0m;
            if (cmbCategory.Items.Count > 0) cmbCategory.SelectedIndex = 0;
            if (cmbUnit.Items.Count > 0) cmbUnit.SelectedIndex = 0;
            dgvInventory.ClearSelection();
        }

        private InventoryItemDto ReadForm()
        {
            if (string.IsNullOrWhiteSpace(txtItemCode.Text))
            {
                UiHelper.Warn("Please enter the item code.");
                return null;
            }
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                UiHelper.Warn("Please enter the item name.");
                return null;
            }

            return new InventoryItemDto
            {
                Id = _selectedId,
                ItemCode = txtItemCode.Text.Trim(),
                Name = txtName.Text.Trim(),
                Category = cmbCategory.SelectedItem == null ? "Consumable" : cmbCategory.SelectedItem.ToString(),
                Unit = cmbUnit.SelectedItem == null ? "pc" : cmbUnit.SelectedItem.ToString(),
                UnitPrice = numUnitPrice.Value,
                QuantityOnHand = numQuantity.Value,
                ReorderLevel = numReorder.Value
            };
        }

        private void dgvInventory_SelectionChanged(object sender, EventArgs e)
        {
            if (_binding) return;
            if (dgvInventory.SelectedRows.Count == 0)
            {
                if (_selectedId != 0) ClearForm();
                return;
            }

            var item = dgvInventory.SelectedRows[0].DataBoundItem as InventoryItemDto;
            if (item == null) return;

            _selectedId = item.Id;
            txtItemCode.Text = item.ItemCode;
            txtName.Text = item.Name;
            SelectCombo(cmbCategory, item.Category);
            SelectCombo(cmbUnit, item.Unit);
            numUnitPrice.Value = Clamp(item.UnitPrice, numUnitPrice);
            numQuantity.Value = Clamp(item.QuantityOnHand, numQuantity);
            numReorder.Value = Clamp(item.ReorderLevel, numReorder);
        }

        private static void SelectCombo(ComboBox combo, string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            int index = combo.FindStringExact(value);
            if (index >= 0) combo.SelectedIndex = index;
        }

        private static decimal Clamp(decimal value, NumericUpDown control)
        {
            if (value < control.Minimum) return control.Minimum;
            if (value > control.Maximum) return control.Maximum;
            return value;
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
                await ApiClient.PostAsync<InventoryItemDto>("api/inventory", dto);
                UiHelper.Info("Inventory item created.");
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
            if (_selectedId == 0) { UiHelper.Warn("Select an inventory item from the list first."); return; }

            var dto = ReadForm();
            if (dto == null || !UiHelper.ValidateInput(CrmInputValidation.Validate(dto))) return;

            try
            {
                await ApiClient.PutAsync("api/inventory/" + _selectedId, dto);
                UiHelper.Info("Inventory item updated.");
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
            if (_selectedId == 0) { UiHelper.Warn("Select an inventory item from the list first."); return; }
            if (!UiHelper.Confirm("Delete the selected inventory item? This cannot be undone.")) return;

            try
            {
                await ApiClient.DeleteAsync("api/inventory/" + _selectedId);
                UiHelper.Info("Inventory item deleted.");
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
