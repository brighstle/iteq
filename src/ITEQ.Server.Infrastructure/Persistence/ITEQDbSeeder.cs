using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ITEQ.Server.Domain.Entities;

namespace ITEQ.Server.Infrastructure.Persistence
{
    public static class ITEQDbSeeder
    {
        public static void Seed(ITEQDbContext db)
        {
            // Seed default branch
            var branch = db.Branches.FirstOrDefault();
            if (branch == null)
            {
                branch = new Branch
                {
                    Id = Guid.NewGuid(),
                    Name = "Default Branch",
                    Code = "MAIN",
                    IsActive = true
                };
                db.Branches.Add(branch);
                db.SaveChanges();
            }

            // Seed SuperAdmin role
            var superAdminRole = db.Roles.FirstOrDefault(r => r.Name == "SuperAdmin");
            if (superAdminRole == null)
            {
                superAdminRole = new Role
                {
                    Id = Guid.NewGuid(),
                    Name = "SuperAdmin"
                };
                db.Roles.Add(superAdminRole);
                db.SaveChanges();
            }

            // Seed admin user
            var adminUser = db.Users.FirstOrDefault(u => u.Username == "admin");
            if (adminUser == null)
            {
                adminUser = new User
                {
                    Id = Guid.NewGuid(),
                    Username = "admin",
                    PasswordHash = HashPassword("admin123"),
                    Email = "admin@iteq.local",
                    IsActive = true
                };
                db.Users.Add(adminUser);
                db.SaveChanges();
            }

            // Assign SuperAdmin role to admin user
            if (!db.UserRoles.Any(ur => ur.UserId == adminUser.Id && ur.RoleId == superAdminRole.Id))
            {
                db.UserRoles.Add(new UserRole
                {
                    Id = Guid.NewGuid(),
                    UserId = adminUser.Id,
                    RoleId = superAdminRole.Id
                });
                db.SaveChanges();
            }

            // Grant admin user access to default branch
            if (!db.UserBranchAccesses.Any(uba => uba.UserId == adminUser.Id && uba.BranchId == branch.Id))
            {
                db.UserBranchAccesses.Add(new UserBranchAccess
                {
                    Id = Guid.NewGuid(),
                    UserId = adminUser.Id,
                    BranchId = branch.Id
                });
                db.SaveChanges();
            }

            // Seed system settings
            SeedSystemSettings(db);

            // Seed ITEQ Solutions Ltd suppliers / brands
            SeedVendors(db);
        }

        private static void SeedVendors(ITEQDbContext db)
        {
            var vendors = new[]
            {
                new Vendor
                {
                    Id = Guid.Parse("11111111-0001-0000-0000-000000000001"),
                    Name = "KENPOLY", Code = "KENPOLY",
                    ContactPerson = string.Empty, Phone = string.Empty,
                    Email = string.Empty, Location = "Kenya",
                    IsActive = true
                },
                new Vendor
                {
                    Id = Guid.Parse("11111111-0002-0000-0000-000000000001"),
                    Name = "TECHPAK", Code = "TECHPAK",
                    ContactPerson = string.Empty, Phone = string.Empty,
                    Email = string.Empty, Location = "Kenya",
                    IsActive = true
                },
                new Vendor
                {
                    Id = Guid.Parse("11111111-0003-0000-0000-000000000001"),
                    Name = "teepee", Code = "TEEPEE",
                    ContactPerson = string.Empty, Phone = string.Empty,
                    Email = string.Empty, Location = "Kenya",
                    IsActive = true
                },
                new Vendor
                {
                    Id = Guid.Parse("11111111-0004-0000-0000-000000000001"),
                    Name = "SONLINK", Code = "SONLINK",
                    ContactPerson = string.Empty, Phone = string.Empty,
                    Email = string.Empty, Location = "Kenya",
                    IsActive = true
                },
                new Vendor
                {
                    Id = Guid.Parse("11111111-0005-0000-0000-000000000001"),
                    Name = "YUASA MF", Code = "YUASAMF",
                    ContactPerson = string.Empty, Phone = string.Empty,
                    Email = string.Empty, Location = "Kenya",
                    IsActive = true
                },
                new Vendor
                {
                    Id = Guid.Parse("11111111-0006-0000-0000-000000000001"),
                    Name = "MTR", Code = "MTR",
                    ContactPerson = string.Empty, Phone = string.Empty,
                    Email = string.Empty, Location = "Kenya",
                    IsActive = true
                }
            };

            foreach (var v in vendors)
            {
                if (!db.Vendors.Any(x => x.Code == v.Code))
                    db.Vendors.Add(v);
            }
            db.SaveChanges();
        }

        private static void SeedSystemSettings(ITEQDbContext db)
        {
            var settings = new[]
            {
                // Company Info
                new SystemSetting { SettingKey = "company.name", SettingValue = "ITEQ Solutions Ltd", Group = "company" },
                new SystemSetting { SettingKey = "company.address", SettingValue = "Thika, Industrial Area, Munene, Muindi Mbingu Street", Group = "company" },
                new SystemSetting { SettingKey = "company.phone", SettingValue = "+254 112 972 308 / +254 112 972 816", Group = "company" },
                new SystemSetting { SettingKey = "company.email", SettingValue = "crom@iteqmart.com", Group = "company" },
                new SystemSetting { SettingKey = "company.website", SettingValue = "www.iteqstores.co.ke", Group = "company" },
                new SystemSetting { SettingKey = "company.kra_pin", SettingValue = "", Group = "company" },

                // POS Settings
                new SystemSetting { SettingKey = "pos.tax_rate", SettingValue = "16", Group = "pos" },
                new SystemSetting { SettingKey = "pos.currency", SettingValue = "KES", Group = "pos" },
                new SystemSetting { SettingKey = "pos.receipt_header", SettingValue = "ITEQ SOLUTIONS LTD", Group = "pos" },
                new SystemSetting { SettingKey = "pos.receipt_footer", SettingValue = "Thank you for your purchase!", Group = "pos" },
                new SystemSetting { SettingKey = "pos.allow_discounts", SettingValue = "true", Group = "pos" },

                // Inventory Settings
                new SystemSetting { SettingKey = "inventory.default_reorder_level", SettingValue = "10", Group = "inventory" },
                new SystemSetting { SettingKey = "inventory.default_uom", SettingValue = "UNIT", Group = "inventory" },

                // Financial Settings
                new SystemSetting { SettingKey = "financial.fiscal_year_start", SettingValue = "January", Group = "financial" },
                new SystemSetting { SettingKey = "financial.vat_registration_no", SettingValue = "", Group = "financial" }
            };

            try
            {
                foreach (var setting in settings)
                {
                    if (!db.SystemSettings.Any(s => s.SettingKey == setting.SettingKey))
                    {
                        db.SystemSettings.Add(setting);
                    }
                }
                db.SaveChanges();
            }
            catch
            {
                // SystemSettings table may not exist yet (migration not applied)
                // Silently skip - migrations should be run first
            }
        }

        public static string HashPassword(string password)
        {
            // Simple SHA256 hash for demo (replace with a secure hash in production)
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }
    }
}