using System;
using System.Collections.Generic;

namespace ITEQ.Server.Domain.Entities
{
    public class StockCount
    {
        public StockCount()
        {
            Bins = new List<StockCountBin>();
            Lines = new List<StockCountLine>();
        }
        public Guid Id { get; set; }
        public Guid BranchId { get; set; }
        public Guid WarehouseId { get; set; }
        public string Status { get; set; } = string.Empty; // DRAFT/IN_PROGRESS/POSTED/CANCELLED
        public DateTime CreatedAt { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime? PostedAt { get; set; }
        public Guid? PostedBy { get; set; }
        public ICollection<StockCountBin> Bins { get; set; }
        public ICollection<StockCountLine> Lines { get; set; }
    }

    public class StockCountBin
    {
        public Guid Id { get; set; }
        public Guid StockCountId { get; set; }
        public Guid BinId { get; set; }
        public bool IsFrozen { get; set; }
        public StockCount StockCount { get; set; } = null!;
    }

    public class StockCountLine
    {
        public Guid Id { get; set; }
        public Guid StockCountId { get; set; }
        public Guid BinId { get; set; }
        public Guid ProductId { get; set; }
        public decimal ExpectedQty { get; set; }
        public decimal? CountedQty { get; set; }
        public decimal VarianceQty => (CountedQty ?? 0) - ExpectedQty;
        public string Notes { get; set; } = string.Empty;
        public StockCount StockCount { get; set; } = null!;
    }
}