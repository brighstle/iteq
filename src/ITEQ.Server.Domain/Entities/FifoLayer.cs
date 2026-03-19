using System;

namespace ITEQ.Server.Domain.Entities
{
    public class FifoLayer
    {
        public Guid Id { get; set; }
        public Guid ProductId { get; set; }
        public Guid WarehouseId { get; set; }
        public Guid? BinId { get; set; }
        public DateTime Date { get; set; }
        public decimal Qty { get; set; }
        public decimal Cost { get; set; }
        public Guid BranchId { get; set; }
        public Guid? DepartmentId { get; set; }
        public Guid? CostCenterId { get; set; }
    }
}