using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using iMPrints.Domain.Dtos;
using iMPrints.WinForms.Forms.Components;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace iMPrints.WinForms.Services
{
    /// <summary>Exports the already-authorized evidence payload, never a new query or the currently selected grid rows.</summary>
    internal static class ReportPdfExporter
    {
        internal static byte[] CaptureVisual(DashboardDrilldownDto report)
        {
            if (report?.Visual == null || string.IsNullOrWhiteSpace(report.Visual.Code)) return null;
            using var card = new VisualCard { Size = new Size(1100, 770), Data = report.Visual, Selection = report.SelectionLabel, Expanded = true };
            using var bitmap = new Bitmap(card.Width, card.Height);
            card.DrawToBitmap(bitmap, new Rectangle(Point.Empty, card.Size));
            using var stream = new MemoryStream();
            bitmap.Save(stream, ImageFormat.Png);
            return stream.ToArray();
        }

        internal static async Task ExportAsync(Form owner, Button button, DashboardDrilldownDto report,
            bool snapshot, Func<byte[]> captureChart = null, string reconciliation = null)
        {
            if (report == null) { UiHelper.Warn("Load a report before exporting."); return; }
            string code = string.IsNullOrWhiteSpace(report.Code) ? "report" : report.Code;
            string filename = string.Concat(code.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c))
                + (report.BranchId.HasValue ? "-branch-" + report.BranchId : "")
                + (report.From == default ? "" : "-" + report.From.ToString("yyyyMMdd"))
                + (report.To == default ? "" : "-" + report.To.ToString("yyyyMMdd")) + "-evidence.pdf";
            using var dialog = new SaveFileDialog
            {
                Title = "Save evidence report as PDF", Filter = "PDF document (*.pdf)|*.pdf",
                DefaultExt = "pdf", AddExtension = true, OverwritePrompt = true,
                CheckPathExists = true, ValidateNames = true, FileName = filename
            };
            if (dialog.ShowDialog(owner) != DialogResult.OK) return;
            if (!string.Equals(Path.GetExtension(dialog.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
            {
                UiHelper.Warn("Please use a .pdf filename.");
                return;
            }
            // Capture identity now, not from a potentially changed workspace on a background thread.
            string company = Session.Company, tier = Session.Tier;
            string branch = report.BranchId.HasValue && report.BranchId == Session.WorkspaceBranchId
                ? Session.WorkspaceBranchName : null;
            string username = Session.Username;
            byte[] chart = null;
            string chartNote = null;
            button.Enabled = false;
            owner.UseWaitCursor = true;
            try
            {
                try { chart = captureChart?.Invoke(); }
                catch (Exception) { chartNote = "Chart image could not be rendered; the recorded chart values are included below."; }
                string path = dialog.FileName;
                await Task.Run(() => Save(path, report, snapshot, company, tier, branch, username, chart, chartNote, reconciliation));
                if (!owner.IsDisposed)
                    MessageBox.Show(owner, "PDF report saved successfully.\n\n" + path, "Export PDF", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                if (!owner.IsDisposed) UiHelper.Warn("Could not save the PDF: " + ex.Message);
            }
            finally
            {
                if (!owner.IsDisposed) owner.UseWaitCursor = false;
                if (!button.IsDisposed) button.Enabled = true;
            }
        }

        // Scope comes from the report identity, not the selected workspace or caller's labels.
        internal static string ReportScope(DashboardDrilldownDto report, string tier, string branchName, bool snapshot)
        {
            if (report.Code == "PLATFORM-INCOME") return "Platform — all managed tenant subscriptions";
            if (report.BranchId.HasValue)
                return (string.IsNullOrWhiteSpace(branchName) ? "" : branchName + " — ") + "Branch #" + report.BranchId;
            return string.Equals(tier, "Enterprise", StringComparison.OrdinalIgnoreCase)
                ? (snapshot ? "Branch not specified in saved evidence" : "All authorized branches")
                : "Tenant-wide (single-site)";
        }

        /// <summary>Creates a genuine multipage PDF with selectable text and the original chart, if available.</summary>
        internal static void Save(string path, DashboardDrilldownDto report, bool snapshot,
            string company, string tier, string branchName, string username, byte[] chart = null,
            string chartNote = null, string reconciliation = null)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            if (!string.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("The report filename must end with .pdf.", nameof(path));
            path = Path.GetFullPath(path);
            string temporary = Path.Combine(Path.GetDirectoryName(path), "." + Guid.NewGuid().ToString("N") + ".pdf");
            try
            {
                using (var stream = chart == null ? null : new MemoryStream(chart, 0, chart.Length, false, true))
                using (var image = stream == null ? null : XImage.FromStream(stream))
                using (var doc = new PdfDocument())
                {
                    doc.Info.Title = report.Title ?? "iMPrints CRM evidence report";
                    doc.Info.Author = "iMPrints CRM";
                    bool platformIncome = report.Code == "PLATFORM-INCOME";
                    doc.Info.Subject = platformIncome ? "Platform subscription collections and fee projections" : "KPI, graph and supporting evidence";
                    string branch = ReportScope(report, tier, branchName, snapshot);
                    string period = report.From != default && report.To != default
                        ? report.From.ToString("dd MMM yyyy") + " – " + report.To.ToString("dd MMM yyyy")
                        : report.RangeLabel;
                    var rows = report.Rows ?? new List<DrilldownRowDto>();
                    using (var p = new PageLayout(doc, Value(company), branch))
                    {
                        p.Heading(Value(report.Title), 22);
                        p.Field("Organization / subscription", Value(company) + " / " + Value(tier));
                        p.Field("Scope", branch);
                        p.Field("Reporting period", period);
                        p.Field("Evidence type", platformIncome ? "Loaded subscription receipts and separately identified fee projections" : snapshot ? "Original saved evidence (read-only)" : "Live evidence as loaded in this report");
                        p.Field("Exported by / local time", Value(username) + " · " + DateTimeOffset.Now.ToString("dd MMM yyyy HH:mm zzz"));
                        p.Field("Basis", Value(report.Code) + " · Definition version " + (report.BasisDefinitionVersion > 0 ? report.BasisDefinitionVersion.ToString() : "not recorded"));
                        p.Field("Selection", string.IsNullOrWhiteSpace(report.SelectionLabel) ? "Entire report" : report.SelectionLabel);
                        if (report.SelectionValue.HasValue) p.Field("Selection value", report.SelectionValue.Value.ToString("G", CultureInfo.InvariantCulture));
                        p.Field("Result", report.FinalValue);
                        if (!string.IsNullOrWhiteSpace(report.GroupTotal)) p.Field("Group total", report.GroupTotal);
                        p.Field("Reconciliation", string.IsNullOrWhiteSpace(reconciliation) ? report.ReconcilesWith : reconciliation);
                        p.Field("Evidence rows", rows.Count + " included" + (report.RowCount != rows.Count ? " (reported count: " + report.RowCount + ")" : ""));
                        if (report.Totals != null && report.Totals.Count > 0)
                        {
                            p.Heading("Report totals");
                            foreach (var total in report.Totals) p.Field(total.Label, total.Value);
                        }
                        if (image != null || report.Visual != null || (report.SupportPoints?.Count ?? 0) > 0)
                        {
                            p.Heading("Graph / KPI evidence");
                            if (report.Visual != null)
                            {
                                p.Field("Visual", report.Visual.Title);
                                p.Field("Basis and display", Value(report.Visual.Basis) + " · " + Value(report.Visual.Display));
                                p.Paragraph(report.Visual.Caption);
                                p.Paragraph(report.Visual.Note);
                                if (report.Visual.Level.HasValue) p.Field("Level", report.Visual.Level.Value.ToString("G", CultureInfo.InvariantCulture));
                            }
                            if (image != null) p.Image(image);
                            else p.Paragraph(chartNote ?? "No rendered chart image is available. Recorded values follow.");
                            if ((report.Visual?.Points?.Count ?? 0) > 0)
                                p.Table("Recorded graph values",
                                    new[] { "Point", "Value", "Secondary value", "Size", "Band" },
                                    report.Visual.Points.Select(pt => new[] { pt.Label, pt.Value.ToString("G", CultureInfo.InvariantCulture),
                                        pt.SecondaryValue?.ToString("G", CultureInfo.InvariantCulture), pt.Size?.ToString("G", CultureInfo.InvariantCulture), pt.Band }).ToList());
                            if ((report.SupportPoints?.Count ?? 0) > 0)
                                p.Table("Supporting chart values (" + Value(report.SupportChartType) + ")",
                                    new[] { "Point", "Value", "Size" }, report.SupportPoints.Select(pt => new[] { pt.Label,
                                        pt.Value.ToString("R", CultureInfo.InvariantCulture), pt.Size.ToString("R", CultureInfo.InvariantCulture) }).ToList());
                        }
                        p.Heading(platformIncome ? "Report interpretation" : "Analysis and recommended action");
                        p.Field("Analysis", report.AnalysisText);
                        p.Field("Business implication", report.ImplicationText);
                        p.Field("Recommended action", report.RecommendedAction);
                        p.Heading("Calculation and data sources");
                        p.Field("Formula", report.FormulaText);
                        p.Field("Source tables", string.Join(", ", report.SourceTables ?? new List<string>()));
                        var columns = report.Columns ?? new List<DrilldownColumnDto>();
                        // Keep the exact record ordering; wide tables are broken into groups with the same row number.
                        if (rows.Count == 0) { p.Heading("Supporting records"); p.Paragraph("No supporting records for the selected report."); }
                        else if (columns.Count == 0) { p.Heading("Supporting records"); p.Paragraph("No column definitions were recorded.");
                            var keys = rows.SelectMany(r => r.Cells == null ? Enumerable.Empty<string>() : (IEnumerable<string>)r.Cells.Keys).Distinct().ToList();
                            columns = keys.Select(k => new DrilldownColumnDto { Name = k, Header = k }).ToList();
                        }
                        for (int first = 0; first < columns.Count && rows.Count > 0; first += 5)
                        {
                            var group = columns.Skip(first).Take(5).ToArray();
                            p.Table("Supporting records" + (columns.Count > 5 ? " — columns " + (first + 1) + "–" + (first + group.Length) + " of " + columns.Count : ""),
                                group.Select(c => string.IsNullOrWhiteSpace(c.Header) ? c.Name : c.Header).ToArray(),
                                rows.Select(r => group.Select(c => r.Cells != null && r.Cells.TryGetValue(c.Name, out var v) ? v : "").ToArray()).ToList());
                        }
                    }
                    doc.Save(temporary);
                }
                // Never leave a partial report at the chosen destination on failure.
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        private static string Value(string s) => string.IsNullOrWhiteSpace(s) ? "Not recorded" : s;

        private sealed class PageLayout : IDisposable
        {
            private const double Width = 842, Height = 595, Margin = 36, Content = Width - 2 * Margin, Bottom = Height - 43, Line = 14;
            private readonly PdfDocument document;
            private readonly string organization, scope;
            private readonly XFont body = new XFont("Segoe UI", 10, XFontStyleEx.Regular);
            private readonly XFont bold = new XFont("Segoe UI", 10, XFontStyleEx.Bold);
            private readonly XFont small = new XFont("Segoe UI", 8, XFontStyleEx.Regular);
            private readonly XSolidBrush ink = new XSolidBrush(XColor.FromArgb(25, 37, 59));
            private readonly XSolidBrush blue = new XSolidBrush(XColor.FromArgb(38, 65, 145));
            private readonly XSolidBrush muted = new XSolidBrush(XColor.FromArgb(88, 98, 116));
            private readonly XSolidBrush soft = new XSolidBrush(XColor.FromArgb(233, 239, 253));
            private XGraphics g;
            private double y;

            internal PageLayout(PdfDocument document, string organization, string scope)
            { this.document = document; this.organization = organization; this.scope = scope; NewPage(); }

            private void NewPage()
            {
                g?.Dispose();
                var page = document.AddPage();
                page.Width = XUnit.FromPoint(Width); page.Height = XUnit.FromPoint(Height);
                g = XGraphics.FromPdfPage(page);
                g.DrawString("iMPrints CRM  |  EVIDENCE REPORT", bold, blue, new XPoint(Margin, 25));
                g.DrawLine(new XPen(XColor.FromArgb(207, 216, 236)), Margin, 34, Width - Margin, 34);
                g.DrawLine(new XPen(XColor.FromArgb(207, 216, 236)), Margin, Height - 33, Width - Margin, Height - 33);
                var footer = Wrap(organization + " · " + scope, small, Content - 80)[0];
                g.DrawString(footer, small, muted, new XPoint(Margin, Height - 18));
                g.DrawString("Page " + document.PageCount, small, muted, new XPoint(Width - Margin - 56, Height - 18));
                y = 47;
            }

            private void Ensure(double height) { if (y + height > Bottom) NewPage(); }

            // Unicode text is kept as PDF text; explicit line wrapping prevents clipped cells
            // and also splits very long unbroken identifiers without dropping content.
            private List<string> Wrap(string value, XFont font, double width)
            {
                var output = new List<string>();
                foreach (var para in (value ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Replace("\t", "    ").Split('\n'))
                {
                    string line = "";
                    var elements = StringInfo.GetTextElementEnumerator(para);
                    while (elements.MoveNext())
                    {
                        string token = elements.GetTextElement();
                        if (line.Length > 0 && g.MeasureString(line + token, font).Width > width)
                        {
                            int space = line.LastIndexOf(' ');
                            if (space > 0)
                            {
                                output.Add(line.Substring(0, space));
                                line = line.Substring(space + 1);
                            }
                            else { output.Add(line); line = ""; }
                            if (line.Length > 0 && g.MeasureString(line + token, font).Width > width) { output.Add(line); line = ""; }
                        }
                        line += token;
                    }
                    output.Add(line);
                }
                return output;
            }

            internal void Heading(string title, double size = 14)
            {
                var font = new XFont("Segoe UI", size, XFontStyleEx.Bold);
                var lines = Wrap(title, font, Content);
                Ensure(size + 27);
                y += 6;
                foreach (var line in lines)
                {
                    Ensure(size + 7);
                    g.DrawString(line, font, blue, new XPoint(Margin, y + size));
                    y += size + 6;
                }
                y += 4;
            }

            internal void Paragraph(string value)
            {
                if (string.IsNullOrWhiteSpace(value)) return;
                foreach (var line in Wrap(value, body, Content))
                {
                    Ensure(Line);
                    g.DrawString(line, body, ink, new XPoint(Margin, y + 11));
                    y += Line;
                }
                y += 5;
            }

            internal void Field(string label, string value) => Paragraph(Value(label) + ": " + Value(value));

            internal void Image(XImage image)
            {
                double w = Math.Min(Content, 510), h = w * image.PixelHeight / image.PixelWidth;
                if (h > 350) { w *= 350 / h; h = 350; }
                Ensure(h + 34);
                g.DrawString("Graph as displayed in the evidence report", small, muted, new XPoint(Margin, y + 10));
                y += 18;
                g.DrawImage(image, Margin + (Content - w) / 2, y, w, h);
                y += h + 12;
            }

            internal void Table(string title, string[] headers, List<string[]> rows)
            {
                const double indexWidth = 40, pad = 5;
                double cellWidth = (Content - indexWidth) / headers.Length;
                var head = (new[] { "#" }).Concat(headers).Select((s, i) => Wrap(Value(s), bold, (i == 0 ? indexWidth : cellWidth) - 2 * pad)).ToArray();
                double headerHeight = head.Max(l => l.Count) * Line + 2 * pad;
                // Headers are controlled DTO schema labels. Reject corrupt schemas instead of generating clipped pages.
                if (headerHeight > Bottom - 150) throw new InvalidDataException("A report column heading is too long.");
                Ensure(headerHeight + 70);
                Heading(title);
                void DrawHeader()
                {
                    g.DrawRectangle(soft, Margin, y, Content, headerHeight);
                    for (int i = 0; i < head.Length; i++)
                    {
                        double x = Margin + (i == 0 ? 0 : indexWidth + (i - 1) * cellWidth);
                        for (int j = 0; j < head[i].Count; j++) g.DrawString(head[i][j], bold, blue, new XPoint(x + pad, y + pad + 11 + j * Line));
                    }
                    y += headerHeight;
                }
                Ensure(headerHeight + Line + 2 * pad);
                DrawHeader();
                for (int r = 0; r < rows.Count; r++)
                {
                    var cells = rows[r].Select(s => Wrap(s, body, cellWidth - 2 * pad)).ToArray();
                    int remaining = cells.Max(l => l.Count), offset = 0;
                    while (remaining > 0)
                    {
                        int capacity = (int)Math.Floor((Bottom - y - 2 * pad) / Line);
                        if (capacity <= 0) { NewPage(); Heading(title + " (continued)"); DrawHeader(); continue; }
                        int count = Math.Min(remaining, capacity);
                        double height = count * Line + 2 * pad;
                        if (r % 2 != 0) g.DrawRectangle(soft, Margin, y, Content, height);
                        g.DrawString((r + 1).ToString(), small, muted, new XPoint(Margin + pad, y + pad + 10));
                        for (int i = 0; i < cells.Length; i++)
                            for (int j = 0; j < count && offset + j < cells[i].Count; j++)
                                g.DrawString(cells[i][offset + j], body, ink, new XPoint(Margin + indexWidth + i * cellWidth + pad, y + pad + 11 + j * Line));
                        g.DrawLine(new XPen(XColor.FromArgb(219, 226, 238)), Margin, y + height, Width - Margin, y + height);
                        y += height; remaining -= count; offset += count;
                    }
                }
                y += 12;
            }

            public void Dispose() { g?.Dispose(); g = null; }
        }
    }
}
