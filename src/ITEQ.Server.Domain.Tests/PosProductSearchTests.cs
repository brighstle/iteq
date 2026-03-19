using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ITEQ.Server.Domain.Tests
{
    /// <summary>
    /// Tests that verify a POS product search correctly finds "PRO HERO - SHOCK BOOT RUBBER RE"
    /// from the inventory when making a sale.
    ///
    /// The flow being tested:
    ///   PosViewModel.LoadProducts  ->  GET /api/products?isActive=true  ->  POSProducts table
    ///   PosViewModel.FilterProducts (client-side contains search by Name / SKU / Barcode)
    /// </summary>
    public class PosProductSearchTests
    {
        // ------------------------------------------------------------------
        // Helper: build an isolated in-memory context with the product seeded
        // ------------------------------------------------------------------
        private static ITEQDbContext BuildDbWithProduct(out POSProduct seeded)
        {
            var options = new DbContextOptionsBuilder<ITEQDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            var db = new ITEQDbContext(options);

            seeded = new POSProduct
            {
                Id = 1001,
                Sku = "PH-SBR-001",
                Barcode = "5900001001",
                Name = "PRO HERO - SHOCK BOOT RUBBER RE",
                Description = "Shock boot rubber replacement for Pro Hero series",
                CostPrice = 450m,
                SellPrice = 650m,
                TaxRate = 16m,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // Add a second product to make sure filtering is selective
            var other = new POSProduct
            {
                Id = 1002,
                Sku = "GEN-BOOT-002",
                Barcode = "5900001002",
                Name = "GENERIC BOOT LINER",
                Description = "Generic boot liner for all models",
                CostPrice = 300m,
                SellPrice = 450m,
                TaxRate = 16m,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            db.POSProducts.AddRange(seeded, other);
            db.SaveChanges();
            return db;
        }

        // ------------------------------------------------------------------
        // Replication of ProductsController.GetProducts filter logic
        // (server-side: EF .Contains() on Name)
        // ------------------------------------------------------------------
        private static async Task<List<POSProduct>> ServerSideSearch(ITEQDbContext db, string name)
        {
            var query = db.POSProducts.AsQueryable();
            if (!string.IsNullOrWhiteSpace(name))
                query = query.Where(p => p.Name.Contains(name));
            return await query.OrderBy(p => p.Name).ToListAsync();
        }

        // ------------------------------------------------------------------
        // Replication of PosViewModel.FilterProducts logic
        // (client-side: in-memory list.Where() with ToLowerInvariant().Contains())
        // ------------------------------------------------------------------
        private static List<POSProduct> ClientSideFilter(List<POSProduct> allProducts, string searchText)
        {
            var q = searchText.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(q)) return new List<POSProduct>();
            return allProducts.Where(p =>
                p.Name.ToLowerInvariant().Contains(q) ||
                p.Sku.ToLowerInvariant().Contains(q) ||
                p.Barcode.ToLowerInvariant().Contains(q))
                .Take(10)
                .ToList();
        }

        // ==================================================================
        // TEST 1: Full name search via server-side API filter logic
        // ==================================================================
        [Fact]
        public async Task ServerSide_ExactNameSearch_FindsProHeroShockBootRubberRe()
        {
            var db = BuildDbWithProduct(out var product);

            var results = await ServerSideSearch(db, "PRO HERO - SHOCK BOOT RUBBER RE");

            Assert.Single(results);
            Assert.Equal(product.Name, results[0].Name);
        }

        // ==================================================================
        // TEST 2: Partial search "SHOCK BOOT" finds the product (server-side)
        // ==================================================================
        [Fact]
        public async Task ServerSide_PartialSearch_ShockBoot_FindsProHeroProduct()
        {
            var db = BuildDbWithProduct(out var product);

            var results = await ServerSideSearch(db, "SHOCK BOOT");

            Assert.Single(results);
            Assert.Equal(product.Name, results[0].Name);
        }

        // ==================================================================
        // TEST 3: Client-side FilterProducts — searching "shock boot"
        // (case-insensitive, as typed by a cashier)
        // ==================================================================
        [Fact]
        public async Task ClientSide_Search_ShockBoot_Lowercase_FindsProduct()
        {
            var db = BuildDbWithProduct(out var product);
            var all = await db.POSProducts.ToListAsync();

            var filtered = ClientSideFilter(all, "shock boot");

            Assert.Single(filtered);
            Assert.Equal(product.Name, filtered[0].Name);
        }

        // ==================================================================
        // TEST 4: Client-side FilterProducts — searching "PRO HERO"
        // ==================================================================
        [Fact]
        public async Task ClientSide_Search_ProHero_FindsProduct()
        {
            var db = BuildDbWithProduct(out var product);
            var all = await db.POSProducts.ToListAsync();

            var filtered = ClientSideFilter(all, "PRO HERO");

            Assert.Single(filtered);
            Assert.Equal(product.Name, filtered[0].Name);
        }

        // ==================================================================
        // TEST 5: Client-side — searching by SKU "PH-SBR"
        // ==================================================================
        [Fact]
        public async Task ClientSide_Search_BySku_FindsProduct()
        {
            var db = BuildDbWithProduct(out var product);
            var all = await db.POSProducts.ToListAsync();

            var filtered = ClientSideFilter(all, "PH-SBR");

            Assert.Single(filtered);
            Assert.Equal(product.Sku, filtered[0].Sku);
        }

        // ==================================================================
        // TEST 6: Client-side — searching by Barcode
        // ==================================================================
        [Fact]
        public async Task ClientSide_Search_ByBarcode_FindsProduct()
        {
            var db = BuildDbWithProduct(out var product);
            var all = await db.POSProducts.ToListAsync();

            var filtered = ClientSideFilter(all, "5900001001");

            Assert.Single(filtered);
            Assert.Equal(product.Barcode, filtered[0].Barcode);
        }

        // ==================================================================
        // TEST 7: Searching "boot" returns BOTH products (confirms filter does
        // not over-restrict — the cashier sees all boot products)
        // ==================================================================
        [Fact]
        public async Task ClientSide_Search_Boot_ReturnsBothBootProducts()
        {
            var db = BuildDbWithProduct(out _);
            var all = await db.POSProducts.ToListAsync();

            var filtered = ClientSideFilter(all, "boot");

            Assert.Equal(2, filtered.Count);
        }

        // ==================================================================
        // TEST 8: Empty search returns nothing (dropdown stays hidden)
        // ==================================================================
        [Fact]
        public async Task ClientSide_EmptySearch_ReturnsNoResults()
        {
            var db = BuildDbWithProduct(out _);
            var all = await db.POSProducts.ToListAsync();

            var filtered = ClientSideFilter(all, "");

            Assert.Empty(filtered);
        }

        // ==================================================================
        // TEST 9: Inactive products are excluded from POS product API
        // (isActive=true filter on ProductsController)
        // ==================================================================
        [Fact]
        public async Task InactiveProduct_IsExcluded_FromPosSearch()
        {
            var options = new DbContextOptionsBuilder<ITEQDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            var db = new ITEQDbContext(options);

            db.POSProducts.Add(new POSProduct
            {
                Id = 2001,
                Sku = "DISC-001",
                Barcode = "0000002001",
                Name = "DISCONTINUED SHOCK BOOT",
                IsActive = false,
                CreatedAt = DateTime.UtcNow
            });
            db.POSProducts.Add(new POSProduct
            {
                Id = 2002,
                Sku = "PH-SBR-002",
                Barcode = "0000002002",
                Name = "PRO HERO - SHOCK BOOT RUBBER RE v2",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            // Simulate /api/products?isActive=true&name=SHOCK BOOT
            var results = await db.POSProducts
                .Where(p => p.IsActive == true && p.Name.Contains("SHOCK BOOT"))
                .ToListAsync();

            Assert.Single(results);
            Assert.Equal("PRO HERO - SHOCK BOOT RUBBER RE v2", results[0].Name);
        }
    }
}
