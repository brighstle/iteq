using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Api.Reporting;
using ITEQ.Wms.Infrastructure;
using ITEQ.Wms.Domain.Entities;
using ITEQ.Accounting.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Wms.Api.Reporting
{
    public class LoadingSheetPrintDataLoader
    {
        private readonly ITEQ.Wms.Infrastructure.WmsDbContext _wmsDb;
        private readonly ITEQ.Accounting.Infrastructure.AccountingDbContext _accountingDb;

        public LoadingSheetPrintDataLoader(ITEQ.Wms.Infrastructure.WmsDbContext wmsDb, ITEQ.Accounting.Infrastructure.AccountingDbContext accountingDb)
        {
            _wmsDb = wmsDb;
            _accountingDb = accountingDb;
        }

        public async Task<LoadingSheetPrintModel?> GetPrintModelAsync(Guid loadingSheetId)
        {
            var sheet = await _wmsDb.LoadingSheets
                .Include(x => x.Orders)
                .Include(x => x.Packages)
                .FirstOrDefaultAsync(x => x.Id == loadingSheetId);
            if (sheet == null) return null;

            var customerIds = sheet.Orders.Select(o => o.CustomerId).Distinct().ToList();
            var customers = await _accountingDb.Customers
                .Where(c => customerIds.Contains(c.Id))
                .ToDictionaryAsync(c => c.Id, c => c.Name);

            var model = new LoadingSheetPrintModel
            {
                LoadingSheetNo = sheet.LoadingSheetNo,
                DateCreated = sheet.CreatedAt,
                Status = sheet.Status,
                RouteCode = sheet.RouteCode,
                VehicleRef = sheet.VehicleRef,
                DriverName = sheet.DriverName,
                Orders = sheet.Orders.Select(o => new OrderRow
                {
                    OrderNo = o.OrderNo,
                    Customer = customers.TryGetValue(o.CustomerId, out var name) ? name : "",
                    Destination = "", // TODO: Add destination if available
                    Cartons = o.TotalPackages,
                    TotalQty = (int)o.TotalQty,
                    TotalWeight = o.TotalWeight
                }).ToList(),
                Packages = sheet.Packages.Select((p, i) => new PackageRow
                {
                    RowNo = i + 1,
                    PackageNo = p.PackageNo,
                    OrderNo = sheet.Orders.FirstOrDefault(o => o.OrderId == p.PackageId)?.OrderNo ?? "",
                    Customer = customers.TryGetValue(sheet.Orders.FirstOrDefault(o => o.OrderId == p.PackageId)?.CustomerId ?? Guid.Empty, out var name) ? name : "",
                    CartonWeight = 0, // TODO: Add weight if available
                    Loaded = p.LoadedAt != null,
                    LoadedTime = p.LoadedAt
                }).ToList(),
                Totals = new TotalsSection
                {
                    TotalOrders = sheet.Orders.Count,
                    TotalPackages = sheet.Packages.Count,
                    TotalQty = sheet.Orders.Sum(o => (int)o.TotalQty),
                    TotalWeight = sheet.Orders.Sum(o => o.TotalWeight)
                }
            };
            return model;
        }
    }
}
