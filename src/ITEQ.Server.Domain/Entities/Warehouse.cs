using System;
using System.Collections.Generic;

namespace ITEQ.Server.Domain.Entities
{
    public class Warehouse
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

    public class Bin
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid WarehouseId { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

    public class StockTransfer
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid ProductId { get; set; }
        public Guid FromWarehouseId { get; set; }
        public Guid? FromBinId { get; set; }
        public Guid ToWarehouseId { get; set; }
        public Guid? ToBinId { get; set; }
        public int Quantity { get; set; }
        public DateTime Date { get; set; }
        public string Reference { get; set; } = string.Empty;
    }
}
