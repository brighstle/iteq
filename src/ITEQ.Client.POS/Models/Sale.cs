using System;
using System.Collections.Generic;

namespace ITEQ.Client.POS.Models
{
    public class Sale
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime Date { get; set; }
        public decimal Total { get; set; }
        public List<SaleItem> Items { get; set; } = new();
        public string Reference { get; set; } = string.Empty;
        public bool Synced { get; set; } = false;
    }

    public class SaleItem
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid SaleId { get; set; }
        public Guid ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
    }
}
