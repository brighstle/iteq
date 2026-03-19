using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;

namespace ITEQ.Server.Domain.Entities
{
    public class PosSale
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime Date { get; set; }
        public decimal Total { get; set; }
        public string Reference { get; set; } = string.Empty;
        public bool Synced { get; set; } = false;
        public List<PosSaleItem> Items { get; set; } = new();
    }

    public class PosSaleItem
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid SaleId { get; set; }
        public Guid ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
    }
}
