using System;

namespace ITEQ.Server.Domain.Entities
{
    public class VatRate
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
        public decimal Rate { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class VatCategory
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
        public Guid VatRateId { get; set; }
        public bool IsInclusive { get; set; } = false;
    }

    public class VatPosting
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid SalesOrderId { get; set; }
        public decimal Amount { get; set; }
        public decimal VatAmount { get; set; }
        public DateTime Date { get; set; }
        public string Reference { get; set; } = string.Empty;
    }

    public class Vat
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
        public decimal Rate { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    }
}
