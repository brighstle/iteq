using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Accounting.Domain.Entities;

namespace ITEQ.Accounting.Domain.Services
{
    public class PostingLine
    {
        public Guid AccountId { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public Guid? DepartmentId { get; set; }
        public Guid? CostCenterId { get; set; }
    }

        // The AccountingPostingOrchestrator class has been removed as it is now part of Infrastructure.
}
