using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Security;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    public sealed class PolicyManagementForm : Form
    {
        private readonly TextBox terms = DocumentBox(), privacy = DocumentBox(), scope = DocumentBox();
        private readonly Label status = new Label { Dock = DockStyle.Top, Height = 86, Padding = new Padding(12, 6, 12, 6) };
        private readonly Button publish = new Button { Text = "Publish new version", AutoSize = true };
        private readonly Button acknowledge = new Button { Text = "Acknowledge current policy", AutoSize = true };
        private readonly Button history = new Button { Text = "Published versions", AutoSize = true };
        private readonly Button receipts = new Button { Text = "Acknowledgements", AutoSize = true };
        private readonly Button refresh = new Button { Text = "Refresh", AutoSize = true };
        private PolicyDto current;
        private bool busy;
        private readonly bool platform = Session.Role == Roles.SuperAdmin;
        private readonly bool owner = Session.Role == Roles.AdminOwner;

        public PolicyManagementForm()
        {
            TopLevel = false; FormBorderStyle = FormBorderStyle.None; Dock = DockStyle.Fill;
            UiTheme.StyleForm(this);
            var title = new Label { Text = "Terms & Privacy", Font = new Font("Segoe UI", 17, FontStyle.Bold), Height = 52, Dock = DockStyle.Top, Padding = new Padding(12, 12, 0, 0) };
            var tabs = new TabControl { Dock = DockStyle.Fill };
            void Add(string name, TextBox box) { var page = new TabPage(name); page.Controls.Add(box); tabs.TabPages.Add(page); }
            Add("Terms & conditions", terms); Add("Privacy notice", privacy);
            if (!platform) Add("My subscription access", scope);
            var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(12, 10, 8, 8), WrapContents = true };
            actions.Controls.Add(refresh);
            if (platform) { actions.Controls.Add(publish); actions.Controls.Add(history); actions.Controls.Add(receipts); UiTheme.StylePrimary(publish); }
            if (owner) { actions.Controls.Add(acknowledge); UiTheme.StylePrimary(acknowledge); }
            foreach (var button in new[] { refresh, publish, history, receipts, acknowledge }) UiTheme.PadToolbarButton(button);
            Controls.Add(tabs); Controls.Add(actions); Controls.Add(status); Controls.Add(title);
            terms.ReadOnly = privacy.ReadOnly = true; scope.ReadOnly = true;
            publish.Enabled = acknowledge.Enabled = history.Enabled = receipts.Enabled = false;
            Load += async (_, __) => await Reload();
            refresh.Click += async (_, __) => { if (!platform || current?.CanWrite != true ||
                (terms.Text == current.Terms && privacy.Text == current.Privacy) || UiHelper.Confirm("Reload published text and discard any unsaved edits?")) await Reload(); };
            publish.Click += async (_, __) => await Run(async () =>
            {
                if (!UiHelper.Confirm("Publish these terms and privacy notice as a new immutable version? Tenants must review and acknowledge this version separately.")) return;
                await ApiClient.PostAsync<PolicyDto>("api/policies", new PolicyPublishDto { Terms = terms.Text, Privacy = privacy.Text });
                await LoadCurrent();
            });
            acknowledge.Click += async (_, __) => await Run(async () =>
            {
                if (current == null || current.Version <= 0 || !UiHelper.Confirm("I have reviewed both the terms and the privacy notice and acknowledge this version for my tenant.")) return;
                await ApiClient.PostAsync<object>($"api/policies/{current.Version}/acknowledge", new { });
                await LoadCurrent();
            });
            history.Click += async (_, __) => await Run(async () =>
            {
                var all = await ApiClient.GetAsync<List<PolicyDto>>("api/policies/history");
                using var dialog = new Form { Text = "Published policy history", Size = new Size(820, 620), StartPosition = FormStartPosition.CenterParent };
                var list = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList };
                var display = DocumentBox(); display.ReadOnly = true;
                var showReceipts = new Button { Dock = DockStyle.Bottom, Text = "View acknowledgements for this revision", Height = 36 };
                foreach (var p in all) list.Items.Add($"Version {p.Version} • {p.PublishedAtUtc:u} • {p.PublishedBy}");
                list.SelectedIndexChanged += (_, __) => { if (list.SelectedIndex >= 0) { var p = all[list.SelectedIndex]; display.Text = "TERMS\r\n\r\n" + p.Terms + "\r\n\r\nPRIVACY\r\n\r\n" + p.Privacy; } };
                showReceipts.Click += async (_, __) => { try { if (list.SelectedIndex >= 0) await ShowReceipts(all[list.SelectedIndex].Version, dialog); } catch (Exception ex) { UiHelper.ShowError(ex); } };
                dialog.Controls.Add(display); dialog.Controls.Add(showReceipts); dialog.Controls.Add(list);
                if (all.Count > 0) list.SelectedIndex = 0; else display.Text = "No published versions.";
                dialog.ShowDialog(this);
            });
            receipts.Click += async (_, __) => await Run(async () => { if (current != null && current.Version > 0) await ShowReceipts(current.Version, this); });
        }

        private static TextBox DocumentBox() => new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, WordWrap = true, Font = new Font("Segoe UI", 10.5f), MaxLength = 50000 };
        private Task Reload() => Run(LoadCurrent);
        private async Task Run(Func<Task> action)
        {
            if (busy) return;
            busy = true; refresh.Enabled = publish.Enabled = acknowledge.Enabled = history.Enabled = receipts.Enabled = false;
            try { await action(); }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    status.Text = "Policy request could not be completed. " + (ex is ApiException ? ex.Message : "Refresh to check connectivity.");
                    current = null;
                    terms.ReadOnly = privacy.ReadOnly = true;
                }
            }
            finally
            {
                busy = false;
                if (!IsDisposed)
                {
                    bool writable = current?.CanWrite == true;
                    refresh.Enabled = true; publish.Enabled = platform && writable; history.Enabled = platform && writable;
                    receipts.Enabled = platform && writable && current.Version > 0;
                    acknowledge.Enabled = owner && writable && current.Version > 0 && !current.AcknowledgedAtUtc.HasValue;
                    terms.ReadOnly = privacy.ReadOnly = !platform || !writable;
                }
            }
        }
        private async Task LoadCurrent()
        {
            var v = await ApiClient.GetAsync<PolicyDto>("api/policies");
            if (IsDisposed) return;
            current = v; terms.Text = v.Terms; privacy.Text = v.Privacy;
            terms.ReadOnly = privacy.ReadOnly = !platform || !v.CanWrite;
            if (!v.CanWrite)
                status.Text = v.StoreMode + (v.CachedAtUtc.HasValue ? $" · Cached {v.CachedAtUtc:u}" : "") + "\r\n" + v.Notice;
            else status.Text = v.StoreMode + " | " + (v.Version == 0 ? (platform ? "Unpublished sample draft — review and publish before use." : "No policy published yet.") :
                $"Published version {v.Version} • {v.PublishedAtUtc:u} • {v.PublishedBy}" + (platform ? " | Edit text to publish another version." :
                    v.AcknowledgedAtUtc.HasValue ? $"\r\nAcknowledged by {v.AcknowledgedBy} on {v.AcknowledgedAtUtc:u}" : "\r\nAwaiting tenant owner acknowledgement."));
            scope.Text = $"Subscription: {v.Tier}\r\nRole: {Session.Role}\r\n\r\nAvailable modules:\r\n" + string.Join("\r\n", v.Modules.Select(m => "• " + m));
        }
        private static async Task ShowReceipts(int version, IWin32Window parent)
        {
            var rows = await ApiClient.GetAsync<List<PolicyAcknowledgementDto>>($"api/policies/{version}/acknowledgements");
            using var dialog = new Form { Text = $"Policy v{version} — tenant acknowledgements", Size = new Size(740, 360), StartPosition = FormStartPosition.CenterParent };
            var grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoGenerateColumns = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            grid.DataSource = rows.Select(r => new { Tenant = r.TenantCode, r.Company, Status = r.AcceptedAtUtc.HasValue ? "Acknowledged" : "Pending", r.AcceptedBy, AcceptedUTC = r.AcceptedAtUtc }).ToList();
            UiTheme.StyleGrid(grid); dialog.Controls.Add(grid); dialog.ShowDialog(parent);
        }
    }
}
