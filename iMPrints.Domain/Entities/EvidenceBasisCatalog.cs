using System;
using System.Collections.Generic;
using System.Linq;

namespace iMPrints.Domain.Entities
{
    public sealed class EvidenceBasisDefinition
    {
        public string Type { get; }
        public string Key { get; }
        public string Title { get; }
        public string Formula { get; }
        public string ReportColumns { get; }
        public bool CampaignEligible { get; }
        public int Version => Key == "M5" || Key == "V4" ? 4 : 3;
        public EvidenceBasisDefinition(string type, string key, string title, string formula, string columns, bool eligible)
        { Type = type; Key = key; Title = title; Formula = formula; ReportColumns = columns; CampaignEligible = eligible; }
    }
    public static class EvidenceBasisCatalog
    {
        public static IReadOnlyList<EvidenceBasisDefinition> All { get; } = Array.AsReadOnly(new[] {
            new EvidenceBasisDefinition("KPI", "KPI_FULFILLMENT", "Order Fulfillment Rate", "100 × deliveries on or before promise / deliveries in period", "PrintOrders,DeliveryEvents", true),
            new EvidenceBasisDefinition("KPI", "KPI_AOV", "Average Order Value", "Sum of TotalAmount / count of orders placed in period", "PrintOrders", true),
            new EvidenceBasisDefinition("KPI", "KPI_QUOTE", "Quote-to-Order Conversion Rate", "100 × linked orders / quotes issued in period (current outcome)", "Quotations,PrintOrders", true),
            new EvidenceBasisDefinition("KPI", "KPI_RETENTION", "Customer Retention Rate", "100 × customers with at least two orders / purchasing customers in trailing 12 months", "PrintOrders,Customers", true),
            new EvidenceBasisDefinition("KPI", "KPI_LEAD_CONVERSION", "Lead Conversion Rate", "100 × converted / leads created in period (current stage)", "Leads", true),
            new EvidenceBasisDefinition("KPI", "KPI_REDEMPTION", "Promotion Redemption Rate", "100 × distinct redeemers through period end / distinct eligible customers of overlapping promotions", "PromotionAudience,Promotions,Customers", true),
            new EvidenceBasisDefinition("Graph", "G1", "Order Value Distribution", "PERCENTILE_CONT of TotalAmount, linear interpolation at (N−1) × p", "PrintOrders", true),
            new EvidenceBasisDefinition("Graph", "G2", "Turnaround Time Distribution", "Count by calendar days between confirmation and delivery for deliveries in range", "PrintOrders,DeliveryEvents", true),
            new EvidenceBasisDefinition("Graph", "G3", "Monthly Revenue Growth", "Sum of order totals by order month. MoM compares adjacent displayed buckets, including partial months", "PrintOrders", true),
            new EvidenceBasisDefinition("Graph", "G4", "Customer Acquisition Growth", "Count first-ever orders by order month, ties broken by order ID", "PrintOrders,Customers", true),
            new EvidenceBasisDefinition("Graph", "G5", "Lead Conversion Funnel", "Count leads created in range by current open or converted stage. Lost excluded, Interested retained as a legacy stage", "Leads", true),
            new EvidenceBasisDefinition("Graph", "G6", "Lead Source Conversion", "Count leads created in range by source and current outcome", "Leads", true)
        });
        public static EvidenceBasisDefinition Find(string type, string key) => All.FirstOrDefault(x => x.Type == type && x.Key == key) ?? Primary.FirstOrDefault(x=>x.Type==type && x.Key==key);
        private static readonly EvidenceBasisDefinition[] Primary = {
            new EvidenceBasisDefinition("KPI","M1","Revenue vs target","See selected period","",true),
            new EvidenceBasisDefinition("KPI","M2","On-time delivery","See selected period","",true),
            new EvidenceBasisDefinition("KPI","M3","Repeat customers","See selected period","",true),
            new EvidenceBasisDefinition("KPI","M4","Lead conversion","See selected period","",true),
            new EvidenceBasisDefinition("KPI","M5","Satisfaction","See selected period","",true),
            new EvidenceBasisDefinition("KPI","M6","Production health","See selected period","",false),
            new EvidenceBasisDefinition("Graph","V1","Revenue growth trend","See selected period","",true),
            new EvidenceBasisDefinition("Graph","V2","Revenue share by service","See selected period","",true),
            new EvidenceBasisDefinition("Graph","V3","Customer value percentile","See selected period","",true),
            new EvidenceBasisDefinition("Graph","V4","Lead funnel","See selected period","",true),
            new EvidenceBasisDefinition("Graph","V5","Lead sources by month","See selected period","",true),
            new EvidenceBasisDefinition("Graph","V6","Customer growth","See selected period","",true)
        };
    }
    public static class CampaignGovernance
    {
        public const string LegacyUnverified = "LegacyUnverified";
        public const string Verified = "Verified";
        public const string Draft = "Draft";
        public const string Pending = "Pending";
        public const string Approved = "Approved";
        public const string Rejected = "Rejected";
        public const string PendingSync = "PendingSync";
        public const string Confirmed = "Confirmed";
        public const string Conflict = "Conflict";
        public const string TenantBSingleSite = "SINGLE_SITE";
        public static bool ValidSchedule(DateTime? start, DateTime? end) => start.HasValue && end.HasValue && end.Value >= start.Value;
        public static bool SeparateActors(int? maker, int? approver) => maker.HasValue && approver.HasValue && maker.Value > 0 && approver.Value > 0 && maker.Value != approver.Value;
    }
}
