using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Security;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms.Dialogs
{
    public partial class UserEditForm : Form
    {
        public UserCreateDto CreateDto { get; private set; }
        public UserUpdateDto UpdateDto { get; private set; }
        public int EditedId { get; private set; }
        private readonly UserManagementDto _existing;
        private readonly bool _isNew;
        private readonly bool _enterprise;
        private readonly bool _selfEdit;
        private readonly Func<Task<List<BranchDto>>> _loadBranches;
        private readonly Func<UserCreateDto, Task<UserManagementDto>> _create;
        private readonly Func<int, UserUpdateDto, Task> _update;
        private bool _loadingBranches, _branchesReady, _saving;
        private bool needsBranch => BranchScopePolicy.RequiresAssignedBranch(Session.Tier, cboRole.Text);

        public UserEditForm(UserManagementDto existing, bool isNew) : this(existing, isNew,
            () => ApiClient.GetAsync<List<BranchDto>>("api/branches/workspace"),
            ApiClient.CreateUserAsync, ApiClient.UpdateUserAsync) { }

        // The regression harness uses the same form and save flow with a controlled service.
        internal UserEditForm(UserManagementDto existing, bool isNew,
            Func<Task<List<BranchDto>>> loadBranches, Func<UserCreateDto, Task<UserManagementDto>> create,
            Func<int, UserUpdateDto, Task> update)
        {
            if (!isNew && existing == null) throw new ArgumentNullException(nameof(existing));
            _existing = existing;
            _isNew = isNew;
            _enterprise = TenantTiers.Normalize(Session.Tier) == TenantTiers.Enterprise;
            _selfEdit = !_isNew && string.Equals(existing.Username, Session.Username, StringComparison.OrdinalIgnoreCase);
            _loadBranches = loadBranches ?? throw new ArgumentNullException(nameof(loadBranches));
            _create = create ?? throw new ArgumentNullException(nameof(create));
            _update = update ?? throw new ArgumentNullException(nameof(update));

            InitializeComponent();
            UiTheme.StyleForm(this);
            UiTheme.StylePrimary(btnSave);
            UiTheme.StyleSecondary(btnCancel);
            UiTheme.StyleSecondary(btnRetryBranches);

            var account = Session.Role == Roles.SuperAdmin ? "platform admin" : "employee";
            Text = _isNew ? "Add " + account : "Edit " + account;
            lblTitle.Text = _isNew ? "Add " + account : "Edit " + account + " — " + _existing.Username;
            btnSave.Text = _isNew ? "Add " + account : "Save changes";
            lblUsername.Text = "Username *";
            lblFullName.Text = "Full name *";
            lblRole.Text = "Role *";
            lblEmail.Text = "Email";
            lblPassword.Text = _isNew ? "Password *" : "New password";
            chkActive.Text = _isNew ? "New account starts active" : "Active account";

            var roles = Session.Role == Roles.SuperAdmin
                ? new[] { Roles.SuperAdmin }
                : _enterprise ? new[] { Roles.AdminOwner, Roles.Manager, Roles.Staff, Roles.Branch }
                    : new[] { Roles.AdminOwner, Roles.Manager, Roles.Staff };
            cboRole.Items.AddRange(roles);
            if (_isNew)
            {
                chkActive.Checked = true;
                if (roles.Length == 1) cboRole.SelectedIndex = 0;
            }
            else
            {
                txtUsername.Text = existing.Username;
                txtUsername.ReadOnly = true;
                txtFullName.Text = existing.FullName;
                cboRole.SelectedItem = existing.Role;
                txtEmail.Text = existing.Email;
                chkActive.Checked = existing.IsActive;
                EditedId = existing.Id;
            }

            if (!_enterprise)
            {
                table.RowStyles[5].Height = 0;
                lblBranch.Visible = branchEditor.Visible = false;
                ClientSize = new Size(ClientSize.Width, ClientSize.Height - 40);
            }
            else
            {
                btnRetryBranches.Click += async (s, e) => await LoadBranchesAsync();
                Shown += async (s, e) => await LoadBranchesAsync();
            }
            cboRole.SelectedIndexChanged += (s, e) =>
            {
                RefreshBranchState();
                ShowGuidance();
            };
            btnSave.Click += async (s, e) => await SaveAsync();
            FormClosing += (s, e) => { if (_saving && DialogResult != DialogResult.OK) e.Cancel = true; };
            RefreshControls();
            ShowGuidance();
        }

        private async Task LoadBranchesAsync()
        {
            if (!_enterprise || _loadingBranches || _saving) return;
            var selected = cboBranch.SelectedItem is BranchDto branch ? (int?)branch.Id : _existing?.BranchId;
            _loadingBranches = true;
            _branchesReady = false;
            RefreshBranchState();
            ShowGuidance();
            try
            {
                var branches = (await _loadBranches() ?? new List<BranchDto>()).Where(b => b.IsActive).ToList();
                if (IsDisposed || Disposing) return;
                cboBranch.DisplayMember = "Name";
                cboBranch.ValueMember = "Id";
                cboBranch.DataSource = branches;
                cboBranch.SelectedIndex = -1; // Never assign a branch by default.
                if (selected.HasValue && branches.Any(b => b.Id == selected.Value))
                    cboBranch.SelectedValue = selected.Value;
                _branchesReady = true;
                ShowGuidance();
            }
            catch (Exception ex)
            {
                if (IsDisposed || Disposing) return;
                cboBranch.DataSource = null;
                ShowError(ex is ApiException ? ex.Message + " Use Reload to try again." : "Could not load active branches. Use Reload to try again.");
            }
            finally
            {
                _loadingBranches = false;
                if (!IsDisposed && !Disposing)
                {
                    RefreshBranchState();
                    if (_branchesReady) ShowGuidance();
                }
            }
        }

        private void RefreshBranchState()
        {
            if (!_enterprise) return;
            lblBranch.Text = needsBranch ? "Branch *" : "Branch";
            btnRetryBranches.Enabled = !_loadingBranches && !_saving;
            cboBranch.Enabled = !_saving && needsBranch && _branchesReady && !_loadingBranches;
            btnSave.Enabled = !_saving && (!needsBranch || (_branchesReady && cboBranch.Items.Count > 0));
        }

        private void RefreshControls()
        {
            table.Enabled = !_saving;
            cboRole.Enabled = !_saving && !_selfEdit && cboRole.Items.Count > 1;
            chkActive.Enabled = !_saving && !_isNew && !_selfEdit;
            txtUsername.Enabled = !_saving;
            btnCancel.Enabled = !_saving;
            btnSave.Enabled = !_saving;
            UseWaitCursor = _saving;
            RefreshBranchState();
        }

        private void ShowGuidance()
        {
            if (_saving) return;
            if (_enterprise && needsBranch)
            {
                if (_loadingBranches) { ShowStatus("Loading active branches…"); return; }
                if (!_branchesReady) { ShowStatus("Select an active branch after loading the branch list. Use Reload if needed."); return; }
                if (cboBranch.Items.Count == 0) { ShowError("No active branches available. Create or activate one in Branch Management, then reload."); return; }
                ShowStatus("Select the employee's assigned branch. Fields marked * are required.");
                return;
            }
            ShowStatus(_enterprise && cboRole.Text == Roles.AdminOwner
                ? "Owner accounts have access to all branches. No branch assignment is required."
                : _isNew ? "Fields marked * are required. Password must have at least 8 characters."
                : "Leave the new password blank to keep the current password.");
        }

        private void ShowStatus(string text) { lblError.ForeColor = UiTheme.TextMuted; lblError.Text = text; }
        private void ShowError(string text) { lblError.ForeColor = Color.Firebrick; lblError.Text = text; }
        private bool Invalid(Control input, string message)
        {
            ShowError(message);
            if (input.CanFocus) input.Focus();
            return false;
        }

        private bool ValidateInput(out int? branch)
        {
            branch = null;
            if (string.IsNullOrWhiteSpace(txtUsername.Text)) return Invalid(txtUsername, "Username is required.");
            if (string.IsNullOrWhiteSpace(txtFullName.Text)) return Invalid(txtFullName, "Full name is required.");
            if (cboRole.SelectedIndex < 0) return Invalid(cboRole, "Choose the employee's role.");
            if ((_isNew || txtPassword.Text.Length > 0) &&
                (string.IsNullOrWhiteSpace(txtPassword.Text) || txtPassword.Text.Length < 8))
                return Invalid(txtPassword, "Password must contain at least 8 characters.");
            if (needsBranch)
            {
                if (!_branchesReady || _loadingBranches) return Invalid(btnRetryBranches, "Load the active branches before saving.");
                if (!(cboBranch.SelectedItem is BranchDto selected) || !selected.IsActive)
                    return Invalid(cboBranch, "Select an active branch for this employee.");
                branch = selected.Id;
            }
            return true;
        }

        private async Task SaveAsync()
        {
            if (_saving || !ValidateInput(out int? branch)) return;
            _saving = true;
            btnSave.Text = _isNew ? "Adding…" : "Saving…";
            RefreshControls();
            ShowStatus(_isNew ? "Creating the account. Please wait…" : "Saving changes. Please wait…");
            try
            {
                if (_isNew)
                {
                    CreateDto = new UserCreateDto
                    {
                        BranchId = branch, Username = txtUsername.Text.Trim(), FullName = txtFullName.Text.Trim(),
                        Password = txtPassword.Text, Role = cboRole.Text, Email = txtEmail.Text.Trim()
                    };
                    var created = await _create(CreateDto);
                    if (created == null || created.Id <= 0)
                        throw new ApiException("The server did not confirm the new account. Refresh the user list before retrying.");
                    EditedId = created.Id;
                }
                else
                {
                    UpdateDto = new UserUpdateDto
                    {
                        BranchId = branch, FullName = txtFullName.Text.Trim(), Role = cboRole.Text,
                        Email = txtEmail.Text.Trim(), IsActive = chkActive.Checked,
                        NewPassword = txtPassword.Text.Length == 0 ? null : txtPassword.Text
                    };
                    await _update(EditedId, UpdateDto);
                }
                if (IsDisposed || Disposing) return;
                txtPassword.Clear();
                DialogResult = DialogResult.OK; // Only after server confirmation.
                Close();
            }
            catch (ApiException ex)
            {
                if (!IsDisposed && !Disposing) ShowError(ex.StatusCode.HasValue ? ex.Message
                    : ex.Message + " Cancel this dialog and refresh the user list before retrying if the request may have completed.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.GetType().Name + " during employee save.");
                if (!IsDisposed && !Disposing) ShowError("Could not confirm the save. Your entries are still here. Refresh the user list before retrying.");
            }
            finally
            {
                _saving = false;
                if (CreateDto != null) CreateDto.Password = null;
                if (UpdateDto != null) UpdateDto.NewPassword = null;
                if (!IsDisposed && !Disposing)
                {
                    // Keep input and the validation/API error after a failed save.
                    btnSave.Text = _isNew ? (Session.Role == Roles.SuperAdmin ? "Add platform admin" : "Add employee") : "Save changes";
                    RefreshControls();
                }
            }
        }
    }
}
