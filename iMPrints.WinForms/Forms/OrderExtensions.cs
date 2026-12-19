using System;
using System.Data;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Services;

namespace iMPrints.WinForms.Forms
{
    public partial class PrintOrderManagementForm
    {
        private void AddOrderTools()
        {
            var quotes = new TabPage("Quotations") { BackColor = UiTheme.Surface, Padding = new Padding(12) };
            var delivery = new TabPage("Delivery") { BackColor = UiTheme.Surface, Padding = new Padding(12) };
            tabs.TabPages.AddRange(new[] { quotes, delivery });
            var actions = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
            var list = new DataGridView { Dock = DockStyle.Fill };
            var lines = new DataGridView { Dock = DockStyle.Fill };
            foreach (var grid in new[] { list, lines })
            {
                UiTheme.StyleGrid(grid);
                grid.ReadOnly = true;
                grid.MultiSelect = false;
                grid.AllowUserToAddRows = grid.AllowUserToDeleteRows = false;
                grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            }
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            layout.Controls.Add(list, 0, 0);
            layout.Controls.Add(lines, 0, 1);
            quotes.Controls.Add(layout);
            quotes.Controls.Add(actions);
            var status = new Label { Text = "Prepare an unsaved order, then issue it as a quotation. Select a row to view its items.", Dock = DockStyle.Top, Height = 40 };
            quotes.Controls.Add(status);

            Button ActionButton(Control parent, string text, Func<Task> run)
            {
                var button = new Button { Text = text, Height = 38, AutoSize = true };
                UiTheme.StylePrimary(button);
                button.Click += async (s, e) =>
                {
                    using var operation = UiOperationScope.TryBegin(this);
                    if (operation == null) return;
                    button.Enabled = false;
                    try { await run(); }
                    catch (Exception ex) { UiHelper.ShowError(ex); }
                    finally { if (!button.IsDisposed) button.Enabled = true; }
                };
                parent.Controls.Add(button);
                return button;
            }

            const string path = "api/printorders/quotes";
            async Task RefreshQuotes()
            {
                list.DataSource = await ApiClient.GetAsync<DataTable>(path);
                lines.DataSource = null;
                status.Text = "Select a quotation to view item specifications and pricing.";
            }
            ActionButton(actions, "Load quotations", RefreshQuotes);
            ActionButton(actions, "Issue from draft", async () =>
            {
                if (_order != null) { UiHelper.Warn("Start a new order draft first."); return; }
                var draft = ReadOrder();
                if (draft == null || !UiHelper.Confirm("Issue this draft as a quotation?")) return;
                int id = await ApiClient.PostAsync<int>(path, draft);
                StartNewOrder();
                tabs.SelectedTab = quotes;
                await RefreshQuotes();
                status.Text = "Issued quotation #" + id;
            });
            ActionButton(actions, "Convert to order", async () =>
            {
                if (list.CurrentRow == null) return;
                string id = list.CurrentRow.Cells["id"].Value.ToString();
                if (!UiHelper.Confirm("Create an order from quotation #" + id + "?")) return;
                var saved = await ApiClient.PostAsync<PrintOrderDto>(path + "/" + id + "/convert", new { });
                ShowOrder(saved);
                await RefreshConfirmedOrderAsync(saved.Id);
                tabs.SelectedTab = tabOrder;
                list.DataSource = lines.DataSource = null;
            });
            list.CellClick += async (s, e) =>
            {
                if (e.RowIndex < 0) return;
                using var operation = UiOperationScope.TryBegin(this);
                if (operation == null) return;
                var selected = list.Rows[e.RowIndex];
                lines.DataSource = null;
                try
                {
                    var details = await ApiClient.GetAsync<DataTable>(path + "/" + selected.Cells["id"].Value);
                    if (list.CurrentRow == selected) lines.DataSource = details;
                }
                catch (Exception ex) { UiHelper.ShowError(ex); }
            };

            var dates = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
            delivery.Controls.Add(dates);
            DateTimePicker Field(string label)
            {
                dates.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(4, 14, 4, 4) });
                var field = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 240 };
                dates.Controls.Add(field);
                return field;
            }
            var confirmed = Field("Customer confirmation");
            var promised = Field("Promised delivery");
            var delivered = Field("Actual delivery");
            ActionButton(dates, "Record delivery", async () =>
            {
                var order = _order;
                if (order == null) { UiHelper.Warn("Select a completed order first."); return; }
                if (!UiHelper.Confirm("Record delivery for " + order.OrderNumber + "? This entry cannot be edited here.")) return;
                await ApiClient.PostAsync<int>("api/printorders/" + order.Id + "/delivery", new
                {
                    Confirmed = confirmed.Value.Date,
                    Promised = promised.Value.Date,
                    Delivered = delivered.Value.Date
                });
                UiHelper.Info("Delivery recorded for " + order.OrderNumber);
            });
        }
    }
}