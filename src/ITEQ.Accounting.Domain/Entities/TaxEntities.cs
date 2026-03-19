using System;
using System.Collections.Generic;

namespace ITEQ.Accounting.Domain.Entities
{
    public class TaxCode
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty; // VAT16, ZERO, EXEMPT
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class TaxRate
    {
        public Guid Id { get; set; }
        public Guid TaxCodeId { get; set; }
        public decimal Rate { get; set; }
        public DateTime EffectiveDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool IsInclusive { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
