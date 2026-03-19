using System;
using System.Collections.Generic;
using System.Linq;
using ITEQ.Server.Domain.Entities;

namespace ITEQ.Server.Infrastructure.Persistence
{
    /// <summary>
    /// Seeds the Roles and RolePermissions tables with a full set of
    /// standard roles covering POS, WMS, ERP, and Payroll modules.
    /// Idempotent — skips roles that already exist by name.
    /// </summary>
    public static class RoleSeeder
    {
        public static void Seed(ITEQDbContext db)
        {
            var roleDefs = new List<(string Name, string[] Permissions)>
            {
                // ── POS Roles ─────────────────────────────────────────────────────────
                ("POS Cashier",          new[] { "Sales", "Inventory" }),
                ("POS Supervisor",       new[] { "Sales", "Inventory", "Reports" }),
                ("POS Manager",          new[] { "Sales", "Inventory", "Reports", "Settings" }),
                ("POS Returns Clerk",    new[] { "Sales", "Inventory" }),
                ("POS Auditor",          new[] { "Sales", "Reports" }),

                // ── WMS Roles ─────────────────────────────────────────────────────────
                ("Warehouse Clerk",      new[] { "Inventory" }),
                ("Receiving Officer",    new[] { "Inventory" }),
                ("Dispatch Officer",     new[] { "Inventory" }),
                ("Stock Controller",     new[] { "Inventory", "Reports" }),
                ("Warehouse Supervisor", new[] { "Inventory", "Reports" }),
                ("Warehouse Manager",    new[] { "Inventory", "Reports", "Settings" }),
                ("Inventory Auditor",    new[] { "Inventory", "Reports" }),

                // ── ERP Roles ─────────────────────────────────────────────────────────
                ("Sales Representative", new[] { "Sales" }),
                ("Sales Manager",        new[] { "Sales", "Reports" }),
                ("Purchase Officer",     new[] { "Inventory" }),
                ("Purchase Manager",     new[] { "Inventory", "Reports" }),
                ("Finance Officer",      new[] { "Banking", "Reports" }),
                ("Finance Manager",      new[] { "Banking", "Reports", "Settings" }),
                ("Store Keeper",         new[] { "Inventory" }),
                ("Store Manager",        new[] { "Inventory", "Reports", "Settings" }),
                ("Operations Manager",   new[] { "Sales", "Inventory", "Banking", "Reports" }),
                ("Reports Viewer",       new[] { "Reports" }),

                // ── Payroll Roles ─────────────────────────────────────────────────────
                ("HR Officer",           new[] { "Reports" }),
                ("HR Manager",           new[] { "Reports", "Settings" }),
                ("Payroll Officer",      new[] { "Banking", "Reports" }),
                ("Payroll Administrator",new[] { "Banking", "Reports", "Settings" }),
                ("Leave Manager",        new[] { "Reports", "Settings" }),

                // ── System Roles ──────────────────────────────────────────────────────
                ("System Administrator", new[] { "Sales", "Inventory", "Banking", "Reports", "Admin", "Users", "Settings" }),
            };

            foreach (var (name, permissions) in roleDefs)
            {
                if (db.Roles.Any(r => r.Name == name))
                    continue;

                var role = new Role { Id = Guid.NewGuid(), Name = name };
                db.Roles.Add(role);
                db.SaveChanges();

                foreach (var perm in permissions)
                {
                    db.RolePermissions.Add(new RolePermission
                    {
                        Id = Guid.NewGuid(),
                        RoleId = role.Id,
                        Permission = perm
                    });
                }
                db.SaveChanges();
            }
        }
    }
}
