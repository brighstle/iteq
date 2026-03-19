using System;

namespace ITEQ.Server.Domain.Entities
{
    public class EtimsOutbox
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Type { get; set; } = string.Empty; // e.g. POS_SALE, ERP_INVOICE
        public Guid RefId { get; set; }
        public string Payload { get; set; } = string.Empty;
        public DateTime Created { get; set; }
        public DateTime? LastTried { get; set; }
        public int RetryCount { get; set; }
        public string Status { get; set; } = "Pending"; // Pending, Sent, Failed
        public string? Response { get; set; }
    }
}
