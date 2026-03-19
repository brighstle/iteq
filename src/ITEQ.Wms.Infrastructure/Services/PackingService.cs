using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Wms.Infrastructure.Services
{
    public class PackingService
    {
        private readonly WmsDbContext _db;
        public PackingService(WmsDbContext db) { _db = db; }

        public async Task<Package> CreatePackageAsync(Guid waveId, Guid orderId, string user)
        {
            var package = new Package
            {
                Id = Guid.NewGuid(),
                PackageNo = await GeneratePackageBarcodeAsync(),
                WaveId = waveId,
                OrderId = orderId,
                Status = "Open",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = user
            };
            await _db.Packages.AddAsync(package);
            await _db.SaveChangesAsync();
            return package;
        }

        public async Task AddToPackageAsync(Guid packageId, Guid productId, decimal qty, string? lotNo, string? serialNo)
        {
            var package = await _db.Packages.FindAsync(packageId);
            if (package == null) throw new Exception("Package not found");
            // TODO: Validate cannot exceed AllocQty remaining for that order line
            var line = new PackageLine
            {
                Id = Guid.NewGuid(),
                PackageId = packageId,
                ProductId = productId,
                Sku = string.Empty, // Set as needed
                Qty = qty,
                LotNo = lotNo,
                SerialNo = serialNo
            };
            await _db.PackageLines.AddAsync(line);
            await _db.SaveChangesAsync();
        }

        public async Task SealPackageAsync(Guid packageId)
        {
            var package = await _db.Packages.FindAsync(packageId);
            if (package == null) throw new Exception("Package not found");
            package.Status = "Sealed";
            await _db.SaveChangesAsync();
        }

        public string GeneratePackageBarcodeString() => Guid.NewGuid().ToString("N").Substring(0, 12).ToUpper();
        private Task<string> GeneratePackageBarcodeAsync()
        {
            // TODO: Use a better sequence if needed
            return Task.FromResult(GeneratePackageBarcodeString());
        }
    }
}
