using System;

namespace ITEQ.Server.Domain.Entities
{
    public class LoadingSheet
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Reference { get; set; } = string.Empty;  // auto-generated LS-YYYYMMDD-NNNN
        public string OrderRef { get; set; } = string.Empty;    // POS SaleNo or SalesOrder.Reference
        public string Status { get; set; } = "PENDING";         // PENDING/ASSIGNED/IN_TRANSIT/DELIVERED/CANCELLED
        public string? Driver { get; set; }
        public string? Vehicle { get; set; }
        public DateTime PlannedDate { get; set; }
        public DateTime? ActualDate { get; set; }
        public string? Notes { get; set; }
        public Guid BranchId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
