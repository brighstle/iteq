using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.Infrastructure.Services
{
    public class PosService
    {
        private readonly ITEQDbContext _db;
        public PosService(ITEQDbContext db) => _db = db;

        public async Task<Guid> AddSaleAsync(PosSale sale)
        {
            _db.Add(sale);
            await _db.SaveChangesAsync();
            return sale.Id;
        }

        public async Task<List<PosSale>> GetUnsyncedSalesAsync()
        {
            return await _db.Set<PosSale>().Include(s => s.Items).Where(s => !s.Synced).ToListAsync();
        }

        public async Task MarkSalesSyncedAsync(List<Guid> saleIds)
        {
            var sales = await _db.Set<PosSale>().Where(s => saleIds.Contains(s.Id)).ToListAsync();
            foreach (var s in sales) s.Synced = true;
            await _db.SaveChangesAsync();
        }
    }
}
