using System;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms.Dialogs
{
    /// <summary>Add/edit a promotion traceable to a triggering KPI with problem, solution and reason.</summary>
    public partial class PromotionEditorForm : Form
    {
        public PromotionDto SavedDto { get; private set; }
        private readonly PromotionDto _prefill;
        private readonly bool _isNew;

        private static readonly string[] KpiCodes =
            { "M1","M2","M3","M4","M5","M6", "KPI_FULFILLMENT", "KPI_AOV", "KPI_QUOTE", "KPI_RETENTION", "KPI_LEAD_CONVERSION", "KPI_REDEMPTION" };

        public PromotionEditorForm(PromotionDto prefill, bool isNew)
        {
            _prefill = prefill ?? new PromotionDto();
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
            cboKpi.Enabled = false;
            UiTheme.StylePrimary(btnSave);
            UiTheme.StyleSecondary(btnCancel);
            btnSave.EnabledChanged += (s, e) => btnSave.BackColor = btnSave.Enabled ? UiTheme.Cobalt : UiTheme.Border;

            lblCode.Text = "Code *";
            lblName.Text = "Name *";
            lblType.Text = "Discount type *";
            lblValue.Text = "Value *";
            lblSegment.Text = "Target segment";
            chkActive.Text = "Active";
            numValue.DecimalPlaces = 2;
            numValue.Maximum = 100000;
            cboDiscountType.Items.AddRange(new object[] { "Percent", "Fixed" });
            cboSegment.Items.AddRange(new object[] { "AllCustomers", "Inactive90Days", "HighValue", "LowVolume", "RepeatCustomers" });
            cboKpi.Items.AddRange(KpiCodes);
            cboSegment.DropDownStyle = ComboBoxStyle.DropDownList; cboDiscountType.DropDownStyle = ComboBoxStyle.DropDownList;

            btnSave.Text = _isNew ? "Submit for approval" : "Save changes";
            LoadPrefill();
            lblTitle.Text = "Campaign information    /    Promotion";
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

            txtCode.TextChanged += (s, e) => ValidateForm();
            txtName.TextChanged += (s, e) => ValidateForm();
            txtProblem.TextChanged += (s, e) => ValidateForm();
            txtSolution.TextChanged += (s, e) => ValidateForm();
            txtReason.TextChanged += (s, e) => { lblReasonCount.Text = txtReason.Text.Trim().Length + " / 20"; ValidateForm(); };
            cboKpi.SelectedIndexChanged += (s, e) => ValidateForm();
            numValue.ValueChanged += (s, e) => ValidateForm();
            dtpFrom.ValueChanged += (s, e) => ValidateForm();
            dtpTo.ValueChanged += (s, e) => ValidateForm();
            btnSuggest.Click += BtnSuggest_Click;
            btnSave.Click += BtnSave_Click;
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            ValidateForm();
        }

        private void LoadPrefill()
        {
            txtCode.Text = _prefill.Code ?? string.Empty;
            txtName.Text = _prefill.Name ?? string.Empty;
            cboDiscountType.Text = string.IsNullOrEmpty(_prefill.DiscountType) ? "Percent" : _prefill.DiscountType;
            numValue.Value = Math.Max(0, Math.Min(100000, _prefill.Value));
            cboSegment.Text = string.IsNullOrEmpty(_prefill.TargetSegment) ? "AllCustomers" : _prefill.TargetSegment;
            chkActive.Checked = false; chkActive.Enabled = false;
            dtpFrom.Value = _prefill.ValidFrom == default ? DateTime.Today : _prefill.ValidFrom;
            dtpTo.Value = _prefill.ValidTo == default ? DateTime.Today.AddDays(30) : _prefill.ValidTo;
            txtProblem.Text = _prefill.Problem ?? string.Empty;
            txtSolution.Text = _prefill.Solution ?? string.Empty;
            txtReason.Text = _prefill.ReasonText ?? string.Empty;
            cboKpi.Text = _prefill.TriggerKpiCode ?? string.Empty;
            txtEvidence.Text = EvidenceSummary(_prefill.BiEvidenceJson);
            lblReasonCount.Text = txtReason.Text.Trim().Length + " / 20";
            txtCode.ReadOnly = !_isNew;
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
            try { Newtonsoft.Json.Linq.JToken.Parse(text); return true; }
            catch (Exception) { return false; }
        }

        private void ValidateForm()
        {
            string error = string.Empty;
            if (_isNew && string.IsNullOrWhiteSpace(txtCode.Text)) error = "Promotion code is required.";
            if (string.IsNullOrWhiteSpace(error) && string.IsNullOrWhiteSpace(txtName.Text)) error = "Promotion name is required.";
            if (string.IsNullOrWhiteSpace(error) && dtpFrom.Value.Date > dtpTo.Value.Date) error = "Valid From must be on or before Valid To.";
            if (string.IsNullOrWhiteSpace(error) && numValue.Value <= 0) error = "Discount must be positive.";
            if (string.IsNullOrWhiteSpace(error) && cboDiscountType.Text == "Percent" && (numValue.Value < 1 || numValue.Value > 100))
                error = "Percentage discount must be between 1 and 100.";
            if (string.IsNullOrWhiteSpace(error) && txtProblem.Text.Trim().Length < 10) error = "Problem needs at least 10 characters.";
            if (string.IsNullOrWhiteSpace(error) && txtSolution.Text.Trim().Length < 10) error = "Solution needs at least 10 characters.";
            if (string.IsNullOrWhiteSpace(error) && txtReason.Text.Trim().Length < 20) error = "Reason text must be at least 20 characters.";
            if (string.IsNullOrWhiteSpace(error) && string.IsNullOrWhiteSpace(_prefill.BasisKey)) error = "Open a KPI or graph in Reporting & Analytics to select evidence.";
            if (string.IsNullOrWhiteSpace(error) && !IsValidJson(_prefill.BiEvidenceJson)) error = "BI evidence must be valid JSON (use {} when there is none).";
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

            var dto = new PromotionDto
            {
                Id = _prefill.Id,
                BasisType = _prefill.BasisType,
                BasisKey = _prefill.BasisKey,
                EvidencePointKey = _prefill.EvidencePointKey,
                EvidenceFrom = _prefill.EvidenceFrom,
                EvidenceTo = _prefill.EvidenceTo,
                BranchId = _prefill.BranchId,
                Code = txtCode.Text.Trim().ToUpperInvariant(),
                Name = txtName.Text.Trim(),
                DiscountType = cboDiscountType.Text,
                Value = numValue.Value,
                TargetSegment = cboSegment.Text,
                ValidFrom = dtpFrom.Value.Date,
                ValidTo = dtpTo.Value.Date,
                IsActive = false,
                Problem = txtProblem.Text.Trim(),
                Solution = txtSolution.Text.Trim(),
                TriggerKpiCode = cboKpi.Text,
                BiEvidenceJson = _prefill.BiEvidenceJson ?? "{}",
                ReasonText = txtReason.Text.Trim()
            };

            string changeReason = null;
            if (!_isNew)
            {
                using (var prompt = new ReasonPromptDialog("Reason for this change",
                    "Why is this promotion being changed? The reason is recorded in the Audit Log (min 10 chars):"))
                {
                    if (prompt.ShowDialog(this) != DialogResult.OK) return;
                    changeReason = prompt.ReasonText;
                }
            }

            try
            {
                btnSave.Enabled = false;
                SavedDto = _isNew
                    ? await ApiClient.CreatePromotionAsync(dto)
                    : await ApiClient.UpdatePromotionAsync(dto.Id, dto, changeReason);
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
