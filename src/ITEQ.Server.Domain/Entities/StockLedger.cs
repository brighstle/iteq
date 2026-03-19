using System;

namespace ITEQ.Server.Domain.Entities
{
    public class StockLedger
    {
        public Guid Id { get; set; }
        public Guid ProductId { get; set; }
        public Guid WarehouseId { get; set; }
        public Guid? BinId { get; set; }
        public DateTime Date { get; set; }
        public decimal QtyIn { get; set; }
        public decimal QtyOut { get; set; }
        public decimal Balance { get; set; }
        public Guid BranchId { get; set; }
        public Guid? DepartmentId { get; set; }
        public Guid? CostCenterId { get; set; }
        public string? Reference { get; set; }
        public string? CreatedBy { get; set; }
    }
}