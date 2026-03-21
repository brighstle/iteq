using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace ITEQ.Server.Domain.Entities
{
    /// <summary>
    /// Customer entity mapped to public.POSCustomers table
    /// </summary>
    [Table("POSCustomers", Schema = "public")]
    public class POSCustomer
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public decimal Credit { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// Product entity mapped to iteq.products table
    /// </summary>
    public class POSProduct
    {
        public long Id { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string? Barcode { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal CostPrice { get; set; }
        public decimal SellPrice { get; set; }
        public decimal TaxRate { get; set; } = 0m;
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Navigation
        public ICollection<POSInventory> InventoryRecords { get; set; } = new List<POSInventory>();
        public ICollection<POSSaleItem> SaleItems { get; set; } = new List<POSSaleItem>();
        public ICollection<POSStockMove> StockMoves { get; set; } = new List<POSStockMove>();
    }

    /// <summary>
    /// Inventory entity mapped to iteq.inventory table
    /// Tracks stock levels per store/product combination
    /// </summary>
    public class POSInventory
    {
        public long StoreId { get; set; }
        public long ProductId { get; set; }
        public long QtyOnHand { get; set; }
        public long? ReorderLevel { get; set; }
        public DateTime LastCountDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Navigation
        public POSProduct Product { get; set; } = null!;
    }

    /// <summary>
    /// Sales entity mapped to iteq.sales table
    /// </summary>
    public class POSSale
    {
        public long Id { get; set; }
        public string SaleNo { get; set; } = string.Empty;
        public long StoreId { get; set; }
        public long? CustomerId { get; set; }
        public long? CashierId { get; set; }
        public DateTime SaleDate { get; set; }
        public decimal Subtotal { get; set; }
        public decimal DiscountTotal { get; set; }
        public decimal TaxTotal { get; set; }
        public decimal Total { get; set; }
        public string Status { get; set; } = "COMPLETED";
        public string Notes { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Navigation
        public ICollection<POSSaleItem> Items { get; set; } = new List<POSSaleItem>();
        public ICollection<POSPayment> Payments { get; set; } = new List<POSPayment>();
    }

    /// <summary>
    /// Sale Items entity mapped to iteq.sale_items table
    /// Individual line items within a sale
    /// </summary>
    public class POSSaleItem
    {
        public long Id { get; set; }
        public long SaleId { get; set; }
        public long ProductId { get; set; }
        public long Qty { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TaxRate { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal LineTotal { get; set; }
        public DateTime CreatedAt { get; set; }

        // Navigation
        public POSSale Sale { get; set; } = null!;
        public POSProduct Product { get; set; } = null!;
    }

    /// <summary>
    /// Payments entity mapped to iteq.payments table
    /// Tracks payment details for sales
    /// </summary>
    public class POSPayment
    {
        public long Id { get; set; }
        public long SaleId { get; set; }
        public string Method { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string RefNo { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

        // Navigation
        public POSSale Sale { get; set; } = null!;
    }

    /// <summary>
    /// Stock Move entity mapped to iteq.stock_moves table
    /// Tracks inventory ledger entries (sales, transfers, adjustments, etc.)
    /// </summary>
    public class POSStockMove
    {
        public long Id { get; set; }
        public long ProductId { get; set; }
        public long StoreId { get; set; }
        public string MoveType { get; set; } = string.Empty;
        public long Qty { get; set; }
        public decimal UnitCost { get; set; }
        public string ReferenceType { get; set; } = string.Empty;
        public string ReferenceId { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public DateTime MoveDate { get; set; }
        public DateTime CreatedAt { get; set; }

        // Navigation
        public POSProduct Product { get; set; } = null!;
    }
}
