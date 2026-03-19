using System;
using System.Collections.Generic;

namespace ITEQ.Accounting.Domain.Entities
{
    public class BankAccount
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public string BankName { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string AccountNumber { get; set; } = string.Empty;
        public string Currency { get; set; } = "KES";
        public string Status { get; set; } = "Active";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    public class BankTransaction
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public Guid BankAccountId { get; set; }
        public string DocumentNo { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // Deposit, Withdrawal, Transfer, Check
        public decimal Amount { get; set; }
        public string Status { get; set; } = "Draft";
        public string Currency { get; set; } = "KES";
        public string IdempotencyKey { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? PostedAt { get; set; }
        public string PostedBy { get; set; } = string.Empty;
        public DateTime? VoidedAt { get; set; }
        public string VoidedBy { get; set; } = string.Empty;
        public string VoidReason { get; set; } = string.Empty;
    }

    public class BankStatement
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public Guid BankAccountId { get; set; }
        public DateTime StatementDate { get; set; }
        public string FilePath { get; set; } = string.Empty;
        public string Status { get; set; } = "Imported";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class BankStatementLine
    {
        public Guid Id { get; set; }
        public Guid StatementId { get; set; }
        public DateTime TransactionDate { get; set; }
        public decimal Amount { get; set; }
        public string Reference { get; set; } = string.Empty;
        public string Status { get; set; } = "Unmatched";
        public Guid? MatchedTransactionId { get; set; }
    }

    public class BankReconciliationSession
    {
        public Guid Id { get; set; }
        public Guid BankAccountId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Status { get; set; } = "Open";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ClosedAt { get; set; }
        public string ClosedBy { get; set; } = string.Empty;
    }

    public class BankReconciliationMatch
    {
        public Guid Id { get; set; }
        public Guid SessionId { get; set; }
        public Guid StatementLineId { get; set; }
        public Guid TransactionId { get; set; }
        public decimal Amount { get; set; }
        public DateTime MatchedAt { get; set; } = DateTime.UtcNow;
        public string MatchedBy { get; set; } = string.Empty;
    }
}
