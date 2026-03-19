using System;
using System.Collections.Generic;
using ITEQ.Server.Domain.Entities;

namespace ITEQ.Server.Infrastructure.Persistence
{
    public static class InventorySeeder
    {
        public static void Seed(ITEQDbContext db)
        {
            if (!db.Products.Any())
            {
                db.Products.AddRange(new[]
                {
                    // ------ Plastics & Housewares ------
                    new Product
                    {
                        Id = Guid.NewGuid(), Sku = "PH-CHAIR-001", Name = "Plastic Chair",
                        Description = "Durable plastic chair suitable for indoor and outdoor use",
                        Category = "Plastics & Housewares", Brand = "KENPOLY",
                        Unit = "Pcs", IsActive = true
                    },
                    new Product
                    {
                        Id = Guid.NewGuid(), Sku = "PH-DISP-001", Name = "Disposable Plates",
                        Description = "Single-use disposable plates",
                        Category = "Plastics & Housewares", Brand = "TECHPAK",
                        Unit = "Pack", IsActive = true
                    },
                    new Product
                    {
                        Id = Guid.NewGuid(), Sku = "PH-DISP-002", Name = "Disposable Spoons",
                        Description = "Single-use disposable spoons",
                        Category = "Plastics & Housewares", Brand = "TECHPAK",
                        Unit = "Pack", IsActive = true
                    },
                    new Product
                    {
                        Id = Guid.NewGuid(), Sku = "PH-DISP-003", Name = "Disposable Cups",
                        Description = "Single-use disposable cups",
                        Category = "Plastics & Housewares", Brand = "TECHPAK",
                        Unit = "Pack", IsActive = true
                    },
                    new Product
                    {
                        Id = Guid.NewGuid(), Sku = "PH-BROOM-001", Name = "Broom",
                        Description = "Heavy-duty household broom",
                        Category = "Plastics & Housewares", Brand = "teepee",
                        Unit = "Pcs", IsActive = true
                    },
                    new Product
                    {
                        Id = Guid.NewGuid(), Sku = "PH-MOP-001", Name = "Mop",
                        Description = "Floor mop for household and commercial use",
                        Category = "Plastics & Housewares", Brand = "teepee",
                        Unit = "Pcs", IsActive = true
                    },
                    new Product
                    {
                        Id = Guid.NewGuid(), Sku = "PH-BOWL-001", Name = "Plastic Bowl",
                        Description = "Multi-purpose plastic bowl",
                        Category = "Plastics & Housewares", Brand = "KENPOLY",
                        Unit = "Pcs", IsActive = true
                    },
                    new Product
                    {
                        Id = Guid.NewGuid(), Sku = "PH-MSPOON-001", Name = "Measuring Spoon Set",
                        Description = "Assorted measuring spoon set",
                        Category = "Plastics & Housewares", Brand = "TECHPAK",
                        Unit = "Set", IsActive = true
                    },
                    new Product
                    {
                        Id = Guid.NewGuid(), Sku = "PH-BOOT-001", Name = "Rubber Boots",
                        Description = "Heavy-duty rubber boots",
                        Category = "Plastics & Housewares", Brand = "KENPOLY",
                        Unit = "Pair", IsActive = true
                    },

                    // ------ Motor Cycle Parts ------
                    new Product
                    {
                        Id = Guid.NewGuid(), Sku = "MC-TYRE-001", Name = "Motorcycle Tyre",
                        Description = "Durable motorcycle tyre for various models",
                        Category = "Motor Cycle Parts", Brand = "SONLINK",
                        Unit = "Pcs", IsActive = true
                    },
                    new Product
                    {
                        Id = Guid.NewGuid(), Sku = "MC-TUBE-001", Name = "Motorcycle Inner Tube",
                        Description = "Motorcycle inner tube for various tyre sizes",
                        Category = "Motor Cycle Parts", Brand = "SONLINK",
                        Unit = "Pcs", IsActive = true
                    },
                    new Product
                    {
                        Id = Guid.NewGuid(), Sku = "MC-BEAR-001", Name = "Wheel Bearing",
                        Description = "High-quality wheel bearing for motorcycles",
                        Category = "Motor Cycle Parts", Brand = "MTR",
                        Unit = "Pcs", IsActive = true
                    },
                    new Product
                    {
                        Id = Guid.NewGuid(), Sku = "MC-BEAR-002", Name = "Engine Bearing",
                        Description = "Precision engine bearing for motorcycles",
                        Category = "Motor Cycle Parts", Brand = "MTR",
                        Unit = "Pcs", IsActive = true
                    },
                    new Product
                    {
                        Id = Guid.NewGuid(), Sku = "MC-BATT-001", Name = "Motorcycle Battery (YTX12-BS)",
                        Description = "YUASA MF YTX12-BS maintenance-free motorcycle battery 12V",
                        Category = "Motor Cycle Parts", Brand = "YUASA MF",
                        Unit = "Pcs", IsActive = true
                    },
                    new Product
                    {
                        Id = Guid.NewGuid(), Sku = "MC-HELM-001", Name = "Motorcycle Helmet",
                        Description = "Full-face motorcycle helmet",
                        Category = "Motor Cycle Parts", Brand = "MTR",
                        Unit = "Pcs", IsActive = true
                    },
                    new Product
                    {
                        Id = Guid.NewGuid(), Sku = "MC-FAIR-001", Name = "Motorcycle Fairing",
                        Description = "Plastic body fairing panel for motorcycles",
                        Category = "Motor Cycle Parts", Brand = "MTR",
                        Unit = "Pcs", IsActive = true
                    },
                    new Product
                    {
                        Id = Guid.NewGuid(), Sku = "MC-MIRR-001", Name = "Motorcycle Mirror",
                        Description = "Side rear-view mirror for motorcycles",
                        Category = "Motor Cycle Parts", Brand = "MTR",
                        Unit = "Pcs", IsActive = true
                    }
                });
                db.SaveChanges();
            }
        }
    }
}
