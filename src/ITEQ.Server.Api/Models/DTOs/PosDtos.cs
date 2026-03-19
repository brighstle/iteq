using System;
using System.Collections.Generic;

namespace ITEQ.Server.Api.Models.DTOs
{
    /// <summary>
    /// Product DTOs for API requests and responses
    /// </summary>
    /// 
    public class CreateProductRequest
    {
        public string Sku { get; set; } = string.Empty;
        public string Barcode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal CostPrice { get; set; }
        public decimal SellPrice { get; set; }
        public decimal TaxRate { get; set; } = 0m;
    }

    public class UpdateProductRequest
    {
        public string? Sku { get; set; }
        public string? Barcode { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
        public decimal? CostPrice { get; set; }
        public decimal? SellPrice { get; set; }
        public decimal? TaxRate { get; set; }
        public bool? IsActive { get; set; }
    }

    public class ProductResponse
    {
        public long Id { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string Barcode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string UnitOfMeasure { get; set; } = "PCS";
        public decimal CostPrice { get; set; }
        public decimal SellPrice { get; set; }
        public decimal TaxRate { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    /// <summary>
    /// Inventory DTOs
    /// </summary>

    public class InventoryResponse
    {
        public long StoreId { get; set; }
        public long ProductId { get; set; }
        public string ProductSku { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public long QtyOnHand { get; set; }
        public long? ReorderLevel { get; set; }
        public DateTime LastCountDate { get; set; }
    }

    /// <summary>
    /// POS Sale DTOs
    /// </summary>
    /// 
    public class SaleItemRequest
    {
        public long ProductId { get; set; }
        public long Qty { get; set; }
        public decimal? UnitPrice { get; set; }
        public decimal? Discount { get; set; }
    }

    public class PaymentRequest
    {
        public string Method { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string? RefNo { get; set; }
    }

    public class CreateSaleRequest
    {
        public long StoreId { get; set; }
        public long? CustomerId { get; set; }
        public long? CashierId { get; set; }
        public DateTime? SaleDate { get; set; }
        public List<SaleItemRequest> Items { get; set; } = new();
        public List<PaymentRequest> Payments { get; set; } = new();
        public string? Notes { get; set; }
    }

    public class SaleItemResponse
    {
        public long Id { get; set; }
        public long ProductId { get; set; }
        public string ProductSku { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public long Qty { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TaxRate { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal LineTotal { get; set; }
    }

    public class PaymentResponse
    {
        public long Id { get; set; }
        public string Method { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string RefNo { get; set; } = string.Empty;
    }

    public class CreateSaleResponse
    {
        public long SaleId { get; set; }
        public string SaleNo { get; set; } = string.Empty;
        public long StoreId { get; set; }
        public DateTime SaleDate { get; set; }
        public decimal Subtotal { get; set; }
        public decimal DiscountTotal { get; set; }
        public decimal TaxTotal { get; set; }
        public decimal Total { get; set; }
        public List<SaleItemResponse> Items { get; set; } = new();
        public List<PaymentResponse> Payments { get; set; } = new();
    }

    public class SaleResponse
    {
        public long Id { get; set; }
        public string SaleNo { get; set; } = string.Empty;
        public long StoreId { get; set; }
        public long? CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public long? CashierId { get; set; }
        public DateTime SaleDate { get; set; }
        public decimal Subtotal { get; set; }
        public decimal DiscountTotal { get; set; }
        public decimal TaxTotal { get; set; }
        public decimal Total { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public List<SaleItemResponse> Items { get; set; } = new();
        public List<PaymentResponse> Payments { get; set; } = new();
    }

    // ── Orders ──────────────────────────────────────────────────────

    public class CreateOrderRequest
    {
        public long StoreId { get; set; }
        public long? CustomerId { get; set; }
        public DateTime? OrderDate { get; set; }
        public string? Notes { get; set; }
        public List<SaleItemRequest> Items { get; set; } = new();
    }

    // ── Daily Summary / EOD ─────────────────────────────────────────

    public class DailySummaryResponse
    {
        public DateTime Date { get; set; }
        public decimal TotalRevenue { get; set; }
        public int TransactionCount { get; set; }
        public decimal TotalTax { get; set; }
        public decimal TotalDiscount { get; set; }
        public string ShiftId { get; set; } = string.Empty;
        public DateTime ShiftOpenedAt { get; set; }
        public string CashierName { get; set; } = string.Empty;
        public string TerminalId { get; set; } = "POS-1";
        public List<PaymentMethodSummary> PaymentMethods { get; set; } = new();
    }

    public class PaymentMethodSummary
    {
        public string Method { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public int Count { get; set; }
    }

    public class CloseShiftRequest
    {
        public string ShiftId { get; set; } = string.Empty;
        public decimal ActualCash { get; set; }
        public string? Notes { get; set; }
    }
}
