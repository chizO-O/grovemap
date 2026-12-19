using System;
using iMPrints.Domain.Constants;

namespace iMPrints.Domain.Pricing
{
    /// <summary>
    /// One pricing rule used by BOTH the API (authoritative) and the WinForms
    /// screen (live preview), so the numbers always match.
    /// </summary>
    public static class PrintPricing
    {
        public static decimal LineTotal(string pricingMethod, int quantity, decimal? width, decimal? height, decimal unitPrice)
        {
            decimal total;
            if (pricingMethod == Lookups.PricingPerSqFt)
                total = (width ?? 0m) * (height ?? 0m) * quantity * unitPrice;
            else
                total = quantity * unitPrice;
            return Math.Round(total, 2, MidpointRounding.AwayFromZero);
        }

        public static string PaymentStatusFor(decimal total, decimal paid)
        {
            if (paid <= 0m) return "Unpaid";
            return paid >= total ? "Paid" : "Partial";
        }

        /// <summary>Allowed next statuses for the order workflow.</summary>
        public static string[] NextStatuses(string current)
        {
            switch (current)
            {
                case "Pending": return new[] { "In Production", "Cancelled" };
                case "In Production": return new[] { "Ready", "Cancelled" };
                case "Ready": return new[] { "Completed", "Cancelled" };
                default: return new string[0];
            }
        }
    }
}
