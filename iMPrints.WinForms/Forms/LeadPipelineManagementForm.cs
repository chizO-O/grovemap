using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Constants;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Validation;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    /// <summary>Lead &amp; Pipeline Management - New, Contacted, Interested, Converted, Lost.</summary>
    public partial class LeadPipelineManagementForm : Form
    {
        private int _selectedId;
        private bool _binding;

        public LeadPipelineManagementForm()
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

        private async void LeadControl_Load(object sender, EventArgs e)
        {
            if (DesignMode) return;
            using var operation = UiOperationScope.TryBegin(this);
            if (operation == null) return;
            cmbSource.Items.AddRange(Lookups.LeadSources);
            cmbStage.Items.AddRange(Lookups.LeadStages);
            cmbService.Items.AddRange(Lookups.ServiceTypes);
            ClearForm();
            try { await LoadDataAsync(); }
            catch (Exception ex) { UiHelper.ShowError(ex); }
        }

        private async Task LoadDataAsync()
        {
            var items = await ApiClient.GetAsync<List<LeadDto>>("api/leads?search=" + Uri.EscapeDataString(txtSearch.Text.Trim()));
            _binding = true;
            try
            {
                dgvLeads.DataSource = new BindingList<LeadDto>(items);
                ConfigureGrid();
                dgvLeads.ClearSelection();
                ClearForm();
            }
            finally { _binding = false; }

            // Pipeline summary: how many leads are in each stage (of the rows shown)
            lblSummary.Text = string.Join("   |   ",
                Lookups.LeadStages.Select(s => s + ": " + items.Count(i => i.Stage == s)));
        }

        private void ConfigureGrid()
        {
            if (dgvLeads.Columns.Count == 0) return;
            dgvLeads.Columns["Id"].Visible = false;
            dgvLeads.Columns["FullName"].HeaderText = "Lead Name";
            dgvLeads.Columns["Contact"].HeaderText = "Contact";
            dgvLeads.Columns["ServiceInterest"].HeaderText = "Service Interest";
            dgvLeads.Columns["Source"].HeaderText = "Lead Source";
            dgvLeads.Columns["Stage"].HeaderText = "Pipeline Stage";
            dgvLeads.Columns["Notes"].HeaderText = "Notes";
            dgvLeads.Columns["Notes"].FillWeight = 200;
            dgvLeads.Columns["DateAdded"].HeaderText = "Date Added";
            dgvLeads.Columns["DateAdded"].DefaultCellStyle.Format = "MMM dd, yyyy";
            dgvLeads.Columns["RecordedBy"].HeaderText = "Recorded By";
        }

        private void ClearForm()
        {
            _selectedId = 0;
            txtLeadName.Clear();
            txtContact.Clear();
            cmbService.SelectedIndex = -1;
            cmbSource.SelectedIndex = -1;
            cmbStage.SelectedIndex = cmbStage.Items.Count > 0 ? 0 : -1;   // new leads start at "New"
            txtNotes.Clear();
            dgvLeads.ClearSelection();
        }

        private LeadDto ReadForm()
        {
            if (string.IsNullOrWhiteSpace(txtLeadName.Text)) { UiHelper.Warn("Please enter the lead's name."); return null; }
            if (cmbService.SelectedIndex < 0) { UiHelper.Warn("Please select the service of interest."); return null; }
            if (cmbSource.SelectedIndex < 0) { UiHelper.Warn("Please select the lead source."); return null; }
            if (cmbStage.SelectedIndex < 0) { UiHelper.Warn("Please select the pipeline stage."); return null; }

            return new LeadDto
            {
                Id = _selectedId,
                FullName = txtLeadName.Text.Trim(),
                Contact = txtContact.Text.Trim(),
                ServiceInterest = cmbService.SelectedItem.ToString(),
                Source = cmbSource.SelectedItem.ToString(),
                Stage = cmbStage.SelectedItem.ToString(),
                Notes = txtNotes.Text.Trim()
            };
        }

        private void dgvLeads_SelectionChanged(object sender, EventArgs e)
        {
            if (_binding) return;
            if (dgvLeads.SelectedRows.Count == 0)
            {
                if (_selectedId != 0) ClearForm();
                return;
            }
            var item = dgvLeads.SelectedRows[0].DataBoundItem as LeadDto;
            if (item == null) return;
            _selectedId = item.Id;
            txtLeadName.Text = item.FullName;
            txtContact.Text = item.Contact;
            cmbService.SelectedItem = item.ServiceInterest;
            cmbSource.SelectedItem = item.Source;
            cmbStage.SelectedItem = item.Stage;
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
                await ApiClient.PostAsync<LeadDto>("api/leads", dto);
                UiHelper.Info("Lead saved.");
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
            if (_selectedId == 0) { UiHelper.Warn("Select a lead from the list first."); return; }
            var dto = ReadForm();
            if (dto == null || !UiHelper.ValidateInput(CrmInputValidation.Validate(dto))) return;
            try
            {
                await ApiClient.PutAsync("api/leads/" + _selectedId, dto);
                UiHelper.Info("Lead updated.");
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
            if (_selectedId == 0) { UiHelper.Warn("Select a lead from the list first."); return; }
            if (!UiHelper.Confirm("Delete the selected lead?")) return;
            try
            {
                await ApiClient.DeleteAsync("api/leads/" + _selectedId);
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
