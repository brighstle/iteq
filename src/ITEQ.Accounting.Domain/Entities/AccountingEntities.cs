using System;
using System.Collections.Generic;

namespace ITEQ.Accounting.Domain.Entities
{
    public class AuditLog
    {
        public Guid Id { get; set; }
        public string Action { get; set; } = string.Empty;
        public string Entity { get; set; } = string.Empty;
        public Guid EntityId { get; set; }
        public Guid BranchId { get; set; }
        public string ActorUser { get; set; } = "system";
        public string MetaJson { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime EventDate { get; set; }
    }
    public class ChartOfAccount
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public string AccountCode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

    public class GLJournal
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public string DocType { get; set; } = string.Empty;
        public Guid DocId { get; set; }
        public string DocNo { get; set; } = string.Empty;
        public string Memo { get; set; } = string.Empty;
        public DateTime PostedAt { get; set; }
        public string PostedBy { get; set; } = string.Empty;
        public Guid? ReversalOfId { get; set; }
    }

    public class GLEntry
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public Guid JournalId { get; set; }
        public Guid AccountId { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public Guid? DepartmentId { get; set; }
        public Guid? CostCenterId { get; set; }
        public DateTime EntryDate { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class FiscalPeriod
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        public string Status { get; set; } = "OPEN";
        public DateTime? ClosedAt { get; set; }
        public string? ClosedBy { get; set; }
    }

    public class PostingProfile
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public string ProfileCode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

    public class PostingProfileLine
    {
        public Guid Id { get; set; }
        public Guid ProfileId { get; set; }
        public string EventCode { get; set; } = string.Empty;
        public Guid DebitAccountId { get; set; }
        public Guid CreditAccountId { get; set; }
        public string Notes { get; set; } = string.Empty;
    }
}
