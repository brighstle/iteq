using System;
using System.Collections.Generic;

namespace ITEQ.Server.Domain.Entities
{
    public class GLJournal
    {
        public Guid Id { get; set; }
        public DateTime Date { get; set; }
        public string Reference { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public ICollection<GLEntry>? Entries { get; set; }
        public Guid BranchId { get; set; }
        public Guid? DepartmentId { get; set; }
        public Guid? CostCenterId { get; set; }
    }
}