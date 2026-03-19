using System;
using System.Collections.Generic;

namespace ITEQ.Server.Domain.Entities
{
    public class Product
    {
        public Guid Id { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string? Barcode { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        public decimal CostPrice { get; set; }
        public decimal SellPrice { get; set; }
        public string Unit { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

    public class StockEntry
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal Cost { get; set; }
        public string Reference { get; set; } = string.Empty;
        public DateTime Date { get; set; }
    }
}
