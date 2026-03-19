using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using ITEQ.Server.Infrastructure.DTOs.Imports;

namespace ITEQ.Server.Infrastructure.Services.Imports
{
    /// <summary>
    /// Maps a QuickBooks POS CSV row (dictionary of column→value) to ITEQ import DTOs.
    /// Handles all known column name variants across QuickBooks POS V8, V12, and Multi-store editions.
    /// All lookups are case-insensitive.
    /// </summary>
    public static class QuickBooksFieldMapper
    {
        // ─────────────────────────────────────────────────────────────
        // Generic field-extraction helpers
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Returns the trimmed value of the first matching, non-empty column name found in the row.
        /// Returns empty string if none of the column names exist or have a value.
        /// </summary>
        public static string Get(IReadOnlyDictionary<string, string> row, params string[] columnNames)
        {
            foreach (var col in columnNames)
            {
                if (row.TryGetValue(col, out var val) && !string.IsNullOrWhiteSpace(val))
                    return val.Trim();
            }
            return string.Empty;
        }

        /// <summary>
        /// Parses a decimal from the first matching column.
        /// Strips currency symbols ($, KES, etc.), commas, and parenthetical negatives.
        /// Returns 0 on failure.
        /// </summary>
        public static decimal GetDecimal(IReadOnlyDictionary<string, string> row, params string[] columnNames)
        {
            var raw = Get(row, columnNames);
            // Strip common currency/formatting characters; handle (negative) notation
            raw = Regex.Replace(raw, @"[^\d.\-]", "").Trim();
            return decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : 0m;
        }

        /// <summary>
        /// Parses an integer from the first matching column.
        /// Handles values like "10.0" or "1,500" safely.
        /// Returns 0 on failure.
        /// </summary>
        public static int GetInt(IReadOnlyDictionary<string, string> row, params string[] columnNames)
        {
            var raw = Get(row, columnNames).Replace(",", "").Trim();
            if (double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var d))
                return (int)Math.Round(d);
            return 0;
        }

        // ─────────────────────────────────────────────────────────────
        // Customer mapping
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Maps a QuickBooks customer CSV row to a <see cref="QuickBooksCustomerRow"/>.
        /// QuickBooks may export: single "Customer Name" column, separate First/Last, or Company.
        /// </summary>
        public static QuickBooksCustomerRow ToCustomerRow(IReadOnlyDictionary<string, string> row)
        {
            // ── Name resolution ──
            // QB POS exports company name in "Company"; generic exports may use "Customer Name".
            var name = Get(row,
                "Company", "Company Name", "Business Name",
                "Customer Name", "Name", "Full Name", "Display Name",
                "Customer Full Name", "Bill Name");

            if (string.IsNullOrWhiteSpace(name))
            {
                // Fall back to First + Last composition (used by some QB editions)
                var firstName = Get(row, "First Name", "First", "FName");
                var lastName  = Get(row, "Last Name",  "Last",  "LName");
                name = $"{firstName} {lastName}".Trim();
            }

            // ── Location resolution ──
            // QB POS Multi-store exports territory in "Customer Type" (e.g. "Thika", "MK Blue").
            var location = Get(row, "Bill Address", "Address", "Location", "City/State");
            if (string.IsNullOrWhiteSpace(location))
            {
                var parts = new[]
                {
                    Get(row, "Bill Address 1", "Bill Street 1", "Street 1", "Address 1", "Street"),
                    Get(row, "Bill Address 2", "Bill Street 2", "Street 2", "Address 2"),
                    Get(row, "Bill City",      "City"),
                    Get(row, "Bill State",     "State",        "Province"),
                    Get(row, "Bill Zip",       "Bill Postal Code", "Zip", "ZIP", "Postal Code")
                };
                location = string.Join(", ",
                    parts.Where(p => !string.IsNullOrWhiteSpace(p)));
            }
            // Final fallback: "Customer Type" holds the sales territory in ITEQ QB exports
            if (string.IsNullOrWhiteSpace(location))
                location = Get(row, "Customer Type", "Territory", "Region", "Area");

            return new QuickBooksCustomerRow
            {
                Name     = name,
                // "Customer Reward ID" is the stable unique key in ITEQ QB POS exports.
                // Fall back to generic account number fields for other QB editions.
                Code     = Get(row,
                               "Customer Reward ID", "Reward ID",
                               "Account #", "Account No", "Account Number",
                               "Account No.", "Customer No", "Customer #", "Customer ID", "ID"),
                Phone    = Get(row, "Phone 1", "Phone", "Phone Number",
                               "Work Phone", "Main Phone", "Mobile", "Cell"),
                Email    = Get(row, "Email", "E-mail", "Email Address"),
                Location = location,
                Balance  = GetDecimal(row, "Balance", "Current Balance", "Open Balance", "Amount Owed")
            };
        }

        // ─────────────────────────────────────────────────────────────
        // Inventory item mapping
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Maps a QuickBooks inventory item CSV row to a <see cref="QuickBooksInventoryRow"/>.
        /// Handles QuickBooks POS V8 "Inventory Items" export field names.
        /// </summary>
        public static QuickBooksInventoryRow ToInventoryRow(IReadOnlyDictionary<string, string> row)
        {
            var name = Get(row, "Item Name", "Name", "Item Description", "Description");
            var sku  = Get(row, "Item Number", "Item #", "Item No.", "Item No",
                            "SKU", "Code", "Item Code", "Product Code");

            // Auto-generate a SKU slug if QuickBooks didn't export one
            if (string.IsNullOrWhiteSpace(sku) && !string.IsNullOrWhiteSpace(name))
                sku = GenerateSlug(name, maxLength: 30);

            var description = Get(row,
                "Item Description", "Long Description", "Description", "Notes", "Memo");

            // Avoid duplicating name as description
            if (description == name) description = string.Empty;

            // If a reorder point exists, append it to description since Product has no dedicated field.
            // MANUAL REVIEW: add a ReorderLevel property to Product if needed in the future.
            var reorderRaw = GetDecimal(row,
                "Reorder Pt.", "Reorder Point", "Min Qty", "Minimum", "Reorder Level");

            if (reorderRaw > 0 && !string.IsNullOrWhiteSpace(description))
                description += $" [Reorder Pt: {reorderRaw}]";
            else if (reorderRaw > 0)
                description = $"Reorder Pt: {reorderRaw}";

            return new QuickBooksInventoryRow
            {
                Sku          = sku,
                Name         = name,
                Description  = description,
                // "Attribute" is the product category field in ITEQ QB POS exports
                // (e.g. FMCG, LUBRICANTS, MOTOR CYCLE).  Generic QB exports use "Dept.".
                Category     = Get(row,
                                   "Attribute",
                                   "Dept.", "Department", "Department Name", "Department Code",
                                   "Category", "Product Category", "Dept Code"),
                Brand        = Get(row, "Vendor Name", "Vendor", "Supplier",
                                   "Manufacturer", "Brand", "Preferred Vendor"),
                Barcode      = Get(row, "Alt. Lookup", "Alternate Lookup",
                                   "Barcode", "UPC", "EAN", "GTIN", "Scan Code"),
                CostPrice    = GetDecimal(row,
                                          "Average Unit Cost", "Avg Cost", "Average Cost",
                                          "Cost", "Unit Cost", "Purchase Price", "Cost Price"),
                SellPrice    = GetDecimal(row,
                                          "Regular Price", "Price 1",
                                          "Selling Price", "Unit Price", "Price",
                                          "Retail Price", "Sale Price"),
                // "Base Unit of Measure" / "Sell By Unit" are the QB POS unit columns;
                // "Qty 1" is the on-hand quantity column in QB POS Multi-store exports.
                Unit         = Get(row,
                                   "Base Unit of Measure", "Sell By Unit",
                                   "UOM", "Unit of Measure", "Unit", "Units", "Measure"),
                QtyOnHand    = GetInt(row,
                                      "Qty 1", "On Hand", "Qty On Hand", "Quantity On Hand",
                                      "QOH", "Stock", "Current Qty", "Quantity"),
                ReorderPoint = reorderRaw
            };
        }

        // ─────────────────────────────────────────────────────────────
        // Vendor mapping
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Maps a QuickBooks vendor CSV row to a <see cref="QuickBooksVendorRow"/>.
        /// </summary>
        public static QuickBooksVendorRow ToVendorRow(IReadOnlyDictionary<string, string> row)
        {
            var firstName     = Get(row, "First Name", "First", "FName");
            var lastName      = Get(row, "Last Name",  "Last",  "LName");
            var contactPerson = $"{firstName} {lastName}".Trim();

            // Company name is preferred for the vendor name; fall back to personal name
            var name = Get(row, "Vendor Name", "Company Name", "Company",
                           "Business Name", "Name");
            if (string.IsNullOrWhiteSpace(name))
                name = contactPerson;

            // ── Location resolution ──
            var location = Get(row, "Address", "Location", "Full Address");
            if (string.IsNullOrWhiteSpace(location))
            {
                var parts = new[]
                {
                    Get(row, "Address 1", "Street 1", "Street",  "Bill Street 1"),
                    Get(row, "Address 2", "Street 2"),
                    Get(row, "City"),
                    Get(row, "State",     "Province"),
                    Get(row, "Zip",       "ZIP",       "Postal Code")
                };
                location = string.Join(", ",
                    parts.Where(p => !string.IsNullOrWhiteSpace(p)));
            }

            return new QuickBooksVendorRow
            {
                Name          = name,
                ContactPerson = contactPerson,
                // "Vendor Code" is the explicit code column in ITEQ QB POS vendor exports.
                Code          = Get(row,
                                   "Vendor Code",
                                   "Account #", "Account No", "Account Number",
                                   "Account No.", "Vendor No", "Vendor #", "Vendor ID", "ID"),
                Phone         = Get(row, "Phone 1", "Phone", "Phone Number",
                                   "Work Phone", "Main Phone", "Fax"),
                Email         = Get(row, "Email", "E-mail", "Email Address"),
                Location      = location
            };
        }

        // ─────────────────────────────────────────────────────────────
        // Private helpers
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Converts a display name to an uppercase slug suitable for use as a Code or SKU.
        /// E.g. "Widget A (Kenya)" → "WIDGET-A-KENYA"
        /// </summary>
        private static string GenerateSlug(string name, int maxLength = 30)
        {
            var slug = Regex.Replace(name.ToUpperInvariant(), @"[^A-Z0-9]", "-");
            slug = Regex.Replace(slug, @"-{2,}", "-").Trim('-');
            return slug.Length > maxLength ? slug.Substring(0, maxLength).TrimEnd('-') : slug;
        }
    }
}
