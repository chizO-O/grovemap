using System;
using System.Linq;
using System.Text.RegularExpressions;
using iMPrints.Domain.Entities;

namespace iMPrints.Domain.Validation
{
    /// <summary>Exact fingerprints from the original built-in illustrative fixtures, NOT real order evidence.
    /// These are the only old rows for which a replacement/association to a known synthetic order is allowed.</summary>
    public static class DemoFeedbackSamples
    {
        public const string ComplaintDetails = "Customer reported an issue with an order and requested assistance.";
        public const string FeedbackDetails = "Customer shared feedback about print quality and overall service experience.";

        public static string Identify(string type, string subject, string details, string customerEmail)
        {
            if (type == "Complaint" && details == ComplaintDetails &&
                Regex.IsMatch(subject ?? "", @"\ASample complaint #[1-9][0-9]*\z")) return "SampleComplaint";
            if (type == "Feedback" && details == FeedbackDetails &&
                Regex.IsMatch(subject ?? "", @"\ASample customer feedback #[1-9][0-9]*\z")) return "SampleFeedback";
            if (type == "Return" && subject == "Wrong size tarpaulin" &&
                details == "Delivered 2x4 ft instead of 3x6 ft." &&
                string.Equals(customerEmail, "carlo.mendoza@email.com", StringComparison.OrdinalIgnoreCase)) return "WrongSize";
            if (type == "Complaint" && subject == "Late delivery" &&
                details == "Order was promised on Monday but delivered on Thursday." &&
                string.Equals(customerEmail, "liza.fernandez@email.com", StringComparison.OrdinalIgnoreCase)) return "LateDelivery";
            if (type == "Feedback" && subject == "Great print quality" &&
                details == "Colors were sharp and the staff were friendly." &&
                string.Equals(customerEmail, "maria.santos@email.com", StringComparison.OrdinalIgnoreCase)) return "GreatQuality";
            return null;
        }

        public static bool IsOriginalSampleOrder(PrintOrder order)
        {
            if (order == null || string.IsNullOrWhiteSpace(order.OrderNumber)) return false;
            return (order.OrderNumber.StartsWith("PO-", StringComparison.Ordinal) &&
                (order.Notes == "Sample print order." ||
                 order.Notes == "Completed this month so the revenue KPI and graph are populated.")) ||
                (order.OrderNumber.StartsWith("HIST-", StringComparison.Ordinal) &&
                 order.Notes == "Historical completed order for BI trend demo.");
        }

        public static bool CanPair(ReturnFeedback row, PrintOrder order, int? customerBranchId, bool enterprise, string kind)
        {
            if (row == null || order == null || string.IsNullOrWhiteSpace(kind) ||
                !IsOriginalSampleOrder(order) || order.CustomerId != row.CustomerId ||
                order.Status == "Cancelled" || order.OrderDate.Date > row.DateRecorded.Date ||
                (row.BranchId ?? customerBranchId) != customerBranchId ||
                (order.BranchId ?? customerBranchId) != customerBranchId ||
                enterprise != customerBranchId.HasValue || row.PrintOrderId.HasValue ||
                row.DateRecorded.Date > DateTime.Today || order.Items.Count == 0) return false;

            bool finishedBeforeRecord = order.Status == "Completed" && order.CompletedAt.HasValue &&
                order.CompletedAt.Value.Date <= row.DateRecorded.Date;
            // Named scenarios must also match the described purchased work; never attach a random service.
            if (kind == "WrongSize")
                return finishedBeforeRecord && order.Items.Any(i => i.ServiceName != null &&
                    i.ServiceName.StartsWith("Tarpaulin", StringComparison.OrdinalIgnoreCase) &&
                    ((i.Width == 3m && i.Height == 6m) || (i.Width == 6m && i.Height == 3m)));
            if (kind == "LateDelivery")
                return finishedBeforeRecord && order.FulfillmentMethod == "Delivery" && order.DueDate.HasValue &&
                    order.CompletedAt.Value.Date > order.DueDate.Value.Date;
            if (kind == "GreatQuality") return finishedBeforeRecord;
            return kind == "SampleComplaint" || kind == "SampleFeedback";
        }
    }
}
