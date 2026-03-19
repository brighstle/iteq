using System;

namespace ITEQ.Accounting.Domain.Entities
{
    public class ClosingPeriod
    {
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public DateTime ClosingDate { get; set; }
        public string Status { get; set; } = "Locked";
        public string LockedBy { get; set; } = string.Empty;
        public DateTime LockedAt { get; set; } = DateTime.UtcNow;
    }
}
