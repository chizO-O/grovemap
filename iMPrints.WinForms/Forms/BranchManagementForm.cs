using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    public partial class BranchManagementForm : Form
    {
        private readonly Button add = new Button { Text = "Add branch", Width = 118, Height = 34 };
        private readonly Button edit = new Button { Text = "Edit branch", Width = 118, Height = 34 };
        private readonly Button reconcile = new Button { Text = "Assign legacy records", Width = 174, Height = 34 };
        public BranchManagementForm()
        {
            InitializeComponent();
            TopLevel = false;
            FormBorderStyle = FormBorderStyle.None;
            Dock = DockStyle.Fill;
            ShowInTaskbar = false;
            Controls.Remove(btnRefresh);
            var actions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(8), WrapContents = false };
            btnRefresh.Dock = DockStyle.None; btnRefresh.Size = new Size(100, 34);
            actions.Controls.AddRange(new Control[]{add, edit, reconcile, btnRefresh});
            Controls.Add(actions); actions.BringToFront();
            UiTheme.StylePrimary(add); UiTheme.StyleSecondary(edit); UiTheme.StyleSecondary(reconcile); UiTheme.StyleSecondary(btnRefresh);
            GridHelper.EnsureColumns(dgvBranches,
                new GridColumn("Code", "Code", "Code") { Width = 90, Fill = false },
                new GridColumn("Name", "Branch name", "Name"),
                new GridColumn("Address", "Address", "Address"),
                new GridColumn("EmployeeCount", "Active staff", "EmployeeCount") { Width = 90, Fill = false },
                new GridColumn("CustomerCount", "Customers", "CustomerCount") { Width = 85, Fill = false },
                new GridColumn("OrderCount", "Orders", "OrderCount") { Width = 75, Fill = false },
                new GridColumn("IsActive", "Active", "IsActive") { Width = 65, Fill = false });
            UiTheme.StyleGrid(dgvBranches);
            add.Click += async (s,e) => await EditAsync(null);
            edit.Click += async (s,e) => { if (dgvBranches.SelectedRows.Count == 0) { UiHelper.Warn("Select a branch."); return; } await EditAsync(dgvBranches.SelectedRows[0].DataBoundItem as BranchDto); };
            reconcile.Click += async (s,e) => await ReconcileAsync();
        }

        private async void BranchManagementForm_Load(object sender, EventArgs e) => await LoadAsync();
        private async void Refresh_Click(object sender, EventArgs e) => await LoadAsync();

        private async Task LoadAsync()
        {
            try
            {
                var rows = await ApiClient.GetAsync<List<BranchDto>>("api/branches");
                if (!IsDisposed) GridHelper.BindList(dgvBranches, rows);
            }
            catch (ApiException ex) { UiHelper.Warn(ex.Message); }
        }

        private async Task EditAsync(BranchDto existing)
        {
            using var dialog = new Form { Text = existing == null ? "Add branch" : "Edit branch",
                ClientSize = new Size(480, 255), StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
            var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, Padding = new Padding(14) };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 5; i++) table.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            var code = new TextBox { Text = existing?.Code ?? "", MaxLength = 30, Dock = DockStyle.Fill };
            var name = new TextBox { Text = existing?.Name ?? "", MaxLength = 150, Dock = DockStyle.Fill };
            var address = new TextBox { Text = existing?.Address ?? "", MaxLength = 250, Dock = DockStyle.Fill };
            var active = new CheckBox { Text = "Active branch", Checked = existing?.IsActive ?? true, Enabled = existing != null, AutoSize = true };
            var save = new Button { Text = "Save branch", Dock = DockStyle.Fill };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Dock = DockStyle.Fill };
            void AddRow(int row, string label, Control input) { table.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft },0,row); table.Controls.Add(input,1,row); }
            AddRow(0,"Code *",code); AddRow(1,"Name *",name); AddRow(2,"Address",address); table.Controls.Add(active,1,3);
            table.Controls.Add(cancel,0,4); table.Controls.Add(save,1,4);
            dialog.Controls.Add(table); dialog.CancelButton = cancel; UiTheme.StyleForm(dialog); UiTheme.StylePrimary(save); UiTheme.StyleSecondary(cancel);
            save.Click += async (s,e) =>
            {
                if (string.IsNullOrWhiteSpace(code.Text) || string.IsNullOrWhiteSpace(name.Text)) { UiHelper.Warn("Code and name are required."); return; }
                save.Enabled = false;
                try
                {
                    var dto = new BranchDto { Code = code.Text, Name = name.Text, Address = address.Text, IsActive = active.Checked };
                    if (existing == null) await ApiClient.PostAsync<BranchDto>("api/branches", dto);
                    else await ApiClient.PutAsync("api/branches/" + existing.Id, dto);
                    // A renamed or deactivated current branch must be chosen again.
                    if (existing != null && Session.WorkspaceBranchId == existing.Id)
                    {
                        Session.WorkspaceBranchId = null;
                        Session.WorkspaceBranchName = null;
                        Session.WorkspaceAllBranches = false;
                        (TopLevelControl as MainForm)?.UpdateWorkspaceButton();
                    }
                    dialog.DialogResult = DialogResult.OK; dialog.Close();
                }
                catch (ApiException ex) { UiHelper.Warn(ex.Message); }
                finally { if (!save.IsDisposed) save.Enabled = true; }
            };
            if (dialog.ShowDialog(this) == DialogResult.OK) await LoadAsync();
        }

        private async Task ReconcileAsync()
        {
            if (dgvBranches.SelectedRows.Count == 0 || !(dgvBranches.SelectedRows[0].DataBoundItem is BranchDto target) || !target.IsActive)
            { UiHelper.Warn("Select the active destination branch first."); return; }
            try
            {
                var rows = await ApiClient.GetAsync<List<LegacyBranchRecordDto>>("api/branches/unassigned");
                using var dialog = new Form { Text = "Assign unassigned records to " + target.Name,
                    ClientSize = new Size(730,440), StartPosition = FormStartPosition.CenterParent };
                var grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true };
                GridHelper.EnsureColumns(grid,new GridColumn("Kind","Type","Kind"){Width=100,Fill=false},
                    new GridColumn("Id","ID","Id"){Width=65,Fill=false},new GridColumn("Name","Record","Name"));
                GridHelper.BindList(grid,rows); UiTheme.StyleGrid(grid);
                var hint = new Label { Text = "Assign only verified ownership. Customer-linked transactions follow confirmed customer ownership.", Dock = DockStyle.Top, Height = 40, Padding = new Padding(10) };
                var apply = new Button { Text = "Assign selected record", Dock = DockStyle.Bottom, Height = 38 };
                dialog.Controls.Add(grid); dialog.Controls.Add(hint); dialog.Controls.Add(apply);
                UiTheme.StyleForm(dialog); UiTheme.StylePrimary(apply);
                apply.Click += async (s,e) =>
                {
                    if (grid.SelectedRows.Count == 0 || !(grid.SelectedRows[0].DataBoundItem is LegacyBranchRecordDto row)) return;
                    if (!UiHelper.Confirm("Confirm verified assignment of " + row.Kind + " #" + row.Id + " to " + target.Name + "?")) return;
                    apply.Enabled = false;
                    try
                    {
                        await ApiClient.PostAsync<object>("api/branches/" + target.Id + "/assign", row);
                        rows = await ApiClient.GetAsync<List<LegacyBranchRecordDto>>("api/branches/unassigned");
                        GridHelper.BindList(grid,rows);
                    }
                    catch (ApiException ex) { UiHelper.Warn(ex.Message); }
                    finally { if (!apply.IsDisposed) apply.Enabled = true; }
                };
                dialog.ShowDialog(this);
                await LoadAsync();
            }
            catch (ApiException ex) { UiHelper.Warn(ex.Message); }
        }
    }
}
