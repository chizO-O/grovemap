using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Forms.Dialogs;
using iMPrints.WinForms.Models;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    /// <summary>User Management: Super Admin maintains platform admins; Admin/Owner maintains tenant users.</summary>
    public partial class UserManagementForm : Form
    {
        private readonly UserManagementModel _model = new UserManagementModel();
        private bool _busy, _loaded, _applyingFilter;

        public UserManagementForm()
        {
            InitializeComponent();
            TopLevel = false;
            FormBorderStyle = FormBorderStyle.None;
            Dock = DockStyle.Fill;
            ShowInTaskbar = false;
            UiTheme.StyleForm(this);
            UiTheme.StylePrimary(btnAdd);
            UiTheme.StyleSecondary(btnEdit);
            UiTheme.StyleDanger(btnDeactivate);
            UiTheme.StyleSecondary(btnRefresh);

            cboRole.Items.Add("All");
            foreach (var r in (Session.Role == "SuperAdmin" ? new[] { "SuperAdmin" } : Session.Tier == "Enterprise" ? new[] { "AdminOwner", "Manager", "Staff", "Branch" } : new[] { "AdminOwner", "Manager", "Staff" }))
                cboRole.Items.Add(r);
            cboRole.SelectedIndex = 0;

            GridHelper.EnsureColumns(dgv,
                new GridColumn("Id", "Id", "Id") { Width = 46, Fill = false },
                new GridColumn("Username", "Username", "Username") { Width = 130, Fill = false },
                new GridColumn("FullName", "Full name", "FullName"),
                new GridColumn("Role", "Role", "Role") { Width = 110, Fill = false },
                new GridColumn("Email", "Email", "Email") { Width = 180, Fill = false },
                new GridColumn("IsActive", "Active", "IsActive") { Width = 70, Fill = false },
                new GridColumn("TenantCode", "Tenant", "TenantCode") { Width = 100, Fill = false },
                new GridColumn("LastLoginAt", "Last login", "LastLoginAt") { Width = 140, Fill = false });
            if (Session.Tier == "Enterprise")
                GridHelper.EnsureColumns(dgv, new GridColumn("BranchName", "Branch", "BranchName") { Width = 130, Fill = false });
            UiTheme.StyleGrid(dgv);

            Load += async (s, e) => await LoadDataAsync();
            btnRefresh.Click += async (s, e) => await LoadDataAsync();
            btnAdd.Text = Session.Role == "SuperAdmin" ? "Add admin" : "Add employee";
            btnEdit.Text = Session.Role == "SuperAdmin" ? "Edit admin" : "Edit employee";
            btnAdd.Click += async (s, e) => await AddUserAsync();
            btnEdit.Click += async (s, e) => await EditUserAsync();
            btnDeactivate.Click += async (s, e) => await DeactivateAsync();
            dgv.SelectionChanged += (_, __) => UpdateActions();
            dgv.CellDoubleClick += async (s, e) => { if (e.RowIndex >= 0) await EditUserAsync(); };
            txtSearch.TextChanged += (s, e) => ApplyFilter();
            cboRole.SelectedIndexChanged += (s, e) => ApplyFilter();
            UpdateActions();
        }

        private void UpdateActions()
        {
            if (IsDisposed || Disposing) return;
            var selected = Selected;
            var isSelf = selected != null && string.Equals(selected.Username, Session.Username, StringComparison.OrdinalIgnoreCase);
            btnAdd.Enabled = !_busy;
            btnEdit.Enabled = !_busy && _loaded && selected != null;
            btnDeactivate.Enabled = !_busy && _loaded && selected != null && !isSelf;
            btnDeactivate.Text = selected?.IsActive == false ? "Activate" : "Deactivate";
            if (selected?.IsActive == false) UiTheme.StyleSuccess(btnDeactivate);
            else UiTheme.StyleDanger(btnDeactivate);
            btnRefresh.Enabled = !_busy;
            txtSearch.Enabled = cboRole.Enabled = !_busy;
            dgv.Enabled = !_busy;
        }

        private async Task LoadDataAsync(int? selectedId = null, string outcome = null, bool resetFilter = false)
        {
            if (_busy) return;
            _busy = true;
            UpdateActions();
            try { await ReloadRowsAsync(selectedId, outcome, resetFilter); }
            finally
            {
                _busy = false;
                UpdateActions();
            }
        }

        private async Task ReloadRowsAsync(int? selectedId, string outcome, bool resetFilter)
        {
            _loaded = false;
            if (IsDisposed || Disposing) return;
            lblStatus.Text = "Loading users…";
            try
            {
                var rows = await ApiClient.GetUsersAsync() ?? new System.Collections.Generic.List<UserManagementDto>();
                if (IsDisposed || Disposing) return;
                _model.Rows = rows;
                if (resetFilter)
                {
                    _applyingFilter = true;
                    try { txtSearch.Clear(); cboRole.SelectedIndex = 0; }
                    finally { _applyingFilter = false; }
                }
                _loaded = true;
                ApplyFilter(selectedId);
                lblStatus.Text = string.IsNullOrEmpty(outcome) ? CountText() :
                    outcome + (selectedId.HasValue && Selected?.Id != selectedId.Value ? " Refresh or check filters to locate the record." : " " + CountText());
            }
            catch (Exception ex)
            {
                if (IsDisposed || Disposing) return;
                lblStatus.Text = (string.IsNullOrEmpty(outcome) ? "Unable to load users. " : outcome + " Unable to refresh the list. ") +
                    (ex is ApiException ? ex.Message : "Check your API connection.") + " Click Refresh.";
            }
        }

        private string CountText() => $"{dgv.Rows.Count} of {_model.Rows.Count} user(s).";

        private void ApplyFilter(int? selectedId = null)
        {
            if (_applyingFilter || IsDisposed || Disposing) return;
            var q = _model.Rows.AsEnumerable();
            if (cboRole.SelectedItem is string role && role != "All") q = q.Where(u => u.Role == role);
            var search = txtSearch.Text.Trim();
            if (search.Length > 0)
                q = q.Where(u => (u.Username ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                              || (u.FullName ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                              || (u.BranchName ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
            GridHelper.BindList(dgv, q.ToList());
            if (selectedId.HasValue)
            {
                foreach (DataGridViewRow row in dgv.Rows)
                {
                    if (row.DataBoundItem is UserManagementDto user && user.Id == selectedId.Value)
                    {
                        dgv.CurrentCell = row.Cells[0];
                        row.Selected = true;
                        break;
                    }
                }
            }
            if (_loaded) lblStatus.Text = CountText();
            UpdateActions();
        }

        private UserManagementDto Selected =>
            dgv.SelectedRows.Count > 0 ? dgv.SelectedRows[0].DataBoundItem as UserManagementDto : null;

        private async Task AddUserAsync()
        {
            if (_busy) return;
            using var editor = new UserEditForm(null, true);
            if (editor.ShowDialog(this) == DialogResult.OK)
                await LoadDataAsync(editor.EditedId, "Account added successfully.", true);
        }

        private async Task EditUserAsync()
        {
            if (_busy || !_loaded) return;
            var u = Selected;
            if (u == null) return;
            using var editor = new UserEditForm(u, false);
            if (editor.ShowDialog(this) == DialogResult.OK)
                await LoadDataAsync(editor.EditedId, "Changes saved successfully.", true);
        }

        private async Task DeactivateAsync()
        {
            if (_busy || !_loaded) return;
            var u = Selected;
            if (u == null || string.Equals(u.Username, Session.Username, StringComparison.OrdinalIgnoreCase)) return;
            var action = u.IsActive ? "Deactivate" : "Activate";
            if (!UiHelper.Confirm($"{action} user {u.Username}?")) return;
            _busy = true;
            UpdateActions();
            try
            {
                if (u.IsActive) await ApiClient.DeactivateUserAsync(u.Id);
                else await ApiClient.PostAsync<object>("api/users/" + u.Id + "/activate", new { });
                await ReloadRowsAsync(u.Id, u.IsActive ? "Account deactivated." : "Account activated.", false);
            }
            catch (Exception ex)
            {
                if (!IsDisposed && !Disposing)
                {
                    lblStatus.Text = ex is ApiException ? ex.Message : "Could not confirm the account status. Refresh the list.";
                    UiHelper.Warn(lblStatus.Text);
                }
            }
            finally
            {
                _busy = false;
                UpdateActions();
            }
        }
    }
}
