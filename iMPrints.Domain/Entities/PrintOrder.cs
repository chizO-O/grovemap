using System;
using System.Collections.Generic;

namespace iMPrints.Domain.Entities
{
    public class PrintOrder
    {
        public int Id { get; set; }
        // Null for single-site or legacy records whose branch is not yet established.
        public int? BranchId { get; set; }
        public Guid SyncId { get; set; }            // stable id for the future offline-sync feature
        public string OrderNumber { get; set; }     // PO-yyyyMMdd-00001
        public int CustomerId { get; set; }
        public Customer Customer { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime? DueDate { get; set; }
        public string FulfillmentMethod { get; set; }
        public string DeliveryAddress { get; set; }
        public string Notes { get; set; }
        public string Status { get; set; }
        public string PaymentStatus { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Discount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal AmountPaid { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string RecordedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public ICollection<PrintOrderItem> Items { get; set; } = new List<PrintOrderItem>();
        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    }

    public class PrintOrderItem
    {
        public int Id { get; set; }
        public int PrintOrderId { get; set; }
        public PrintOrder PrintOrder { get; set; }
        public int PrintServiceId { get; set; }
        public PrintService PrintService { get; set; }
        public string ServiceName { get; set; }     // snapshot so old orders keep their name/price
        public string Specification { get; set; }   // paper size, material, finish, colors, file notes
        public int Quantity { get; set; }
        public decimal? Width { get; set; }
        public decimal? Height { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
    }

    public class Payment
    {
        public int Id { get; set; }
        public Guid SyncId { get; set; }
        public int PrintOrderId { get; set; }
        public PrintOrder PrintOrder { get; set; }
        public DateTime PaymentDate { get; set; }
        public decimal Amount { get; set; }
        public string Method { get; set; }
        public string ReferenceNo { get; set; }
        public string ReceivedBy { get; set; }
    }
}
