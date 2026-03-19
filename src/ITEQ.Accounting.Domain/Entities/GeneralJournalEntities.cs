using System;
using System.Collections.Generic;

namespace ITEQ.Accounting.Domain.Entities
{
    public class GeneralJournal
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public string DocumentNo { get; set; } = string.Empty;
        public string Status { get; set; } = "Draft";
        public string Currency { get; set; } = "KES";
        public string Memo { get; set; } = string.Empty;
        public string IdempotencyKey { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? PostedAt { get; set; }
        public string PostedBy { get; set; } = string.Empty;
        public DateTime? VoidedAt { get; set; }
        public string VoidedBy { get; set; } = string.Empty;
        public string VoidReason { get; set; } = string.Empty;
        public bool IsReversing { get; set; } = false;
        public List<GeneralJournalLine> Lines { get; set; } = new();
    }

    public class GeneralJournalLine
    {
        public Guid Id { get; set; }
        public Guid JournalId { get; set; }
        public Guid AccountId { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public string Description { get; set; } = string.Empty;
    }
}
