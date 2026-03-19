using System;
using System.Collections.Generic;

namespace ITEQ.Server.Domain.Entities
{
    public class SalesOrder
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid CustomerId { get; set; }
        public DateTime OrderDate { get; set; } = DateTime.UtcNow;
        public string Reference { get; set; } = string.Empty;
        public string Status { get; set; } = "PENDING";
        public decimal Total { get; set; }
        public Guid BranchId { get; set; }
        public bool IsActive { get; set; } = true;

        public ICollection<SalesOrderItem> Items { get; set; } = new List<SalesOrderItem>();
    }

    public class SalesOrderItem
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid SalesOrderId { get; set; }
        public Guid ProductId { get; set; }
        public decimal Qty { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
        public SalesOrder? SalesOrder { get; set; }
    }

    public class Invoice
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid CustomerId { get; set; }
        public Guid? SalesOrderId { get; set; }
        public DateTime InvoiceDate { get; set; } = DateTime.UtcNow;
        public DateTime DueDate { get; set; }
        public string Reference { get; set; } = string.Empty;
        public string Status { get; set; } = "OPEN";
        public decimal Amount { get; set; }
        public decimal AmountPaid { get; set; }
        public decimal Balance => Amount - AmountPaid;
        public Guid BranchId { get; set; }
    }

    public class Payment
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid CustomerId { get; set; }
        public Guid? InvoiceId { get; set; }
        public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
        public string Method { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Reference { get; set; } = string.Empty;
        public Guid BranchId { get; set; }
    }
}
