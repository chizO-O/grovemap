using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Constants;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Validation;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms.Dialogs
{
    internal sealed class SubscriptionPaymentForm : Form
    {
        private readonly Guid paymentKey = Guid.NewGuid();
        private readonly ComboBox tenant = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Name = "cmbTenant" };
        private readonly ComboBox method = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Name = "cmbMethod" };
        private readonly DateTimePicker date = new DateTimePicker { Format = DateTimePickerFormat.Short, MaxDate = DateTime.Today, Name = "dtpPaidOn" };
        private readonly NumericUpDown amount = new NumericUpDown { DecimalPlaces = 2, Maximum = 9999999999999999.99m, ThousandsSeparator = true, Name = "numAmount" };
        private readonly TextBox reference = new TextBox { MaxLength = 100, Name = "txtReference" };
        private readonly Label error = new Label { ForeColor = Color.Firebrick, AutoSize = false, Height = 52, Dock = DockStyle.Fill };
        private readonly Button save = new Button { Text = "Record payment", Name = "btnSave" };
        private readonly Button cancel = new Button { Text = "Cancel", Name = "btnCancel", DialogResult = DialogResult.Cancel };
        private readonly TableLayoutPanel fields;
        private bool saving;
        private readonly Func<SubscriptionPaymentCreateDto, Task<SubscriptionPaymentDto>> post;

        internal SubscriptionPaymentForm(List<SubscriptionDto> tenants,
            Func<SubscriptionPaymentCreateDto, Task<SubscriptionPaymentDto>> postPayment = null)
        {
            post = postPayment ?? (dto => ApiClient.PostAsync<SubscriptionPaymentDto>("api/subscriptions/payments", dto));
            Text = "Record subscription payment"; StartPosition = FormStartPosition.CenterParent;
            AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(555, 420); MinimumSize = new Size(490, 410);
            UiTheme.StyleForm(this);
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(15) };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var intro = new Label { Text = "Record money already received. This does not charge a tenant or activate its subscription.",
                Height = 44, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            root.Controls.Add(intro, 0, 0);
            fields = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2, RowCount = 5, Padding = new Padding(2) };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150)); fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 5; i++) fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            void Field(string label, Control input, int row)
            {
                fields.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0,7,4,7) }, 0, row);
                input.Anchor = AnchorStyles.Left | AnchorStyles.Right; input.Margin = new Padding(0,7,8,7);
                fields.Controls.Add(input, 1, row);
            }
            tenant.DisplayMember = "Label"; tenant.ValueMember = "Id";
            tenant.DataSource = (tenants ?? new List<SubscriptionDto>()).Select(t => new { t.Id, Label = t.CompanyName + " (" + t.Code + ") — " + t.TenantTier }).ToList();
            tenant.SelectedIndex = -1;
            method.Items.AddRange(Lookups.PaymentMethods); method.SelectedIndex = -1;
            Field("Tenant *", tenant, 0); Field("Payment date *", date, 1); Field("Amount (PHP) *", amount, 2);
            Field("Payment method *", method, 3); Field("Receipt / reference *", reference, 4);
            var editor = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
            editor.Controls.Add(fields); root.Controls.Add(editor, 0, 1); root.Controls.Add(error, 0, 2);
            var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true,
                FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0,4,0,0) };
            UiTheme.StylePrimary(save); UiTheme.StyleSecondary(cancel); UiTheme.PadToolbarButton(save); UiTheme.PadToolbarButton(cancel);
            footer.Controls.Add(cancel); footer.Controls.Add(save); root.Controls.Add(footer, 0, 3);
            Controls.Add(root); AcceptButton = save; CancelButton = cancel;
            Shown += (s,e) => tenant.SelectedIndex = -1;
            save.Click += async (s,e) => await SaveAsync();
            FormClosing += (s,e) => { if (saving && DialogResult != DialogResult.OK) e.Cancel = true; };
        }

        private async Task SaveAsync()
        {
            if (saving) return;
            var dto = new SubscriptionPaymentCreateDto { PaymentKey = paymentKey, TenantId = tenant.SelectedValue is int id ? id : 0,
                PaidOn = date.Value.Date, Amount = amount.Value, Method = method.SelectedItem as string, Reference = reference.Text.Trim() };
            string validation = PlatformBilling.ValidatePayment(dto, DateTime.Today);
            if (validation != null) { error.Text = validation; return; }
            saving = true; fields.Enabled = save.Enabled = cancel.Enabled = false; save.Text = "Recording…";
            try
            {
                await post(dto);
                DialogResult = DialogResult.OK; Close();
            }
            catch (Exception ex) { error.Text = ex is ApiException ? ex.Message : "Could not confirm receipt. Retry with the same details or refresh income."; }
            finally
            {
                saving = false;
                if (!IsDisposed) { fields.Enabled = save.Enabled = cancel.Enabled = true; save.Text = "Record payment"; }
            }
        }
    }
}
