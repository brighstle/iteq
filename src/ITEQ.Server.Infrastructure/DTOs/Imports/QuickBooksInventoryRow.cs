namespace ITEQ.Server.Infrastructure.DTOs.Imports
{
    /// <summary>
    /// Intermediate DTO populated from a single QuickBooks POS Inventory Items Export CSV row.
    /// Maps the most common QuickBooks POS V8 / Multi-store field names to ITEQ product fields.
    /// </summary>
    public class QuickBooksInventoryRow
    {
        /// <summary>Mapped from "Item Number" / "Item #" / "SKU". Auto-generated from Name if blank.</summary>
        public string Sku { get; set; } = string.Empty;

        /// <summary>Mapped from "Item Name" / "Name".</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Mapped from "Item Description" / "Long Description".</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Mapped from "Dept." / "Department" / "Category".</summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>Mapped from "Vendor" / "Vendor Name" (the supplier for this item).</summary>
        public string Brand { get; set; } = string.Empty;

        /// <summary>Mapped from "Alt. Lookup" / "Alternate Lookup" / "UPC".</summary>
        public string Barcode { get; set; } = string.Empty;

        /// <summary>Mapped from "Avg Cost" / "Average Unit Cost".</summary>
        public decimal CostPrice { get; set; }

        /// <summary>Mapped from "Price 1" / "Regular Price".</summary>
        public decimal SellPrice { get; set; }

        /// <summary>Mapped from "UOM" / "Unit of Measure".</summary>
        public string Unit { get; set; } = string.Empty;

        /// <summary>Mapped from "On Hand" / "Qty On Hand". Used to create opening StockEntry.</summary>
        public int QtyOnHand { get; set; }

        /// <summary>Mapped from "Reorder Pt." / "Reorder Point". Stored in Description note if no dedicated field.</summary>
        public decimal ReorderPoint { get; set; }

        public bool IsValid => !string.IsNullOrWhiteSpace(Name) || !string.IsNullOrWhiteSpace(Sku);

        public string? ValidationError => IsValid ? null : "Both item name and SKU are blank";
    }
}
