using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Forms.Dialogs;
using iMPrints.WinForms.Models;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    /// <summary>
    /// Promotions &amp; Retentions Management: two tabs (retention actions, promotions) with
    /// themed grids, status filters, full CRUD, a modal decision evidence view,
    /// and a sent-vs-converted impact view. Every change reaches the Audit Log through the API.
    /// </summary>
    public partial class PromotionsRetentionsManagementForm : Form
    {
        private readonly PromotionsRetentionsManagementModel _model = new PromotionsRetentionsManagementModel();
        private readonly bool _loadFromApi;
        private bool _layingOutToolbars;

        public PromotionsRetentionsManagementForm() : this(true) { }

        internal PromotionsRetentionsManagementForm(bool loadFromApi)
        {
            _loadFromApi = loadFromApi;
            InitializeComponent();
            TopLevel = false;
            FormBorderStyle = FormBorderStyle.None;
            Dock = DockStyle.Fill;
            ShowInTaskbar = false;

            UiTheme.StyleForm(this);
            UiTheme.StylePrimary(btnRetAdd);
            UiTheme.StyleSecondary(btnRetEdit);
            UiTheme.StyleSecondary(btnRetSend);
            UiTheme.StyleDanger(btnRetDelete);
            UiTheme.StyleSecondary(btnRetRefresh);
            UiTheme.StylePrimary(btnPromAdd);
            UiTheme.StyleSecondary(btnPromEdit);
            UiTheme.StyleDanger(btnPromDelete);
            UiTheme.StyleSecondary(btnPromRefresh);

            // Configure the explicit grids before the status filter can bind an empty list.
            ConfigureRetentionGrid();
            ConfigurePromotionGrid();
            cboRetStatus.Items.AddRange(new object[] { "All", "Planned", "Approved", "Sent", "Converted", "Closed" });
            cboRetStatus.SelectedIndex = 0;
            ConfigureImpactChart();

            UiTheme.StyleSecondary(btnRetApprove);
            UiTheme.StyleSecondary(btnRetConvert);
            UiTheme.StyleSecondary(btnRetClose);
            UiTheme.StyleSecondary(btnRetEvidence);
            UiTheme.StyleSecondary(btnPromEvidence);
            UpdateRetentionButtons();
            UpdatePromotionButtons();
            ConfigureToolbars();
        }

        private void ConfigureToolbars()
        {
            foreach (var button in new[] { btnRetAdd, btnRetDelete, btnRetRefresh, btnRetApprove,
                btnRetSend, btnRetConvert, btnRetClose, btnRetEvidence, btnPromAdd, btnPromEdit,
                btnPromDelete, btnPromRefresh, btnPromEvidence })
                UiTheme.PadToolbarButton(button);

            txtRetSearch.Width = txtPromSearch.Width = 210;
            cboRetStatus.Width = 135;
            lblImpact.AutoSize = false;
            chartImpact.Size = new Size(260, 54);
            pnlRetTop.BackColor = pnlPromTop.BackColor = UiTheme.Canvas;
            pnlRetTop.SizeChanged += (s, e) => LayoutToolbars();
            pnlPromTop.SizeChanged += (s, e) => LayoutToolbars();
            lblImpact.TextChanged += (s, e) => LayoutToolbars();
            LayoutToolbars();
        }

        // Each logical row stays in order; when the window is narrow only that row
        // wraps. The toolbar grows upward from the grid instead of clipping actions.
        private void LayoutToolbars()
        {
            if (_layingOutToolbars || pnlRetTop.ClientSize.Width <= 0 || pnlPromTop.ClientSize.Width <= 0) return;
            _layingOutToolbars = true;
            try
            {
                LayoutToolbar(pnlRetTop, new[] {
                    new Control[] { txtRetSearch, cboRetStatus, btnRetAdd, btnRetDelete, btnRetRefresh },
                    new Control[] { lblImpact, chartImpact },
                    new Control[] { btnRetApprove, btnRetSend, btnRetConvert, btnRetClose, btnRetEvidence }
                });
                LayoutToolbar(pnlPromTop, new[] {
                    new Control[] { txtPromSearch, btnPromAdd, btnPromEdit, btnPromDelete, btnPromRefresh, btnPromEvidence }
                });
            }
            finally { _layingOutToolbars = false; }
        }

        private static void LayoutToolbar(Panel panel, Control[][] rows)
        {
            int inset = Math.Max(8, panel.Font.Height / 2);
            int gap = inset;
            int available = Math.Max(1, panel.ClientSize.Width - inset * 2);
            int y = inset;
            panel.SuspendLayout();
            try
            {
                foreach (var row in rows)
                {
                    int x = inset;
                    int lineHeight = 0;
                    foreach (var control in row)
                    {
                        // Label uses the full text and wraps at the available width.
                        if (control is Label label)
                        {
                            var preferred = TextRenderer.MeasureText(label.Text, label.Font,
                                new Size(available, int.MaxValue), TextFormatFlags.WordBreak);
                            label.Size = new Size(Math.Min(available, Math.Max(180, preferred.Width + 10)),
                                Math.Max(36, preferred.Height + 8));
                        }
                        if (control is Button button)
                        {
                            var preferred = button.GetPreferredSize(Size.Empty);
                            button.Size = new Size(Math.Max(button.MinimumSize.Width, preferred.Width),
                                Math.Max(button.MinimumSize.Height, preferred.Height));
                        }
                        if (x > inset && x + control.Width > inset + available)
                        {
                            y += lineHeight + gap;
                            x = inset;
                            lineHeight = 0;
                        }
                        control.Location = new Point(x, y + (control is TextBox || control is ComboBox ? 6 : 0));
                        x += control.Width + gap;
                        lineHeight = Math.Max(lineHeight, control.Bottom - y);
                    }
                    y += lineHeight + gap;
                }
                panel.Height = y;
            }
            finally { panel.ResumeLayout(true); }
        }

        // ---------------------------------------------------------------- event handlers (wired in the Designer)

        private async void PromotionsRetentionsManagementForm_Load(object sender, EventArgs e) { if (_loadFromApi && !DesignMode) await LoadDataAsync(); }
        private async void btnRefresh_Click(object sender, EventArgs e) { await LoadDataAsync(); }
        private void btnRetAdd_Click(object sender, EventArgs e) { AddRetention(); }
        private void btnRetEdit_Click(object sender, EventArgs e) { EditRetention(); }
        private async void btnRetApprove_Click(object sender, EventArgs e) { await ApproveSelectedAsync(); }
        private async void btnRetSend_Click(object sender, EventArgs e) { await SendSelectedAsync(); }
        private async void btnRetConvert_Click(object sender, EventArgs e) { await ConvertSelectedAsync(); }
        private async void btnRetClose_Click(object sender, EventArgs e) { await CloseSelectedAsync(); }
        private async void btnRetDelete_Click(object sender, EventArgs e) { await DeleteRetentionAsync(); }
        private void btnRetEvidence_Click(object sender, EventArgs e) { OpenRetentionEvidence(); }
        private void dgvRetention_SelectionChanged(object sender, EventArgs e) { UpdateRetentionSelection(); }
        private void txtRetSearch_TextChanged(object sender, EventArgs e) { ApplyRetentionFilter(); }
        private void cboRetStatus_SelectedIndexChanged(object sender, EventArgs e) { ApplyRetentionFilter(); }
        private void btnPromAdd_Click(object sender, EventArgs e) { AddPromotion(); }
        private async void btnPromEdit_Click(object sender, EventArgs e) { var p = SelectedPromotion; if(p == null) return; using(var prompt = new ReasonPromptDialog("Approve promotion", "Document the approval reason:")) { if(prompt.ShowDialog(this) != DialogResult.OK) return; try { await ApiClient.PostAsync<object>("api/promotions/" + p.Id + "/approve", new { reason = prompt.ReasonText }); await LoadDataAsync(); } catch(Exception ex) { UiHelper.Warn(ex.Message); } } }
        private async void btnPromDelete_Click(object sender, EventArgs e) { await DeletePromotionAsync(); }
        private void btnPromEvidence_Click(object sender, EventArgs e) { OpenPromotionEvidence(); }
        private void dgvPromotions_SelectionChanged(object sender, EventArgs e) { UpdatePromotionSelection(); }
        private void txtPromSearch_TextChanged(object sender, EventArgs e) { ApplyPromotionFilter(); }
        private void dgvRetention_CellDoubleClick(object sender, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) OpenRetentionEvidence(); }
        private void dgvPromotions_CellDoubleClick(object sender, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) OpenPromotionEvidence(); }

        private void ConfigureRetentionGrid()
        {
            dgvRetention.AutoGenerateColumns = false;
            dgvRetention.Columns.Clear();
            GridHelper.EnsureColumns(dgvRetention,
                new GridColumn("Id", "ID", "Id") { Width = 55, Fill = false },
                new GridColumn("CustomerName", "Customer", "CustomerName"),
                new GridColumn("ActionType", "Action", "ActionType") { Width = 100, Fill = false },
                new GridColumn("Channel", "Channel", "Channel") { Width = 80, Fill = false },
                new GridColumn("BasisTitle", "Evidence basis", "BasisTitle"),
                new GridColumn("Status", "Status", "Status") { Width = 96, Fill = false },
                new GridColumn("ApprovalStatus", "Approval", "ApprovalStatus") { Width = 100, Fill = false },
                new GridColumn("CreatedAt", "Created", "CreatedAt") { Width = 112, Fill = false });
            dgvRetention.Columns["CreatedAt"].DefaultCellStyle.Format = "MMM d, yyyy";
            if (Session.Tier == "Enterprise")
                GridHelper.EnsureColumns(dgvRetention, new GridColumn("BranchId", "Branch ID", "BranchId") { Width = 90, Fill = false });
            UiTheme.StyleGrid(dgvRetention);
            dgvRetention.Columns["CustomerName"].MinimumWidth = 130;
            dgvRetention.Columns["BasisTitle"].MinimumWidth = 150;
        }

        private void ConfigurePromotionGrid()
        {
            dgvPromotions.AutoGenerateColumns = false;
            dgvPromotions.Columns.Clear();
            GridHelper.EnsureColumns(dgvPromotions,
                new GridColumn("Code", "Code", "Code") { Width = 112, Fill = false },
                new GridColumn("Name", "Promotion", "Name"),
                new GridColumn("DiscountType", "Discount", "DiscountType") { Width = 90, Fill = false },
                new GridColumn("Value", "Value", "Value") { Width = 75, Fill = false },
                new GridColumn("BasisTitle", "Evidence basis", "BasisTitle"),
                new GridColumn("ApprovalStatus", "Approval", "ApprovalStatus") { Width = 100, Fill = false },
                new GridColumn("ValidTo", "Ends", "ValidTo") { Width = 108, Fill = false },
                new GridColumn("IsActive", "Active", "IsActive") { Width = 70, Fill = false },
                new GridColumn("UsageCount", "Used", "UsageCount") { Width = 60, Fill = false });
            dgvPromotions.Columns["ValidTo"].DefaultCellStyle.Format = "MMM d, yyyy";
            if (Session.Tier == "Enterprise")
                GridHelper.EnsureColumns(dgvPromotions, new GridColumn("BranchId", "Branch ID", "BranchId") { Width = 90, Fill = false });
            UiTheme.StyleGrid(dgvPromotions);
            dgvPromotions.Columns["Name"].MinimumWidth = 130;
            dgvPromotions.Columns["BasisTitle"].MinimumWidth = 150;
        }

        private void ConfigureImpactChart()
        {
            chartImpact.ChartAreas.Clear();
            chartImpact.ChartAreas.Add(new ChartArea("Impact"));
            chartImpact.Series.Clear();
            var series = new Series("Impact") { ChartType = SeriesChartType.Column, IsValueShownAsLabel = true };
            series.Color = UiTheme.CobaltBright;
            chartImpact.Series.Add(series);
            chartImpact.Legends.Clear();
            UiTheme.StyleChart(chartImpact);
            chartImpact.ChartAreas[0].AxisX.Enabled = AxisEnabled.False;
            chartImpact.ChartAreas[0].AxisY.Enabled = AxisEnabled.False;
        }

        private async Task LoadDataAsync()
        {
            lblStatus.Text = "Loading retention actions and promotions…";
            try
            {
                _model.RetentionRows = await ApiClient.GetRetentionActionsAsync() ?? new List<RetentionActionDto>();
                _model.PromotionRows = await ApiClient.GetPromotionsAsync() ?? new List<PromotionDto>();
                ApplyRetentionFilter();
                ApplyPromotionFilter();
                RefreshImpact();
                lblStatus.Text = $"Loaded {_model.RetentionRows.Count} actions, {_model.PromotionRows.Count} promotions.";
            }
            catch (ApiException ex)
            {
                lblStatus.Text = ex.Message;
                UiHelper.Warn(ex.Message);
            }
            catch (Exception ex)
            {
                lblStatus.Text = ex.Message;
            }
        }

        private void ApplyRetentionFilter()
        {
            var q = _model.RetentionRows.AsEnumerable();
            if (cboRetStatus.SelectedItem is string s && s != "All") q = q.Where(r => r.Status == s);
            var search = txtRetSearch.Text.Trim();
            if (search.Length > 0)
                q = q.Where(r => (r.CustomerName ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                              || (r.ActionType ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                              || (r.Channel ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
            GridHelper.BindList(dgvRetention, q.ToList());
        }

        private void ApplyPromotionFilter()
        {
            var search = txtPromSearch.Text.Trim();
            var q = _model.PromotionRows.AsEnumerable();
            if (search.Length > 0)
                q = q.Where(p => (p.Code ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                              || (p.Name ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                              || (p.TargetSegment ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
            GridHelper.BindList(dgvPromotions, q.ToList());
        }

        private RetentionActionDto SelectedRetention =>
            dgvRetention.SelectedRows.Count > 0 ? dgvRetention.SelectedRows[0].DataBoundItem as RetentionActionDto : null;

        private PromotionDto SelectedPromotion =>
            dgvPromotions.SelectedRows.Count > 0 ? dgvPromotions.SelectedRows[0].DataBoundItem as PromotionDto : null;

        private void UpdateRetentionSelection()
        {
            _model.SelectedRetention = SelectedRetention;
            UpdateRetentionButtons();
        }

        private void UpdatePromotionSelection()
        {
            _model.SelectedPromotion = SelectedPromotion;
            UpdatePromotionButtons();
        }

        private void RefreshImpact()
        {
            _model.SentCount = _model.RetentionRows.Count(r => r.Status == "Sent" || r.Status == "Converted");
            _model.ConvertedCount = _model.RetentionRows.Count(r => r.Status == "Converted");
            _model.PlannedCount = _model.RetentionRows.Count(r => r.Status == "Planned" || r.Status == "Approved");
            lblImpact.Text = $"Impact: {_model.SentCount} sent / {_model.ConvertedCount} converted" +
                             (_model.SentCount > 0 ? $" · conversion {Math.Round((decimal)_model.ConvertedCount * 100 / _model.SentCount, 1)}%" : "");

            var series = chartImpact.Series[0];
            series.Points.Clear();
            series.Points.AddXY("Sent", _model.SentCount);
            series.Points.AddXY("Converted", _model.ConvertedCount);
        }

        // ---------------------------------------------------------------- button states

        /// <summary>Only the moves the API allows are enabled: Planned → Approved → Sent → Converted / Closed.</summary>
        private void UpdateRetentionButtons()
        {
            string status = SelectedRetention?.Status;
            bool any = status != null;
            bool canAct = !Session.WorkspaceAllBranches && (Session.Role == "AdminOwner" || Session.Role == "Manager");
            btnRetEdit.Visible = false;
            btnRetApprove.Enabled = canAct && (Session.Role == "AdminOwner" && SelectedRetention?.ApprovalStatus == "Pending" && SelectedRetention.CreatedByName != Session.FullName);
            btnRetSend.Enabled = canAct && (status == "Approved" && SelectedRetention?.ApprovalSyncStatus == "Confirmed");
            btnRetConvert.Enabled = canAct && (status == "Sent");
            btnRetClose.Enabled = canAct && (status != null && status != "Closed");
            btnRetDelete.Enabled = canAct && (status == "Planned" || status == "Approved" || status == "Closed");
            btnRetEvidence.Enabled = any;
        }

        private void UpdatePromotionButtons()
        {
            var p = SelectedPromotion;
            btnPromEdit.Text = "Approve";
            btnPromEdit.Enabled = !Session.WorkspaceAllBranches && p != null && Session.Role == "AdminOwner" && p.ApprovalStatus == "Pending" && p.CreatedByName != Session.FullName;
            btnPromDelete.Enabled = !Session.WorkspaceAllBranches && (Session.Role == "AdminOwner" || Session.Role == "Manager") && p != null && p.IsActive;
            btnPromEvidence.Enabled = p != null;
        }

        // ---------------------------------------------------------------- retention actions

        private void AddRetention()
        {
            UiHelper.Info("Open Reporting & Analytics and select a point, then click a customer order in Data Report to propose a retention action.");
        }

        private void EditRetention()
        {
            var r = SelectedRetention;
            if (r == null) { UiHelper.Warn("Select a retention action first."); return; }
            if (r.Status != "Planned" && r.Status != "Approved")
            {
                UiHelper.Warn("A " + r.Status + " action is locked. Its documentation can no longer change; use Mark Converted or Close to record what happened.");
                return;
            }
            using (var editor = new RetentionEditorForm(r, isNew: false))
                if (editor.ShowDialog(this) == DialogResult.OK) _ = LoadDataAsync();
        }

        private static RetentionActionDto CopyOf(RetentionActionDto r)
        {
            return new RetentionActionDto
            {
                Id = r.Id, CustomerId = r.CustomerId, PromotionId = r.PromotionId,
                ActionType = r.ActionType, Channel = r.Channel, TriggerType = r.TriggerType, TriggerKpiCode = r.TriggerKpiCode,
                BiEvidenceJson = r.BiEvidenceJson, ProblemStatement = r.ProblemStatement, SolutionStatement = r.SolutionStatement,
                ExpectedOutcome = r.ExpectedOutcome, Reason = r.Reason, ConversionOutcome = r.ConversionOutcome, Status = r.Status
            };
        }

        /// <summary>Moves the selected action to a new status, optionally with a recorded note / outcome.</summary>
        private async Task MoveToAsync(RetentionActionDto r, string newStatus, string note, string outcome = null)
        {
            try
            {
                var copy = CopyOf(r);
                copy.Status = newStatus;
                if (outcome != null) copy.ConversionOutcome = outcome;
                await ApiClient.UpdateRetentionActionAsync(r.Id, copy, note);
                await LoadDataAsync();
            }
            catch (ApiException ex) { UiHelper.Warn(ex.Message); }
        }

        private async Task ApproveSelectedAsync()
        {
            var r = SelectedRetention;
            if (r == null) { UiHelper.Warn("Select a retention action first."); return; }
            if (!UiHelper.Confirm("Approve retention action #" + r.Id + " for " + r.CustomerName + "? Its problem, solution and reason will be locked once it is sent.")) return;
            using(var prompt = new ReasonPromptDialog("Approve retention", "Document the approval reason:")) { if(prompt.ShowDialog(this) != DialogResult.OK) return; try { await ApiClient.PostAsync<object>("api/retention-actions/" + r.Id + "/approve", new { reason = prompt.ReasonText }); await LoadDataAsync(); } catch(Exception ex) { UiHelper.Warn(ex.Message); } }
        }

        private async Task SendSelectedAsync()
        {
            var r = SelectedRetention;
            if (r == null) { UiHelper.Warn("Select a retention action first."); return; }
            try
            {
                using(var prompt = new ReasonPromptDialog("Execution reason", "Document why this retention action is being executed:")) { if(prompt.ShowDialog(this) != DialogResult.OK) return; await ApiClient.SendRetentionActionAsync(r.Id, prompt.ReasonText); }
                await LoadDataAsync();
            }
            catch (ApiException ex) { UiHelper.Warn(ex.Message); }
        }

        private async Task ConvertSelectedAsync()
        {
            var r = SelectedRetention;
            if (r == null) { UiHelper.Warn("Select a retention action first."); return; }
            using (var prompt = new ReasonPromptDialog("Mark as converted", "Describe the conversion outcome — what did the customer do? (min 10 chars):"))
            {
                if (prompt.ShowDialog(this) != DialogResult.OK) return;
                await MoveToAsync(r, "Converted", "Conversion recorded.", prompt.ReasonText);
            }
        }

        private async Task CloseSelectedAsync()
        {
            var r = SelectedRetention;
            if (r == null) { UiHelper.Warn("Select a retention action first."); return; }
            using (var prompt = new ReasonPromptDialog("Close retention action", "Why is this action being closed? Recorded in the Audit Log (min 10 chars):"))
            {
                if (prompt.ShowDialog(this) != DialogResult.OK) return;
                await MoveToAsync(r, "Closed", prompt.ReasonText);
            }
        }

        private async Task DeleteRetentionAsync()
        {
            var r = SelectedRetention;
            if (r == null) { UiHelper.Warn("Select a retention action first."); return; }
            using (var prompt = new ReasonPromptDialog("Delete retention action", "Deletion is audited. Reason (min 10 chars):"))
            {
                if (prompt.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    await ApiClient.DeleteRetentionActionAsync(r.Id, prompt.ReasonText);
                    await LoadDataAsync();
                }
                catch (ApiException ex) { UiHelper.Warn(ex.Message); }
            }
        }

        // ---------------------------------------------------------------- promotions

        private void AddPromotion()
        {
            UiHelper.Info("Open Reporting & Analytics and select a KPI or graph to propose a promotion.");
        }

        private void EditPromotion()
        {
            var p = SelectedPromotion;
            if (p == null) { UiHelper.Warn("Select a promotion first."); return; }
            using (var editor = new PromotionEditorForm(p, isNew: false))
                if (editor.ShowDialog(this) == DialogResult.OK) _ = LoadDataAsync();
        }

        private async Task DeletePromotionAsync()
        {
            var p = SelectedPromotion;
            if (p == null) { UiHelper.Warn("Select a promotion first."); return; }
            using (var prompt = new ReasonPromptDialog("Deactivate promotion " + p.Code,
                "The promotion is soft-deleted (history kept) and the deletion is audited. Reason (min 10 chars):"))
            {
                if (prompt.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    await ApiClient.DeletePromotionAsync(p.Id, prompt.ReasonText);
                    await LoadDataAsync();
                }
                catch (ApiException ex) { UiHelper.Warn(ex.Message); }
            }
        }

        // ---------------------------------------------------------------- BI evidence

        private bool _openingEvidence;

        private async void OpenRetentionEvidence()
        {
            var r = SelectedRetention;
            if (r == null || _openingEvidence) return;
            _openingEvidence = true;
            try
            {
                await CampaignAnalysisDialog.ShowAsync(this, CampaignDecisionView.ForRetention(r));
            }
            catch (Exception ex) { UiHelper.ShowError(ex); }
            finally { _openingEvidence = false; }
        }

        private async void OpenPromotionEvidence()
        {
            var p = SelectedPromotion;
            if (p == null || _openingEvidence) return;
            _openingEvidence = true;
            try
            {
                await CampaignAnalysisDialog.ShowAsync(this, CampaignDecisionView.ForPromotion(p));
            }
            catch (Exception ex) { UiHelper.ShowError(ex); }
            finally { _openingEvidence = false; }
        }
    }
}
