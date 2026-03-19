using System;
using System.Collections.Generic;

namespace ITEQ.Accounting.Domain.Entities
{
    // Customers
    public class Customer
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Status { get; set; } = "Active";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    // Vendors
    public class Vendor
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Status { get; set; } = "Active";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    // AR Invoice
    public class ARInvoice
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public Guid CustomerId { get; set; }
        public string DocumentNo { get; set; } = string.Empty;
        public string Status { get; set; } = "Draft";
        public string Currency { get; set; } = "KES";
        public decimal Subtotal { get; set; }
        public decimal TaxTotal { get; set; }
        public decimal Total { get; set; }
        public string IdempotencyKey { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? PostedAt { get; set; }
        public string PostedBy { get; set; } = string.Empty;
        public DateTime? VoidedAt { get; set; }
        public string VoidedBy { get; set; } = string.Empty;
        public string VoidReason { get; set; } = string.Empty;
        public List<ARInvoiceLine> Lines { get; set; } = new();
    }

    public class ARInvoiceLine
    {
        public Guid Id { get; set; }
        public Guid InvoiceId { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
        public Guid AccountId { get; set; }
        public Guid TaxCodeId { get; set; }
    }

    // AR Payment
    public class ARPayment
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public Guid CustomerId { get; set; }
        public string DocumentNo { get; set; } = string.Empty;
        public string Status { get; set; } = "Draft";
        public string Currency { get; set; } = "KES";
        public decimal Amount { get; set; }
        public string IdempotencyKey { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? PostedAt { get; set; }
        public string PostedBy { get; set; } = string.Empty;
        public DateTime? VoidedAt { get; set; }
        public string VoidedBy { get; set; } = string.Empty;
        public string VoidReason { get; set; } = string.Empty;
        public List<ARPaymentAllocation> Allocations { get; set; } = new();
    }

    public class ARPaymentAllocation
    {
        public Guid Id { get; set; }
        public Guid PaymentId { get; set; }
        public Guid InvoiceId { get; set; }
        public decimal Amount { get; set; }
    }

    // AR Credit Memo
    public class ARCreditMemo
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public Guid CustomerId { get; set; }
        public string DocumentNo { get; set; } = string.Empty;
        public string Status { get; set; } = "Draft";
        public string Currency { get; set; } = "KES";
        public decimal Subtotal { get; set; }
        public decimal TaxTotal { get; set; }
        public decimal Total { get; set; }
        public string IdempotencyKey { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? PostedAt { get; set; }
        public string PostedBy { get; set; } = string.Empty;
        public DateTime? VoidedAt { get; set; }
        public string VoidedBy { get; set; } = string.Empty;
        public string VoidReason { get; set; } = string.Empty;
        public List<ARCreditMemoLine> Lines { get; set; } = new();
    }

    public class ARCreditMemoLine
    {
        public Guid Id { get; set; }
        public Guid CreditMemoId { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
        public Guid AccountId { get; set; }
        public Guid TaxCodeId { get; set; }
    }

    // AP Bill
    public class APBill
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public Guid VendorId { get; set; }
        public string DocumentNo { get; set; } = string.Empty;
        public string Status { get; set; } = "Draft";
        public string Currency { get; set; } = "KES";
        public decimal Subtotal { get; set; }
        public decimal TaxTotal { get; set; }
        public decimal Total { get; set; }
        public string IdempotencyKey { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? PostedAt { get; set; }
        public string PostedBy { get; set; } = string.Empty;
        public DateTime? VoidedAt { get; set; }
        public string VoidedBy { get; set; } = string.Empty;
        public string VoidReason { get; set; } = string.Empty;
        public List<APBillLine> Lines { get; set; } = new();
    }

    public class APBillLine
    {
        public Guid Id { get; set; }
        public Guid BillId { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
        public Guid AccountId { get; set; }
        public Guid TaxCodeId { get; set; }
    }

    // AP Payment
    public class APPayment
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public Guid VendorId { get; set; }
        public string DocumentNo { get; set; } = string.Empty;
        public string Status { get; set; } = "Draft";
        public string Currency { get; set; } = "KES";
        public decimal Amount { get; set; }
        public string IdempotencyKey { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? PostedAt { get; set; }
        public string PostedBy { get; set; } = string.Empty;
        public DateTime? VoidedAt { get; set; }
        public string VoidedBy { get; set; } = string.Empty;
        public string VoidReason { get; set; } = string.Empty;
        public List<APPaymentAllocation> Allocations { get; set; } = new();
    }

    public class APPaymentAllocation
    {
        public Guid Id { get; set; }
        public Guid PaymentId { get; set; }
        public Guid BillId { get; set; }
        public decimal Amount { get; set; }
    }

    // AP Vendor Credit
    public class APVendorCredit
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public Guid VendorId { get; set; }
        public string DocumentNo { get; set; } = string.Empty;
        public string Status { get; set; } = "Draft";
        public string Currency { get; set; } = "KES";
        public decimal Subtotal { get; set; }
        public decimal TaxTotal { get; set; }
        public decimal Total { get; set; }
        public string IdempotencyKey { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? PostedAt { get; set; }
        public string PostedBy { get; set; } = string.Empty;
        public DateTime? VoidedAt { get; set; }
        public string VoidedBy { get; set; } = string.Empty;
        public string VoidReason { get; set; } = string.Empty;
        public List<APVendorCreditLine> Lines { get; set; } = new();
    }

    public class APVendorCreditLine
    {
        public Guid Id { get; set; }
        public Guid VendorCreditId { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
        public Guid AccountId { get; set; }
        public Guid TaxCodeId { get; set; }
    }
}
