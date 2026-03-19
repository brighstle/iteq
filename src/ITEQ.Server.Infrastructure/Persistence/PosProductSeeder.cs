using System;
using System.Linq;
using ITEQ.Server.Domain.Entities;

namespace ITEQ.Server.Infrastructure.Persistence
{
    /// <summary>
    /// Seeds the iteq.products and iteq.customers tables so the POS
    /// search dropdown and customer picker are populated on a fresh install.
    /// </summary>
    public static class PosProductSeeder
    {
        public static void Seed(ITEQDbContext db)
        {
            SeedCustomers(db);
            SeedProducts(db);
        }

        // ──────────────────────────────────────────────────────────────────
        // POS CUSTOMERS
        // ──────────────────────────────────────────────────────────────────
        private static void SeedCustomers(ITEQDbContext db)
        {
            if (db.POSCustomers.Any()) return;

            db.POSCustomers.AddRange(
                C("WALK-IN",   "Walk-In Customer",       "",                "",               "",               0m,    500m),
                C("CUST-001",  "John Mwangi",            "+254712345678",   "john@email.com", "Nairobi CBD",    0m,    2_000m),
                C("CUST-002",  "Mary Wanjiru",           "+254723456789",   "mary@email.com", "Westlands",      0m,    5_000m),
                C("CUST-003",  "Peter Otieno",           "+254734567890",   "",               "Mombasa Road",   1_200m, 3_000m),
                C("CUST-004",  "Grace Njeri",            "+254745678901",   "",               "Thika Road",     0m,    1_000m),
                C("CUST-005",  "James Kamau",            "+254756789012",   "",               "Karen",          500m,  10_000m),
                C("CUST-006",  "Fatuma Hassan",          "+254767890123",   "",               "Mombasa",        0m,    2_500m),
                C("CUST-007",  "Samuel Kipchoge",        "+254778901234",   "",               "Eldoret",        300m,  1_500m),
                C("CUST-008",  "Alice Achieng",          "+254789012345",   "",               "Kisumu",         0m,    1_000m),
                C("CUST-009",  "Robert Mutua",           "+254790123456",   "",               "Machakos",       150m,  800m),
                C("CUST-010",  "Caroline Wambui",        "+254701234567",   "",               "Nakuru",         0m,    3_000m)
            );
            db.SaveChanges();
        }

        private static POSCustomer C(string code, string name, string phone,
            string email, string location, decimal balance, decimal credit) =>
            new POSCustomer
            {
                Code = code,
                Name = name,
                Phone = phone,
                Email = email,
                Location = location,
                Balance = balance,
                Credit = credit,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

        // ──────────────────────────────────────────────────────────────────
        // POS PRODUCTS  (unchanged from before — moved into own method)
        // ──────────────────────────────────────────────────────────────────
        private static void SeedProducts(ITEQDbContext db)
        {
            if (db.POSProducts.Any()) return; // already seeded

            db.POSProducts.AddRange(

                // ─── Motor Cycle Parts ──────────────────────────────────────────
                P("MC-TYRE-001", "5900100001", "MOTORCYCLE TYRE 2.75-17",
                  "Motorcycle tyre, size 2.75-17, suits most 110cc/125cc models",
                  1_200m, 1_800m, 16m),

                P("MC-TYRE-002", "5900100002", "MOTORCYCLE TYRE 3.00-17",
                  "Motorcycle tyre, size 3.00-17 rear",
                  1_350m, 2_000m, 16m),

                P("MC-TUBE-001", "5900100003", "MOTORCYCLE INNER TUBE 2.75-17",
                  "Motorcycle inner tube, 2.75-17, standard valve",
                  350m, 550m, 16m),

                P("MC-TUBE-002", "5900100004", "MOTORCYCLE INNER TUBE 3.00-17",
                  "Motorcycle inner tube, 3.00-17, standard valve",
                  380m, 600m, 16m),

                P("MC-BEAR-001", "5900100005", "WHEEL BEARING 6301",
                  "Wheel bearing 6301, compatible with most motorcycle models",
                  220m, 380m, 16m),

                P("MC-BEAR-002", "5900100006", "WHEEL BEARING 6302",
                  "Wheel bearing 6302, rear axle",
                  240m, 400m, 16m),

                P("MC-CHAIN-001", "5900100007", "DRIVE CHAIN 428H x 120L",
                  "Heavy-duty drive chain 428H, 120 links, for 110cc-125cc",
                  650m, 950m, 16m),

                P("MC-SPRK-001", "5900100008", "SPARK PLUG A7TC",
                  "NGK-type spark plug A7TC, fits most single-cylinder engines",
                  150m, 280m, 16m),

                P("MC-FILT-001", "5900100009", "OIL FILTER - HERO/HONDA",
                  "Oil filter suitable for Hero and Honda 100-125cc engines",
                  180m, 320m, 16m),

                P("MC-AIRF-001", "5900100010", "AIR FILTER ELEMENT - STANDARD",
                  "Foam air filter element for 100-125cc carburetor engines",
                  120m, 220m, 16m),

                P("MC-BPAD-001", "5900100011", "BRAKE PAD SET - FRONT DISC",
                  "Front disc brake pad set, semi-metallic compound",
                  480m, 750m, 16m),

                P("PH-SBR-001", "5900100012", "PRO HERO - SHOCK BOOT RUBBER RE",
                  "Shock boot rubber replacement for Pro Hero series motorcycles",
                  450m, 650m, 16m),

                P("MC-SHAB-001", "5900100013", "SHOCK ABSORBER BUSH FRONT",
                  "Front shock absorber bush set, 12mm inner diameter",
                  180m, 300m, 16m),

                P("MC-PIST-001", "5900100014", "PISTON KIT STD - 50mm",
                  "Standard piston kit 50mm, includes rings and pin, for 100cc",
                  1_100m, 1_800m, 16m),

                P("MC-HEAD-001", "5900100015", "CYLINDER HEAD GASKET",
                  "Top-end cylinder head gasket, copper with steel fire ring",
                  220m, 380m, 16m),

                P("MC-CLUT-001", "5900100016", "CLUTCH PLATE SET",
                  "Complete clutch plate set (frictions + steels), 5-plate",
                  850m, 1_400m, 16m),

                P("MC-CARB-001", "5900100017", "CARBURETTOR - PZ20 TYPE",
                  "PZ20 carburettor assembly for 110cc-125cc motorcycles",
                  950m, 1_600m, 16m),

                P("MC-CDI-001", "5900100018", "CDI UNIT - UNIVERSAL 6-PIN",
                  "Universal CDI ignition unit, 6-pin connector",
                  700m, 1_200m, 16m),

                P("MC-BATT-001", "5900100019", "BATTERY 12V 5AH MF",
                  "Maintenance-free sealed lead-acid battery 12V 5Ah",
                  1_800m, 2_800m, 16m),

                P("MC-HRNS-001", "5900100020", "WIRING HARNESS - STANDARD",
                  "Complete wiring harness for 100-125cc standard models",
                  1_200m, 2_000m, 16m),

                P("MC-BULB-001", "5900100021", "HEAD LAMP BULB 12V 35/35W",
                  "P15D-25-1 halogen bulb, 35/35W, M5 connector",
                  80m, 160m, 16m),

                P("MC-LGHT-001", "5900100022", "TAIL LIGHT ASSEMBLY",
                  "Rear tail & brake light assembly with lens, universal fit",
                  380m, 650m, 16m),

                P("MC-SEAT-001", "5900100023", "SEAT COVER - BLACK VINYL",
                  "Replacement seat cover, black vinyl, non-slip grip finish",
                  550m, 900m, 16m),

                P("MC-MIRR-001", "5900100024", "MIRROR PAIR - 8mm THREAD",
                  "Chrome-finish rear-view mirror pair, 8mm right-hand thread",
                  320m, 550m, 16m),

                P("MC-HANL-001", "5900100025", "HANDLEBAR - STANDARD CROSS",
                  "Steel handlebar, 22mm diameter, 750mm width",
                  480m, 780m, 16m),

                // ─── Plastics & Housewares ───────────────────────────────────────
                P("PH-CHAIR-001", "5900200001", "PLASTIC CHAIR - HEAVY DUTY",
                  "Stackable heavy duty polypropylene chair, assorted colours",
                  850m, 1_200m, 16m),

                P("PH-TABL-001", "5900200002", "PLASTIC FOLDING TABLE 4FT",
                  "4ft fold-flat plastic table, 120kg capacity",
                  3_500m, 5_500m, 16m),

                P("PH-BOWL-001", "5900200003", "PLASTIC BOWL 5L",
                  "Multi-purpose round plastic basin/bowl, 5-litre capacity",
                  120m, 200m, 16m),

                P("PH-BOWL-002", "5900200004", "PLASTIC BOWL 10L",
                  "Multi-purpose round plastic basin/bowl, 10-litre capacity",
                  180m, 300m, 16m),

                P("PH-JRRY-001", "5900200005", "PLASTIC JERRY CAN 10L",
                  "Rectangular HDPE jerry can with cap, 10-litre, food-grade",
                  280m, 480m, 16m),

                P("PH-JRRY-002", "5900200006", "PLASTIC JERRY CAN 20L",
                  "Rectangular HDPE jerry can with cap, 20-litre, food-grade",
                  420m, 700m, 16m),

                P("PH-BUCK-001", "5900200007", "PLASTIC BUCKET 10L WITH LID",
                  "Round bucket with snap-fit lid, 10-litre, white",
                  150m, 260m, 16m),

                P("PH-BROOM-001", "5900200008", "BROOM - HEAVY DUTY INDOOR",
                  "Stiff bristle broom head with 4ft handle, indoor use",
                  220m, 380m, 16m),

                P("PH-MOP-001", "5900200009", "TWIST MOP SET WITH BUCKET",
                  "Twist-wring mop with steel pole and 8L mop bucket",
                  650m, 1_100m, 16m),

                P("PH-DISP-001", "5900200010", "DISPOSABLE PLATES 7\" (25 PK)",
                  "Round disposable plates, 7-inch diameter, pack of 25",
                  80m, 150m, 16m),

                P("PH-DISP-002", "5900200011", "DISPOSABLE CUPS 8OZ (50 PK)",
                  "Single-use 8oz paper/plastic cups, pack of 50",
                  90m, 170m, 16m),

                P("PH-DISP-003", "5900200012", "DISPOSABLE SPOONS (50 PK)",
                  "Heavy plastic disposable teaspoons, pack of 50",
                  60m, 110m, 16m),

                P("PH-BOOT-001", "5900200013", "RUBBER BOOTS - SIZE 40",
                  "PVC gumboots / wellington boots, size 40, black",
                  800m, 1_400m, 16m),

                P("PH-BOOT-002", "5900200014", "RUBBER BOOTS - SIZE 42",
                  "PVC gumboots / wellington boots, size 42, black",
                  820m, 1_450m, 16m),

                P("PH-BOOT-003", "5900200015", "RUBBER BOOTS - SIZE 44",
                  "PVC gumboots / wellington boots, size 44, black",
                  840m, 1_500m, 16m),

                P("PH-ROPEX-001", "5900200016", "NYLON ROPE 10M x 6MM",
                  "Braided polypropylene rope, 10 metres, 6mm diameter",
                  180m, 320m, 16m),

                P("PH-TARP-001", "5900200017", "TARPAULIN 3M x 4M",
                  "Heavy-duty PE tarpaulin, 3m x 4m, 120gsm, UV-treated",
                  950m, 1_600m, 16m),

                P("PH-TARP-002", "5900200018", "TARPAULIN 4M x 6M",
                  "Heavy-duty PE tarpaulin, 4m x 6m, 120gsm, UV-treated",
                  1_600m, 2_600m, 16m),

                // ─── Lubricants & Chemicals ──────────────────────────────────────
                P("LB-OIL-001", "5900300001", "ENGINE OIL 4T 20W50 1L",
                  "4-stroke engine oil SAE 20W50, 1-litre bottle, API SL",
                  280m, 480m, 16m),

                P("LB-OIL-002", "5900300002", "ENGINE OIL 4T 20W50 4L",
                  "4-stroke engine oil SAE 20W50, 4-litre can, API SL",
                  980m, 1_650m, 16m),

                P("LB-GRSE-001", "5900300003", "GREASE - MULTIPURPOSE 500G",
                  "Lithium-based multipurpose grease, 500g tin",
                  220m, 380m, 16m),

                P("LB-BKFL-001", "5900300004", "BRAKE FLUID DOT 3 - 500ML",
                  "DOT 3 hydraulic brake fluid, 500ml bottle",
                  180m, 320m, 16m),

                P("LB-CHLN-001", "5900300005", "CHAIN LUBRICANT SPRAY 400ML",
                  "Aerosol chain lube, anti-fling, 400ml",
                  280m, 480m, 16m),

                P("LB-DGRSE-001", "5900300006", "DEGREASER / CLEANER 750ML",
                  "Heavy-duty parts degreaser and engine cleaner, 750ml spray",
                  320m, 550m, 16m),

                // ─── Automotive Accessories ──────────────────────────────────────
                P("AA-HELM-001", "5900400001", "FULL FACE HELMET - SMALL",
                  "Full-face motorcycle helmet, DOT approved, size S (55-56cm)",
                  2_500m, 4_200m, 16m),

                P("AA-HELM-002", "5900400002", "FULL FACE HELMET - MEDIUM",
                  "Full-face motorcycle helmet, DOT approved, size M (57-58cm)",
                  2_500m, 4_200m, 16m),

                P("AA-HELM-003", "5900400003", "FULL FACE HELMET - LARGE",
                  "Full-face motorcycle helmet, DOT approved, size L (59-60cm)",
                  2_500m, 4_200m, 16m),

                P("AA-JCKT-001", "5900400004", "RIDING JACKET - MEDIUM",
                  "Reflective motorcycle riding jacket with CE pads, size M",
                  3_800m, 6_500m, 16m),

                P("AA-GLVE-001", "5900400005", "RIDING GLOVES - MEDIUM",
                  "Full-finger motorcycle gloves, padded knuckle, size M",
                  600m, 1_100m, 16m),

                P("AA-LOCK-001", "5900400006", "DISC LOCK WITH ALARM",
                  "Motorcycle disc brake lock with motion alarm, 78dB",
                  1_200m, 2_200m, 16m),

                P("AA-RAIN-001", "5900400007", "RAIN SUIT - STANDARD",
                  "PVC rain suit, jacket + trousers, unisex, assorted sizes",
                  380m, 650m, 16m)
            );

            db.SaveChanges();

            // Seed starting inventory (200 units each) for Store 1 so POS sales work immediately.
            // Only add if no inventory records exist for Store 1.
            if (!db.POSInventories.Any(i => i.StoreId == 1))
            {
                var allProducts = db.POSProducts.ToList();
                foreach (var product in allProducts)
                {
                    db.POSInventories.Add(new POSInventory
                    {
                        StoreId = 1,
                        ProductId = product.Id,
                        QtyOnHand = 200,
                        ReorderLevel = 10,
                        LastCountDate = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow
                    });
                }
                db.SaveChanges();
            }
        }

        // Factory helper – avoids repeating field names
        private static POSProduct P(
            string sku, string barcode, string name,
            string description, decimal cost, decimal sell, decimal taxRate) =>
            new POSProduct
            {
                Sku = sku,
                Barcode = barcode,
                Name = name,
                Description = description,
                CostPrice = cost,
                SellPrice = sell,
                TaxRate = taxRate,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
    }
}
