using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Services;
using Newtonsoft.Json.Linq;

namespace iMPrints.WinForms.Forms.Dialogs
{
    /// <summary>
    /// Add/edit a BI-driven retention action. Problem / Solution / Reason (>=20 chars) are
    /// mandatory; the BI evidence box is pre-filled when launched from a graph click.
    /// </summary>
    public partial class RetentionEditorForm : Form
    {
        public RetentionActionDto SavedDto { get; private set; }
        private readonly RetentionActionDto _prefill;
        private readonly bool _isNew;
        private List<CustomerLookupDto> _customers = new List<CustomerLookupDto>();

        public RetentionEditorForm(RetentionActionDto prefill, bool isNew)
            : this(prefill, isNew, null, null) { }

        /// <summary>Use preloaded lists when provided, otherwise load lookups on first display.</summary>
        public RetentionEditorForm(RetentionActionDto prefill, bool isNew, CustomerLookupDto[] customers, PromotionDto[] promotions)
        {
            _prefill = prefill ?? new RetentionActionDto();
            _isNew = isNew;
            InitializeComponent();
            UiTheme.StyleForm(this);
            UiTheme.StyleSecondary(btnSuggest);
            btnSuggest.Dock=DockStyle.Top;btnSuggest.Height=36;
            lblReasonCount.Dock=DockStyle.Top;lblReasonCount.Height=36;
            table.BackColor = pnlButtons.BackColor = UiTheme.Surface;
            lblTitle.ForeColor = UiTheme.CobaltDark;
            foreach (Control control in table.Controls)
                if (control is Label label && label != lblReasonCount)
                {
                    label.Dock = DockStyle.Fill;
                    label.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
                }
            dtpFrom.Format = dtpTo.Format = DateTimePickerFormat.Short;
            txtTriggerKpiCode.ReadOnly = true;
            UiTheme.StylePrimary(btnSave);
            UiTheme.StyleSecondary(btnCancel);
            btnSave.EnabledChanged += (s, e) => btnSave.BackColor = btnSave.Enabled ? UiTheme.Cobalt : UiTheme.Border;

            lblCustomer.Text = "Customer *";
            lblPromotion.Text = "Promotion";
            lblActionType.Text = "Action type *";
            lblChannel.Text = "Channel *";
            lblTriggerType.Text = "Trigger type";
            lblKpi.Text = "Trigger KPI";

            cboActionType.Items.AddRange(new object[] { "Promo", "Discount", "Callback", "Loyalty" });
            cboChannel.Items.AddRange(new object[] { "SMS", "Email", "Call", "InPerson" });
            cboTriggerType.Items.AddRange(new object[] { "BI", "Inactivity90Days", "Inactivity60Days", "LowVolume", "HighValue", "ReturnSpike" });

            btnSuggest.Text = "Suggest draft";
            btnSave.Text = _isNew ? "Submit for approval" : "Save changes";

            LoadPrefill();
            lblTitle.Text = "Campaign information    /    Retention";
            lblTitle.ForeColor=UiTheme.Cobalt;
            lblTitle.BackColor=UiTheme.Canvas;
            table.Padding=new Padding(16,12,16,12);
            contextCard.Bind(_prefill.BiEvidenceJson);
            txtProblem.Text=txtProblem.Text.Replace("\r\n","\n").Replace("\n",Environment.NewLine);
            contextCard.Adapt(ClientSize.Width);
            Resize+=(s,e)=>contextCard.Adapt(ClientSize.Width);
            UiTheme.Round(btnSave,8);UiTheme.Round(btnCancel,8);
            txtProblem.BackColor=txtEvidence.BackColor=UiTheme.CobaltSoft;
            txtProblem.ForeColor=txtEvidence.ForeColor=UiTheme.TextPrimary;
            dtpFrom.Value = _prefill.StartDate ?? DateTime.Today; dtpTo.Value = _prefill.EndDate ?? DateTime.Today.AddDays(30);
            dtpFrom.ValueChanged += (s, e) => ValidateForm(); dtpTo.ValueChanged += (s, e) => ValidateForm();

            txtProblem.TextChanged += (s, e) => ValidateForm();
            txtSolution.TextChanged += (s, e) => ValidateForm();
            txtReason.TextChanged += (s, e) =>
            {
                lblReasonCount.Text = txtReason.Text.Trim().Length + " / 20";
                ValidateForm();
            };
            cboCustomer.SelectedIndexChanged += (s, e) => ValidateForm();
            cboActionType.SelectedIndexChanged += (s, e) => ValidateForm();
            cboChannel.SelectedIndexChanged += (s, e) => ValidateForm();
            btnSuggest.Click += BtnSuggest_Click;
            btnSave.Click += BtnSave_Click;
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            Load += async (s, e) => await LoadLookupsAsync(customers, promotions);
            ValidateForm();
        }

        private void LoadPrefill()
        {
            txtProblem.Text = _prefill.ProblemStatement ?? string.Empty;
            txtSolution.Text = _prefill.SolutionStatement ?? string.Empty;
            txtReason.Text = _prefill.Reason ?? string.Empty;
            txtExpectedOutcome.Text = _prefill.ExpectedOutcome ?? string.Empty;
            txtTriggerKpiCode.Text = _prefill.TriggerKpiCode ?? string.Empty;
            txtEvidence.Text = EvidenceSummary(_prefill.BiEvidenceJson);
            if (!string.IsNullOrEmpty(_prefill.ActionType)) cboActionType.Text = _prefill.ActionType;
            if (!string.IsNullOrEmpty(_prefill.Channel)) cboChannel.Text = _prefill.Channel;
            if (!string.IsNullOrEmpty(_prefill.TriggerType)) cboTriggerType.Text = _prefill.TriggerType;
            lblReasonCount.Text = txtReason.Text.Trim().Length + " / 20";
            cboCustomer.Enabled = _isNew && _prefill.CustomerId == 0;          // the customer of an existing action cannot be changed
        }

        private string EvidenceSummary(string raw)
        {
            if (string.IsNullOrWhiteSpace(_prefill.BasisKey)) return "Select a KPI or a graph point in Reporting & Analytics to attach evidence.";
            try
            {
                var j = Newtonsoft.Json.Linq.JObject.Parse(raw ?? "{}");
                return (j.GetValue("Title", StringComparison.OrdinalIgnoreCase)?.ToString() ?? _prefill.BasisKey) + " | Result: " + (j.GetValue("FinalValue", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "See selected evidence") + Environment.NewLine +
                    "Period: " + _prefill.EvidenceFrom?.ToString("yyyy-MM-dd") + " to " + _prefill.EvidenceTo?.ToString("yyyy-MM-dd") + Environment.NewLine + "Supporting records: " + (j.GetValue("RowCount", StringComparison.OrdinalIgnoreCase)?.ToString() ?? "See BI detail") + ". Evidence attached automatically.";
            }
            catch { return "Selected basis: " + _prefill.BasisKey + ". Evidence will be verified by the server."; }
        }

        private static bool IsValidJson(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return true;
            try { JToken.Parse(text); return true; }
            catch (Exception) { return false; }
        }

        private async System.Threading.Tasks.Task LoadLookupsAsync(CustomerLookupDto[] customers, PromotionDto[] offers)
        {
            try
            {
                _customers = customers?.ToList() ?? await ApiClient.GetAsync<List<CustomerLookupDto>>("api/customers/lookup") ?? new List<CustomerLookupDto>();
                cboCustomer.DisplayMember = nameof(CustomerLookupDto.FullName);
                cboCustomer.ValueMember = nameof(CustomerLookupDto.Id);
                cboCustomer.DataSource = new BindingSource(_customers, null);
                if (_prefill.CustomerId > 0) cboCustomer.SelectedValue = _prefill.CustomerId;

                var promotions = offers?.ToList() ?? await ApiClient.GetPromotionsAsync();
                cboPromotion.DisplayMember = nameof(PromotionDto.Code);
                cboPromotion.ValueMember = nameof(PromotionDto.Id);
                var items = new List<PromotionDto> { new PromotionDto { Id = 0, Code = "(none)", Name = "" } };
                items.AddRange(promotions.Where(p => p.IsActive));
                cboPromotion.DataSource = new BindingSource(items, null);
                if (_prefill.PromotionId.HasValue) cboPromotion.SelectedValue = _prefill.PromotionId.Value;
                else cboPromotion.SelectedValue = 0;
            }
            catch (ApiException ex)
            {
                lblError.Text = ex.Message;
                btnSave.Enabled = false;
                return;
            }
            ValidateForm();
        }

        private void ValidateForm()
        {
            string error = string.Empty;
            if (!(cboCustomer.SelectedValue is int cid) || cid <= 0) error = "Select a customer.";
            else if (string.IsNullOrWhiteSpace(cboActionType.Text)) error = "Select an action type.";
            else if (string.IsNullOrWhiteSpace(cboChannel.Text)) error = "Select a channel.";
            else if (dtpFrom.Value.Date > dtpTo.Value.Date) error = "Start date must precede end date.";
            else if (string.IsNullOrWhiteSpace(_prefill.BasisKey)) error = "Select BI evidence first.";
            else if (txtProblem.Text.Trim().Length < 10) error = "Problem statement needs at least 10 characters (what BI found).";
            else if (txtSolution.Text.Trim().Length < 10) error = "Solution statement needs at least 10 characters (what we do).";
            else if (txtReason.Text.Trim().Length < 20) error = "Reason must be at least 20 characters.";
            else if (!IsValidJson(_prefill.BiEvidenceJson)) error = "BI evidence must be valid JSON (use {} when there is none).";
            lblError.Text = error;
            btnSave.Enabled = string.IsNullOrEmpty(error);
        }

        private void BtnSuggest_Click(object sender, EventArgs e)
        {
            contextCard.ApplyDraft(txtSolution,txtReason);
            ValidateForm();
        }

        private async void BtnSave_Click(object sender, EventArgs e)
        {
            ValidateForm();
            if (!btnSave.Enabled) return;

            int? promoId = cboPromotion.SelectedValue as int?;
            if (promoId <= 0) promoId = null;

            var dto = new RetentionActionDto
            {
                Id = _prefill.Id,
                BasisType = _prefill.BasisType,
                BasisKey = _prefill.BasisKey,
                EvidencePointKey = _prefill.EvidencePointKey,
                EvidenceFrom = _prefill.EvidenceFrom,
                EvidenceTo = _prefill.EvidenceTo,
                BranchId = _prefill.BranchId,
                StartDate = dtpFrom.Value.Date,
                EndDate = dtpTo.Value.Date,
                CustomerId = (int)cboCustomer.SelectedValue,
                PromotionId = promoId,
                ActionType = cboActionType.Text,
                Channel = cboChannel.Text,
                TriggerType = cboTriggerType.Text,
                TriggerKpiCode = txtTriggerKpiCode.Text.Trim(),
                BiEvidenceJson = _prefill.BiEvidenceJson ?? "{}",
                ProblemStatement = txtProblem.Text.Trim(),
                SolutionStatement = txtSolution.Text.Trim(),
                ExpectedOutcome = txtExpectedOutcome.Text.Trim(),
                Reason = txtReason.Text.Trim(),
                Status = string.IsNullOrWhiteSpace(_prefill.Status) ? "Planned" : _prefill.Status
            };

            string changeReason = null;
            if (!_isNew)
            {
                using (var prompt = new ReasonPromptDialog("Reason for this change",
                    "Why is this retention action being changed? The reason is recorded in the Audit Log (min 10 chars):"))
                {
                    if (prompt.ShowDialog(this) != DialogResult.OK) return;
                    changeReason = prompt.ReasonText;
                }
            }

            try
            {
                btnSave.Enabled = false;
                SavedDto = _isNew
                    ? await ApiClient.CreateRetentionActionAsync(dto)
                    : await ApiClient.UpdateRetentionActionAsync(dto.Id, dto, changeReason);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (ApiException ex)
            {
                lblError.Text = ex.Message;
                btnSave.Enabled = true;
            }
            catch (Exception ex)
            {
                lblError.Text = ex.Message;
                btnSave.Enabled = true;
            }
        }
    }
}
