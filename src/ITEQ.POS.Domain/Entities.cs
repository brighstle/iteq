using System;
using System.Collections.Generic;

namespace ITEQ.POS.Domain
{
    public class PosTerminal
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public string Code { get; set; } = string.Empty;
    }
    public class PosShift
    {
        public Guid Id { get; set; }
        public Guid TerminalId { get; set; }
        public string CashierUser { get; set; } = string.Empty;
        public DateTime OpenedAt { get; set; }
        public DateTime? ClosedAt { get; set; }
        public decimal? Totals { get; set; }
    }
    public class PosSale
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public Guid TerminalId { get; set; }
        public Guid ShiftId { get; set; }
        public string ReceiptNo { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime SoldAt { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public decimal GrandTotal { get; set; }
        public ICollection<PosSaleLine> Lines { get; set; } = new List<PosSaleLine>();
        public ICollection<PosPayment> Payments { get; set; } = new List<PosPayment>();
    }
    public class PosSaleLine
    {
        public Guid Id { get; set; }
        public Guid SaleId { get; set; }
        public Guid ProductId { get; set; }
        public decimal Qty { get; set; }
        public decimal UnitPrice { get; set; }
        public string VatCode { get; set; } = string.Empty;
        public decimal LineTotal { get; set; }
    }
    public class PosPayment
    {
        public Guid Id { get; set; }
        public Guid SaleId { get; set; }
        public string Method { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Reference { get; set; } = string.Empty;
    }
    public class OutboxMessage
    {
        public Guid Id { get; set; }
        public string Type { get; set; } = string.Empty;
        public string PayloadJson { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";
        public int Retries { get; set; }
        public DateTime NextAttemptAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
