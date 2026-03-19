using System;

namespace ITEQ.Server.Domain.Entities
{
    public class FiscalPeriod
    {
        public Guid Id { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool IsClosed { get; set; }
    }
}