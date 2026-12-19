using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Constants;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Validation;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    /// <summary>Follow-up Management - schedule follow-ups with due dates and mark them as done.</summary>
    public partial class FollowUpManagementForm : Form
    {
        private int _selectedId;
        private bool _binding;

        public FollowUpManagementForm()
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

        private async void FollowUpControl_Load(object sender, EventArgs e)
        {
            if (DesignMode) return;
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;
            cmbStatus.Items.AddRange(Lookups.FollowUpStatuses);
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
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        private async Task LoadDataAsync()
        {
            var items = await ApiClient.GetAsync<List<FollowUpDto>>("api/followups?search=" + Uri.EscapeDataString(txtSearch.Text.Trim()));
            _binding = true;
            try
            {
                dgvFollowUps.DataSource = new BindingList<FollowUpDto>(items);
                ConfigureGrid();
                dgvFollowUps.ClearSelection();
                ClearForm();
            }
            finally { _binding = false; }
        }

        private void ConfigureGrid()
        {
            if (dgvFollowUps.Columns.Count == 0) return;
            dgvFollowUps.Columns["Id"].Visible = false;
            dgvFollowUps.Columns["CustomerId"].Visible = false;
            dgvFollowUps.Columns["CustomerName"].HeaderText = "Customer";
            dgvFollowUps.Columns["Subject"].HeaderText = "Subject";
            dgvFollowUps.Columns["Notes"].HeaderText = "Notes";
            dgvFollowUps.Columns["Notes"].FillWeight = 180;
            dgvFollowUps.Columns["DueDate"].HeaderText = "Due Date";
            dgvFollowUps.Columns["DueDate"].DefaultCellStyle.Format = "MMM dd, yyyy";
            dgvFollowUps.Columns["Status"].HeaderText = "Status";
            dgvFollowUps.Columns["RecordedBy"].HeaderText = "Recorded By";

            // Overdue pending follow-ups are shown in red.
            foreach (DataGridViewRow row in dgvFollowUps.Rows)
            {
                var item = row.DataBoundItem as FollowUpDto;
                if (item != null && item.Status == "Pending" && item.DueDate.Date < DateTime.Today)
                    row.DefaultCellStyle.ForeColor = Color.Firebrick;
            }
        }

        private void ClearForm()
        {
            _selectedId = 0;
            cmbCustomer.SelectedIndex = -1;
            txtSubject.Clear();
            dtpDueDate.Value = DateTime.Today;
            cmbStatus.SelectedIndex = cmbStatus.Items.Count > 0 ? 0 : -1;   // Pending
            txtNotes.Clear();
            dgvFollowUps.ClearSelection();
        }

        private FollowUpDto ReadForm()
        {
            if (cmbCustomer.SelectedValue == null) { UiHelper.Warn("Please select a customer."); return null; }
            if (string.IsNullOrWhiteSpace(txtSubject.Text)) { UiHelper.Warn("Please enter a subject."); return null; }
            if (cmbStatus.SelectedIndex < 0) { UiHelper.Warn("Please select a status."); return null; }

            return new FollowUpDto
            {
                Id = _selectedId,
                CustomerId = (int)cmbCustomer.SelectedValue,
                Subject = txtSubject.Text.Trim(),
                Notes = txtNotes.Text.Trim(),
                DueDate = dtpDueDate.Value.Date,
                Status = cmbStatus.SelectedItem.ToString()
            };
        }

        private void dgvFollowUps_SelectionChanged(object sender, EventArgs e)
        {
            if (_binding) return;
            if (dgvFollowUps.SelectedRows.Count == 0)
            {
                if (_selectedId != 0) ClearForm();
                return;
            }
            var item = dgvFollowUps.SelectedRows[0].DataBoundItem as FollowUpDto;
            if (item == null) return;
            _selectedId = item.Id;
            cmbCustomer.SelectedValue = item.CustomerId;
            txtSubject.Text = item.Subject;
            dtpDueDate.Value = item.DueDate;
            cmbStatus.SelectedItem = item.Status;
            txtNotes.Text = item.Notes;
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
                await ApiClient.PostAsync<FollowUpDto>("api/followups", dto);
                UiHelper.Info("Follow-up scheduled.");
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
            if (_selectedId == 0) { UiHelper.Warn("Select a follow-up from the list first."); return; }
            var dto = ReadForm();
            if (dto == null || !UiHelper.ValidateInput(CrmInputValidation.Validate(dto))) return;
            try
            {
                await ApiClient.PutAsync("api/followups/" + _selectedId, dto);
                UiHelper.Info("Follow-up updated.");
                ClearForm();
                txtSearch.Clear();
                await LoadDataAsync();
            }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        private async void btnMarkDone_Click(object sender, EventArgs e)
        {
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;
            if (_selectedId == 0) { UiHelper.Warn("Select a follow-up from the list first."); return; }
            try
            {
                await ApiClient.PutAsync("api/followups/" + _selectedId + "/done", new object());
                ClearForm();
                await LoadDataAsync();
            }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        private async void btnDelete_Click(object sender, EventArgs e)
        {
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;
            if (_selectedId == 0) { UiHelper.Warn("Select a follow-up from the list first."); return; }
            if (!UiHelper.Confirm("Delete the selected follow-up?")) return;
            try
            {
                await ApiClient.DeleteAsync("api/followups/" + _selectedId);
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
