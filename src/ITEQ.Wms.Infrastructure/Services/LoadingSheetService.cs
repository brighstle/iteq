using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using WmsLoadingSheet = ITEQ.Wms.Domain.Entities.LoadingSheet;

namespace ITEQ.Wms.Infrastructure.Services
{
    public class LoadingSheetService
    {
        private readonly WmsDbContext _db;
        private readonly ITEQDbContext _serverDb;

        public LoadingSheetService(WmsDbContext db, ITEQDbContext serverDb)
        {
            _db = db;
            _serverDb = serverDb;
        }

        public async Task<WmsLoadingSheet> CreateLoadingSheetAsync(string route, string vehicle, string driver, Guid? waveId, List<Guid>? orderIds, string user)
        {
            var sheet = new WmsLoadingSheet
            {
                Id = Guid.NewGuid(),
                LoadingSheetNo = await GenerateNextLoadingSheetNoAsync(),
                WaveId = waveId,
                RouteCode = route,
                VehicleRef = vehicle,
                DriverName = driver,
                Status = "Planned",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = user
            };
            // TODO: Attach orders and packages
            await _db.LoadingSheets.AddAsync(sheet);
            await _db.SaveChangesAsync();
            return sheet;
        }

        public async Task AttachPackagesAsync(Guid loadingSheetId, List<Guid> packageIds)
        {
            foreach (var packageId in packageIds)
            {
                var package = await _db.Packages.FindAsync(packageId);
                if (package == null) continue;
                var lsp = new LoadingSheetPackage
                {
                    Id = Guid.NewGuid(),
                    LoadingSheetId = loadingSheetId,
                    PackageId = packageId,
                    PackageNo = package.PackageNo
                };
                await _db.LoadingSheetPackages.AddAsync(lsp);
            }
            await _db.SaveChangesAsync();
        }

        public async Task ScanLoadAsync(Guid loadingSheetId, string packageNo, string user)
        {
            var lsp = await _db.LoadingSheetPackages.FirstOrDefaultAsync(x => x.LoadingSheetId == loadingSheetId && x.PackageNo == packageNo);
            if (lsp == null) throw new Exception("Package not attached to loading sheet");
            if (lsp.LoadedAt != null) throw new Exception("Package already loaded");
            lsp.LoadedAt = DateTime.UtcNow;
            lsp.LoadedBy = user;
            await _db.SaveChangesAsync();
        }

        public async Task DispatchAsync(Guid loadingSheetId, Guid warehouseId, Guid branchId)
        {
            var sheet = await _db.LoadingSheets
                .Include(s => s.Packages)
                .FirstOrDefaultAsync(s => s.Id == loadingSheetId);
            if (sheet == null) throw new Exception("Loading sheet not found");

            // Query packages attached to this loading sheet
            var packageIds = sheet.Packages.Select(p => p.PackageId).ToList();
            var packages = await _db.Packages
                .Include(p => p.Lines)
                .Where(p => packageIds.Contains(p.Id))
                .ToListAsync();

            // Post stock ledger entries for all package lines
            foreach (var package in packages)
            {
                foreach (var line in package.Lines)
                {
                    var previousBalance = await _serverDb.StockLedgers
                        .Where(l => l.ProductId == line.ProductId && l.WarehouseId == warehouseId)
                        .SumAsync(l => l.QtyIn - l.QtyOut);

                    var ledgerEntry = new StockLedger
                    {
                        Id = Guid.NewGuid(),
                        ProductId = line.ProductId,
                        WarehouseId = warehouseId,
                        BinId = null,
                        Date = DateTime.UtcNow,
                        QtyIn = 0,
                        QtyOut = line.Qty,
                        Balance = previousBalance - line.Qty,
                        BranchId = branchId
                    };

                    _serverDb.StockLedgers.Add(ledgerEntry);
                }
            }

            sheet.Status = "Dispatched";
            sheet.DispatchedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            await _serverDb.SaveChangesAsync();
        }

        public async Task DeliverAsync(Guid loadingSheetId)
        {
            var sheet = await _db.LoadingSheets.FindAsync(loadingSheetId);
            if (sheet == null) throw new Exception("Loading sheet not found");
            sheet.Status = "Delivered";
            sheet.DeliveredAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        private async Task<string> GenerateNextLoadingSheetNoAsync()
        {
            var last = await _db.LoadingSheets.OrderByDescending(w => w.CreatedAt).FirstOrDefaultAsync();
            var next = (last != null && int.TryParse(last.LoadingSheetNo, out var n)) ? (n + 1).ToString("D6") : "000001";
            return next;
        }
    }
}
