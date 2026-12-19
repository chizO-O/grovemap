using System;
using System.Collections.Generic;

namespace iMPrints.Domain.Dtos
{
    public class PrintServiceDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public string PricingMethod { get; set; }
        public string UnitLabel { get; set; }
        public decimal UnitPrice { get; set; }
        public override string ToString() { return Name; }
    }

    public class PrintOrderItemDto
    {
        public int Id { get; set; }
        public int PrintServiceId { get; set; }
        public string ServiceName { get; set; }
        public string Specification { get; set; }
        public int Quantity { get; set; }
        public decimal? Width { get; set; }
        public decimal? Height { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
    }

    public class PaymentDto
    {
        public int Id { get; set; }
        public DateTime PaymentDate { get; set; }
        public decimal Amount { get; set; }
        public string Method { get; set; }
        public string ReferenceNo { get; set; }
        public string ReceivedBy { get; set; }
    }

    /// <summary>Row shown in the order list.</summary>
    public class PrintOrderSummaryDto
    {
        public int? BranchId { get; set; }
        public int Id { get; set; }
        public string OrderNumber { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime? DueDate { get; set; }
        public string Status { get; set; }
        public string PaymentStatus { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal AmountPaid { get; set; }
        public string RecordedBy { get; set; }
        public decimal Balance { get { return TotalAmount - AmountPaid; } }
    }

    /// <summary>Full order (header + items + payments). Used for create, update and detail.</summary>
    public class PrintOrderDto : PrintOrderSummaryDto
    {
        public Guid SyncId { get; set; }
        public string FulfillmentMethod { get; set; }
        public string DeliveryAddress { get; set; }
        public string Notes { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Discount { get; set; }
        public DateTime? CompletedAt { get; set; }
        public List<PrintOrderItemDto> Items { get; set; } = new List<PrintOrderItemDto>();
        public List<PaymentDto> Payments { get; set; } = new List<PaymentDto>();
    }

    public class StatusChangeDto
    {
        public string Status { get; set; }
    }
}
