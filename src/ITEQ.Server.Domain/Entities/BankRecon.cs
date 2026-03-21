using System;

namespace ITEQ.Server.Domain.Entities
{
    public class BankAccount
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
        public string AccountNumber { get; set; } = string.Empty;
        public string BankName { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

    public class BankStatement
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid BankAccountId { get; set; }
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string Reference { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsMatched { get; set; } = false;
    }

    public class MpesaSettlement
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public decimal Fees { get; set; }
        public string Reference { get; set; } = string.Empty;
        public bool IsCleared { get; set; } = false;
    }

    public class BankRecon
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid BankAccountId { get; set; }
        public DateTime ReconDate { get; set; }
        public decimal BankBalance { get; set; }
        public decimal SystemBalance { get; set; }
        public decimal Variance { get; set; }
        public string Status { get; set; } = "Pending";
        public string Notes { get; set; } = string.Empty;
    }
}
