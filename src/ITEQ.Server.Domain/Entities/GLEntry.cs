using System;

namespace ITEQ.Server.Domain.Entities
{
    public class GLEntry
    {
        public Guid Id { get; set; }
        public Guid JournalId { get; set; }
        public Guid AccountId { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public string Description { get; set; } = string.Empty;
        public GLJournal? Journal { get; set; }
        public ChartOfAccount? Account { get; set; }
    }
}