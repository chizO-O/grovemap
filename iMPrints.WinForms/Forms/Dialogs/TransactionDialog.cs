using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Services;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace iMPrints.WinForms.Forms.Dialogs
{
    /// <summary>Read-only transaction sections. Closing preserves the selected parent row.</summary>
    public sealed class TransactionDialog : Form
    {
        public TransactionDialog(TransactionDetail detail,string parent,int? branch=null)
        {
            UiTheme.StyleForm(this);
            Text = parent + "  ›  " + detail.Title;
            Size = new Size(960, 540);
            StartPosition = FormStartPosition.CenterParent;
            var tabs = new TabControl { Dock = DockStyle.Fill };
            foreach (var pair in detail.Sections)
            {
                var page = new TabPage(pair.Key);
                var grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false };
                var fields = pair.Value.SelectMany(r => r.Keys).Distinct().ToArray();
                foreach (var field in fields) grid.Columns.Add(field, field);
                foreach (var row in pair.Value) grid.Rows.Add(fields.Select(key => row.TryGetValue(key, out var v) ? v : "").ToArray());
                UiTheme.StyleGrid(grid);
                grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
                if(grid.Columns.Contains("OrderId"))grid.CellClick+=async(s,e)=>{if(e.RowIndex>=0)await OpenAsync(this,"orders/"+grid.Rows[e.RowIndex].Cells["OrderId"].Value,branch,Text);};
                page.Controls.Add(grid);
                tabs.TabPages.Add(page);
            }
            var back = new Button { Text = "Back to records", Dock = DockStyle.Bottom, Height = 42, DialogResult = DialogResult.Cancel };
            UiTheme.StyleSecondary(back);
            CancelButton = back;
            Controls.Add(tabs);
            Controls.Add(new Label { Text = detail.Summary, Font = UiTheme.H2, Dock = DockStyle.Top, Height = 62, Padding = new Padding(16) });
            Controls.Add(back);
        }

        public static async System.Threading.Tasks.Task OpenAsync(Form owner, string route, int? branch, string parent)
        {
            try
            {
                owner.UseWaitCursor = true;
                var detail = await ApiClient.GetAsync<TransactionDetail>("api/dashboard/" + route + (branch.HasValue ? "?branchId=" + branch : ""));
                if (owner.IsDisposed) return;
                using (var dialog = new TransactionDialog(detail, parent)) dialog.ShowDialog(owner);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                UiHelper.Warn("Unable to open the record. Check your access and connection.");
            }
            finally { if (!owner.IsDisposed) owner.UseWaitCursor = false; }
        }
    }
}