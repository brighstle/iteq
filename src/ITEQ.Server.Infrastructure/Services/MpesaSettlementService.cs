using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.Infrastructure.Services
{
    public class MpesaSettlementService
    {
        private readonly ITEQDbContext _db;
        public MpesaSettlementService(ITEQDbContext db) => _db = db;

        public async Task<Guid> AddSettlementAsync(MpesaSettlement settlement)
        {
            _db.MpesaSettlements.Add(settlement);
            await _db.SaveChangesAsync();
            return settlement.Id;
        }

        public async Task<List<MpesaSettlement>> GetUnclearedAsync()
        {
            return await _db.MpesaSettlements.AsNoTracking().Where(s => !s.IsCleared).ToListAsync();
        }

        public async Task ClearSettlementAsync(Guid settlementId)
        {
            var s = await _db.MpesaSettlements.FindAsync(settlementId);
            if (s != null) { s.IsCleared = true; await _db.SaveChangesAsync(); }
        }
    }
}
