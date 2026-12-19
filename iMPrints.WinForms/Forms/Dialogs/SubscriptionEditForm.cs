using System;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms.Dialogs
{
    public partial class SubscriptionEditForm : Form
    {
        public SubscriptionUpdateDto Result { get; private set; }
        private readonly SubscriptionDto _row;
        private bool _saving;

        public SubscriptionEditForm(SubscriptionDto row)
        {
            _row = row;
            InitializeComponent();
            UiTheme.StyleForm(this);
            UiTheme.StylePrimary(btnSave);
            UiTheme.StyleSecondary(btnCancel);
            lblTitle.Text = $"Subscription — {row.CompanyName} ({row.Code})";

            cboTier.DropDownStyle = cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            cboTier.Items.AddRange(new object[] { "Basic", "Analytics", "Enterprise" });
            cboStatus.Items.AddRange(new object[] { "Active", "Suspended", "Expired", "Trial" });
            cboTier.SelectedItem = row.TenantTier;
            cboTier.Enabled = row.Code != "TENANTA" && row.Code != "TENANTB" && row.Code != "TENANTC";
            cboStatus.SelectedItem = row.SubscriptionStatus;
            numSeats.Minimum = 0; numSeats.Maximum = Math.Max(500, row.SeatLimit); numSeats.Value = Math.Max(0, row.SeatLimit);
            numFee.DecimalPlaces = 2; numFee.Maximum = Math.Max(1000000m, row.MonthlyFee); numFee.Value = Math.Max(0, row.MonthlyFee);
            dtpEnd.Value = row.EndDate == default ? DateTime.Today.AddYears(1) : row.EndDate;

            btnSave.Click += async (s, e) =>
            {
                if (_saving) return;
                if (cboTier.SelectedIndex < 0 || cboStatus.SelectedIndex < 0)
                { lblError.Text = "Choose a subscription tier and status."; return; }
                if (row.StartDate != default && dtpEnd.Value.Date < row.StartDate.Date)
                { lblError.Text = "End date cannot be before the start date."; return; }
                _saving = true;
                table.Enabled = btnSave.Enabled = btnCancel.Enabled = false;
                btnSave.Text = "Saving…"; lblError.Text = "Saving subscription changes…";
                Result = new SubscriptionUpdateDto
                {
                    TenantTier = cboTier.Text,
                    SubscriptionStatus = cboStatus.Text,
                    EndDate = dtpEnd.Value.Date,
                    SeatLimit = (int)numSeats.Value,
                    MonthlyFee = numFee.Value
                };
                try
                {
                    await ApiClient.UpdateSubscriptionAsync(_row.Id, Result);
                    DialogResult = DialogResult.OK;
                    Close();
                }
                catch (Exception ex)
                {
                    if (!IsDisposed && !Disposing)
                        lblError.Text = ex is ApiException ? ex.Message : "Could not confirm the save. Refresh before retrying.";
                }
                finally
                {
                    _saving = false;
                    if (!IsDisposed && !Disposing)
                    { table.Enabled = btnSave.Enabled = btnCancel.Enabled = true; btnSave.Text = "Save changes"; }
                }
            };
            FormClosing += (s, e) => { if (_saving && DialogResult != DialogResult.OK) e.Cancel = true; };
        }
    }
}
