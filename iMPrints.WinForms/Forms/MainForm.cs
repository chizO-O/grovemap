using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using iMPrints.Domain.Security;
using iMPrints.WinForms.Forms.Components;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    public partial class MainForm : Form
    {
        private Button _workspaceButton;
        private bool _choosingBranch;
        private bool _fittingSidebar;
        private readonly Dictionary<string, SidebarItem> _items = new Dictionary<string, SidebarItem>();

        public bool LoggedOut { get; private set; }

        public MainForm()
        {
            InitializeComponent();
            FormClosing += (sender, e) => { if (e.CloseReason == CloseReason.UserClosing && !UiOperationScope.CanNavigate()) e.Cancel = true; };
        }

        private async void MainForm_Load(object sender, EventArgs e)
        {
            UiTheme.StyleForm(this);

            // ---- blue sidebar (reference: Medcare dashboard) ----
            pnlSidebar.Width = 210; MinimumSize=new Size(940,560);
            pnlSidebar.BackColor = UiTheme.Sidebar;
            flowSidebar.BackColor = UiTheme.Sidebar;
            flowSidebar.Padding = new Padding(12, 6, 12, 6);
            flowSidebar.AutoScroll = false;
            sidebarViewport.BackColor = UiTheme.Sidebar;
            pnlSidebar.AutoScroll = false;
            pnlContent.AutoScroll = false;
            AutoScroll = false;
            lblBrand.Height = 66; lblBrand.TextAlign=ContentAlignment.MiddleLeft; lblBrand.Padding=new Padding(22,0,0,0);
            lblBrand.BackColor = UiTheme.Sidebar;
            lblBrand.ForeColor = Color.White;
            lblBrand.Font = new Font("Segoe UI Semibold", 16F);

            // ---- top bar blends into the page; title on the left, user + log out on the right ----
            pnlTop.Height = 76;
            pnlTop.BackColor = UiTheme.Canvas;
            pnlContent.BackColor = UiTheme.Canvas;

            lblModuleTitle.Dock = DockStyle.None;
            lblModuleTitle.Font = new Font("Segoe UI Semibold", 18F);
            lblModuleTitle.ForeColor = UiTheme.TextPrimary;
            lblModuleTitle.BackColor = Color.Transparent;

            lblUser.Dock = DockStyle.None;
            lblUser.TextAlign = ContentAlignment.MiddleLeft;
            lblUser.ForeColor = UiTheme.TextMuted;
            lblUser.Font = new Font("Segoe UI", 9.5F);
            lblUser.BackColor = Color.Transparent;

            btnLogout.Dock = DockStyle.None;
            btnLogout.Text = "Log out";
            btnLogout.FlatStyle = FlatStyle.Flat;
            btnLogout.FlatAppearance.BorderSize = 0;
            btnLogout.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 214, 220);
            btnLogout.BackColor = Color.FromArgb(255, 232, 236);
            btnLogout.ForeColor = UiTheme.Danger;
            btnLogout.Font = new Font("Segoe UI Semibold", 9.5F);
            btnLogout.UseVisualStyleBackColor = false;
            btnLogout.Size = new Size(100, 38);

            pnlTop.Resize += (s, args) => LayoutTopBar();
            pnlTop.Paint += PaintAvatar;

            lblUser.Text = (Session.FullName ?? Session.Username) + "\r\n" + Session.Company +
                           "  |  " + TenantTiers.Label(Session.Tier) + " plan";

            sidebarViewport.SizeChanged += (s, args) => FitSidebar();
            sidebarScroll.ValueChanged += (s, args) => flowSidebar.Top = -sidebarScroll.Value;
            sidebarViewport.MouseWheel += SidebarMouseWheel;
            flowSidebar.MouseWheel += SidebarMouseWheel;
            BuildSidebar();
            LayoutTopBar();
            if (Session.Tier == TenantTiers.Enterprise)
            {
                _workspaceButton = new Button
                {
                    Dock = DockStyle.Top, Height = 52, Text = "Choose branch",
                    TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 8, 0),
                    BackColor = UiTheme.Sidebar, ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI Semibold", 10F)
                };
                _workspaceButton.FlatAppearance.BorderSize = 0;
                pnlSidebar.Controls.Add(_workspaceButton);
                pnlSidebar.Controls.SetChildIndex(_workspaceButton, 1);
                pnlSidebar.Controls.SetChildIndex(sidebarViewport, 0);
                pnlSidebar.Controls.SetChildIndex(lblBrand, 2);
                _workspaceButton.Enabled = Session.Role == Roles.AdminOwner;
                _workspaceButton.Click += async (s, args) => await ChooseWorkspaceAsync();
                if (Session.AssignedBranchId.HasValue)
                {
                    try
                    {
                        var rows = await ApiClient.GetAsync<List<iMPrints.Domain.Dtos.BranchDto>>("api/branches/workspace");
                        Session.WorkspaceBranchName = rows.FirstOrDefault()?.Name ?? Session.WorkspaceBranchName;
                    }
                    catch (ApiException ex) { UiHelper.Warn(ex.Message); }
                }
                UpdateWorkspaceButton();
            }
            FitSidebar();
            ShowHome();
        }

        internal void UpdateWorkspaceButton()
        {
            if (_workspaceButton == null) return;
            _workspaceButton.Text = Session.WorkspaceBranchId.HasValue
                ? "Branch: " + Session.WorkspaceBranchName + (Session.Role == Roles.AdminOwner ? "  ▾" : "")
                : Session.WorkspaceAllBranches ? "All branches (reports)  ▾" : "Choose branch  ▾";
        }

        private async System.Threading.Tasks.Task<bool> ChooseWorkspaceAsync(bool allowAll = true)
        {
            if (!UiOperationScope.CanNavigate()) return false;
            if (_choosingBranch || Session.Role != Roles.AdminOwner) return false;
            _choosingBranch = true;
            try
            {
                var branches = await ApiClient.GetAsync<List<iMPrints.Domain.Dtos.BranchDto>>("api/branches/workspace");
                if (branches.Count == 0) { UiHelper.Warn("Create an active branch in Branch Management first."); return false; }
                if (allowAll)
                    branches.Insert(0, new iMPrints.Domain.Dtos.BranchDto { Id = 0, Name = "All branches — reports and legacy evidence" });
                using var picker = new Form { Text = "Select branch workspace", Width = 430, Height = 190,
                    StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog,
                    MaximizeBox = false, MinimizeBox = false };
                var label = new Label { Text = "Select the branch to work in", Dock = DockStyle.Top, Height = 35, Padding = new Padding(12, 8, 0, 0) };
                var choice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top,
                    DisplayMember = "Name", ValueMember = "Id", DataSource = branches };
                choice.SelectedIndex = -1;
                if (Session.WorkspaceBranchId.HasValue) choice.SelectedValue = Session.WorkspaceBranchId.Value;
                else if (allowAll && Session.WorkspaceAllBranches) choice.SelectedValue = 0;
                var ok = new Button { Text = "Open branch", Dock = DockStyle.Bottom, Height = 40, DialogResult = DialogResult.OK };
                picker.Controls.Add(choice); picker.Controls.Add(label); picker.Controls.Add(ok); picker.AcceptButton = ok;
                UiTheme.StyleForm(picker); UiTheme.StylePrimary(ok);
                if (picker.ShowDialog(this) != DialogResult.OK || !(choice.SelectedItem is iMPrints.Domain.Dtos.BranchDto branch)) return false;
                // Dispose current module before switching data context. Modal editors must be closed first.
                ShowHome();
                Session.WorkspaceBranchId = branch.Id > 0 ? (int?)branch.Id : null;
                Session.WorkspaceAllBranches = branch.Id == 0;
                Session.WorkspaceBranchName = branch.Name;
                UpdateWorkspaceButton();
                ShowHome();
                return true;
            }
            catch (ApiException ex) { UiHelper.Warn(ex.Message); return false; }
            finally { _choosingBranch = false; }
        }


        private void LayoutTopBar()
        {
            int h = pnlTop.Height;
            btnLogout.SetBounds(pnlTop.Width - 24 - btnLogout.Width, (h - btnLogout.Height) / 2, btnLogout.Width, btnLogout.Height);
            UiTheme.Round(btnLogout, 12);
            lblUser.SetBounds(btnLogout.Left - 14 - 270, 0, 270, h);
            int avatarLeft = lblUser.Left - 52;
            lblModuleTitle.SetBounds(0, 0, Math.Max(100, avatarLeft - 10), h);
            lblModuleTitle.Padding = new Padding(28, 0, 0, 0);
            pnlTop.Invalidate();
        }

        private void PaintAvatar(object sender, PaintEventArgs args)
        {
            var g = args.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var circle = new Rectangle(lblUser.Left - 52, (pnlTop.Height - 40) / 2, 40, 40);
            using (var fill = new SolidBrush(UiTheme.Cobalt))
                g.FillEllipse(fill, circle);
            string name = Session.FullName ?? Session.Username ?? "?";
            string initials = name.Length == 0 ? "?" : name.Substring(0, 1).ToUpperInvariant();
            int space = name.IndexOf(' ');
            if (space > 0 && space + 1 < name.Length) initials += name.Substring(space + 1, 1).ToUpperInvariant();
            using (var f = new Font("Segoe UI Semibold", 10F))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(initials, f, Brushes.White, circle, sf);
        }

        // RBAC: the sidebar only contains the modules this role is allowed to open.
        private void BuildSidebar()
        {
            var order=new[]{Modules.CustomerManagement,Modules.PrintOrderManagement,Modules.LeadPipelineManagement,Modules.PromotionsRetentionsManagement,Modules.ReportingAnalytics,Modules.ProductInventoryManagement,Modules.EquipmentManagement};
            foreach (string module in new[]{"Home"}.Concat(order.Where(Session.CanAccess)).Concat(Session.AllowedModules.Except(order)).Distinct())
            {
                var item = new SidebarItem(module) { Margin = new Padding(0, 0, 0, 3) };
                item.Click += SidebarItem_Click;
                item.MouseWheel += SidebarMouseWheel;
                _items[module] = item;
                flowSidebar.Controls.Add(item);
            }
            FitSidebar();
        }

        /// <summary>The menu is clipped to its own viewport; the header and branch picker never scroll.</summary>
        private void FitSidebar()
        {
            if (_fittingSidebar || _items.Count == 0 || sidebarViewport.ClientSize.Height <= 0) return;
            _fittingSidebar = true;
            try
            {
                int height = sidebarViewport.ClientSize.Height;
                int total = _items.Values.Sum(item => item.Height + item.Margin.Vertical) + flowSidebar.Padding.Vertical;
                bool needsScroll = total > height;
                int maxOffset = Math.Max(0, total - height);
                sidebarScroll.Visible = needsScroll;
                sidebarScroll.Minimum = 0;
                sidebarScroll.Maximum = Math.Max(0, total - 1);
                sidebarScroll.LargeChange = Math.Max(1, Math.Min(height, total));
                sidebarScroll.SmallChange = Math.Max(1, _items.Values.First().Height);
                sidebarScroll.Value = Math.Min(sidebarScroll.Value, maxOffset);
                int menuWidth = Math.Max(1, sidebarViewport.ClientSize.Width - (needsScroll ? sidebarScroll.Width : 0));
                flowSidebar.SuspendLayout();
                try
                {
                    flowSidebar.SetBounds(0, -sidebarScroll.Value, menuWidth, Math.Max(height, total));
                    int itemWidth = Math.Max(1, menuWidth - flowSidebar.Padding.Horizontal);
                    foreach (var item in _items.Values) item.Width = itemWidth;
                }
                finally { flowSidebar.ResumeLayout(true); }
                sidebarScroll.BringToFront();
            }
            finally { _fittingSidebar = false; }
        }

        private void SidebarMouseWheel(object sender, MouseEventArgs e)
        {
            if (!sidebarScroll.Visible) return;
            int last = Math.Max(0, sidebarScroll.Maximum - sidebarScroll.LargeChange + 1);
            int increment = Math.Max(1, SystemInformation.MouseWheelScrollLines) * sidebarScroll.SmallChange;
            sidebarScroll.Value = Math.Max(0, Math.Min(last, sidebarScroll.Value - Math.Sign(e.Delta) * increment));
            if (e is HandledMouseEventArgs handled) handled.Handled = true;
        }

        private void SidebarItem_Click(object sender, EventArgs e)
        {
            ShowModule(((SidebarItem)sender).Module);
        }

        private static string Greeting()
        {
            int hour = DateTime.Now.Hour;
            return hour < 12 ? "Good morning" : hour < 18 ? "Good afternoon" : "Good evening";
        }

        private void ShowHome()
        {
            pnlTop.Visible=true; lblModuleTitle.Text = "Home";
            foreach (var item in _items.Values) item.Active = item.Module=="Home";

            string first = (Session.FullName ?? Session.Username ?? string.Empty).Trim();
            int space = first.IndexOf(' ');
            if (space > 0) first = first.Substring(0, space);

            var home = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Canvas, AutoScroll = true };
            var banner = new WelcomeBanner
            {
                Greeting = Greeting() + ", " + first + "!",
                SubText = "Welcome to " + Session.Company + (Session.WorkspaceBranchId.HasValue ? " · " + Session.WorkspaceBranchName : "") + ". Pick a module below to get started.",
                DateText = DateTime.Now.ToString("ddd, MMM d yyyy   h:mm tt")
            };
            var heading = new Label
            {
                Text = "Your modules",
                Font = new Font("Segoe UI Semibold", 13F),
                ForeColor = UiTheme.TextPrimary,
                BackColor = Color.Transparent,
                AutoSize = false,
                Height = 30
            };
            var flow = new FlowLayoutPanel
            {
                BackColor = UiTheme.Canvas,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                AutoScroll = false
            };

            int i = 0;
            foreach (string module in Session.AllowedModules)
            {
                var card = new ModuleCard(module, i++) { Size = new Size(236, 132), Margin = new Padding(0, 0, 14, 14) };
                string target = module;
                card.Click += (s, args) => ShowModule(target);
                flow.Controls.Add(card);
            }

            home.Controls.Add(flow);
            home.Controls.Add(heading);
            home.Controls.Add(banner);

            EventHandler layout = (s, args) =>
            {
                int margin = 28;
                int width = Math.Max(300, home.ClientSize.Width - margin * 2);
                banner.SetBounds(margin, 8, width, 190);
                heading.SetBounds(margin, banner.Bottom + 14, width, 30);
                int cols = Math.Max(1, (width + 14) / (236 + 14));
                int rows = (Math.Max(1, flow.Controls.Count) + cols - 1) / cols;
                flow.SetBounds(margin, heading.Bottom + 6, width, rows * (132 + 14));
                home.AutoScrollMinSize = new Size(0, flow.Bottom + 24);
            };
            home.Resize += layout;
            layout(home, EventArgs.Empty);

            SetContent(home);
        }

        private async void ShowModule(string module)
        {
            if (!UiOperationScope.CanNavigate()) return;
            if(module=="Home"){ ShowHome(); return; }
            if(!Session.CanAccess(module))return;
            bool reportOrCampaign = module == Modules.ReportingAnalytics || module == Modules.PromotionsRetentionsManagement;
            if (Session.Tier == TenantTiers.Enterprise && Session.Role == Roles.AdminOwner &&
                module != Modules.BranchManagement && module != Modules.UserManagement &&
                module != Modules.SubscriptionManagement && module != Modules.TermsPrivacy && module != Modules.AuditLog &&
                !Session.WorkspaceBranchId.HasValue && !(Session.WorkspaceAllBranches && reportOrCampaign)
                && !await ChooseWorkspaceAsync(reportOrCampaign)) return;

            pnlTop.Visible=module!=Modules.ReportingAnalytics;
            lblModuleTitle.Text = module;
            foreach (var pair in _items)
                pair.Value.Active = pair.Key == module;

            Control view;
            if (module == Modules.PrintOrderManagement)
                view = new PrintOrderManagementForm();
            else if (module == Modules.InquiryManagement)
                view = new InquiryManagementForm();
            else if (module == Modules.ReturnsFeedbackManagement)
                view = new ReturnsFeedbackManagementForm();
            else if (module == Modules.CustomerManagement)
                view = new CustomerManagementForm();
            else if (module == Modules.LeadPipelineManagement)
                view = new LeadPipelineManagementForm();
            else if (module == Modules.FollowUpManagement)
                view = new FollowUpManagementForm();
            else if (module == Modules.ReportingAnalytics)
                view = new OverviewForm();
            else if (module == Modules.ProductInventoryManagement)
                view = new ProductInventoryManagementForm();
            else if (module == Modules.EquipmentManagement)
                view = new EquipmentManagementForm();
            else if (module == Modules.PromotionsRetentionsManagement)
                view = new PromotionsRetentionsManagementForm();
            else if (module == Modules.BranchManagement)
                view = new BranchManagementForm();
            else if (module == Modules.AuditLog)
                view = new AuditLogForm();
            else if (module == Modules.UserManagement)
                view = new UserManagementForm();
            else if (module == Modules.TermsPrivacy)
                view = new PolicyManagementForm();
            else if (module == Modules.SubscriptionManagement)
                view = new SubscriptionManagementForm();
            else
                view = new Label
                {
                    Text = module + " is not available for your current plan or role.",
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = UiTheme.TextMuted
                };

            SetContent(view);
        }

        private void SetContent(Control view)
        {
            var old = pnlContent.Controls.Cast<Control>().ToList();
            pnlContent.Controls.Clear();
            foreach (Control c in old) c.Dispose();

            view.Dock = DockStyle.Fill;
            pnlContent.Controls.Add(view);

            // Hosted TopLevel=false Forms do not paint until Show() is called;
            // UserControls used to render on Add, so this call is what makes
            // the converted module forms visible inside the content panel.
            if (view is Form hostedForm)
                hostedForm.Show();

            // Every module inherits the cobalt theme automatically (grids, group boxes,
            // text boxes and any un-themed button), so no module can drift visually.
            if (!(view is OverviewForm)) UiTheme.Polish(view);
        }

        internal void RequestLogout()=>btnLogout_Click(this,EventArgs.Empty);
        private void btnLogout_Click(object sender, EventArgs e)
        {
            if (!UiOperationScope.CanNavigate()) return;
            if (!UiHelper.Confirm("Do you want to log out?")) return;
            LoggedOut = true;
            Session.End();
            Close();
        }
    }
}
