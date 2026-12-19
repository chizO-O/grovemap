using System;
using System.Collections.Generic;

namespace iMPrints.Domain
{
    /// <summary>Common statistics for ordered samples and rates.</summary>
    public static class ReportingMath
    {
        /// <summary>Undefined when no observations qualify.</summary>
        public static decimal? Percent(int count, int total) => total == 0 ? (decimal?)null : Math.Round(100m * count / total, 2);
        /// <summary>Continuous quantile on a nonempty ascending sample.</summary>
        public static decimal Quantile(IReadOnlyList<decimal> sorted, decimal p)
        {
            if (sorted.Count == 0 || p < 0 || p > 1) throw new ArgumentOutOfRangeException(nameof(p));
            decimal pos = (sorted.Count - 1) * p;
            int low = (int)pos;
            return sorted[low] + (pos - low) * (sorted[(int)Math.Ceiling(pos)] - sorted[low]);
        }
    }
}