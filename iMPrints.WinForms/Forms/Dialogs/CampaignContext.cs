using System;
using System.Drawing;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Forms.Components;
using iMPrints.WinForms.Services;
using Newtonsoft.Json;

namespace iMPrints.WinForms.Forms.Dialogs
{
    /// <summary>Evidence stays accessible during editing without changing the selected basis.</summary>
    public sealed class CampaignContext : Paper
    {
        readonly VisualCard chart = new VisualCard { Expanded = true, Dock = DockStyle.Top, Height = 188 };
        readonly Button open = new Button { Text = "Inspect decision evidence  ›", Dock = DockStyle.Bottom, Height = 40 };
        readonly TextBox analysis = new TextBox { ReadOnly = true, Multiline = true, Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, ScrollBars = ScrollBars.Vertical, BackColor = Color.White };
        readonly Label title = new Label { Text = "Selected evidence", Font = UiTheme.H2, BackColor = Color.White, Dock = DockStyle.Top, Height = 36 };
        DashboardDrilldownDto evidence;
        public CampaignContext()
        {
            Padding = new Padding(16);
            Controls.Add(analysis); Controls.Add(chart); Controls.Add(title); Controls.Add(open);
            UiTheme.StylePrimary(open);
            open.Click += (s, e) =>
            {
                if (evidence?.Visual != null) { using (var dialog = new EvidenceForm(evidence, true)) dialog.ShowDialog(this); }
                else if (evidence != null) { using (var dialog = new InsightDialog(new Models.InsightRequest { Code = evidence.Code, Title = evidence.Title, Kind = evidence.Kind, From = evidence.From, To = evidence.To, SnapshotJson = JsonConvert.SerializeObject(evidence) })) dialog.ShowDialog(this); }
            };
        }
        public void Bind(string json)
        {
            try { evidence = JsonConvert.DeserializeObject<DashboardDrilldownDto>(json ?? "{}"); }
            catch (JsonException ex) { System.Diagnostics.Trace.TraceError(ex.Message); }
            open.Enabled = evidence?.Code != null;
            chart.Data = evidence?.Visual; chart.Selection = evidence?.SelectionLabel;
            analysis.Text = "BI OBSERVATION\r\n" + evidence?.AnalysisText + "\r\n\r\nBUSINESS IMPLICATION\r\n" + evidence?.ImplicationText +
                "\r\n\r\nRECOMMENDED ACTION\r\n" + evidence?.RecommendedAction + "\r\n\r\nEXPECTED OUTCOME\r\nCompare the selected measure with the prior window after the campaign ends.";
            analysis.Text = analysis.Text.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
        }
        public void ApplyDraft(TextBox solution, TextBox reason)
        {
            if (evidence == null) return;
            if (string.IsNullOrWhiteSpace(solution.Text)) solution.Text = evidence.RecommendedAction;
            if (string.IsNullOrWhiteSpace(reason.Text)) reason.Text = evidence.ImplicationText;
        }
        public void Adapt(int width)
        {
            bool compact = width < 1030;
            if (compact) { Dock = DockStyle.Top; Height = 68; }
            else { Dock = DockStyle.Right; Width = Math.Min(440, width / 3); }
            chart.Visible = !compact && chart.Data != null; analysis.Visible = title.Visible = !compact;
        }
    }
}