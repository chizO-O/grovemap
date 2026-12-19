using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    /// <summary>Audit Log: append-only audit trail, including retention reasons and BI evidence.</summary>
    public partial class AuditLogForm : Form
    {
        public AuditLogForm()
        {
            InitializeComponent();
            TopLevel = false;
            FormBorderStyle = FormBorderStyle.None;
            Dock = DockStyle.Fill;
            ShowInTaskbar = false;
        }

        private async void AuditLogForm_Load(object sender, EventArgs e) => await LoadAsync();

        private async void Refresh_Click(object sender, EventArgs e) => await LoadAsync();

        private async Task LoadAsync()
        {
            try
            {
                var rows = await ApiClient.GetAsync<AuditLogDto[]>("api/audit");
                dgvAudit.DataSource = rows;
                UiTheme.StyleGrid(dgvAudit);
            }
            catch (ApiException ex)
            {
                MessageBox.Show(this, ex.Message, "Audit Log", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
