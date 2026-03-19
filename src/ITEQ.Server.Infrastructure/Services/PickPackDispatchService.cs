using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.Infrastructure.Services
{
    public class PickPackDispatchService
    {
        private readonly ITEQDbContext _db;
        public PickPackDispatchService(ITEQDbContext db) => _db = db;

        public async Task<Guid> StartPickAsync(Guid wavePickId, Guid userId)
        {
            var pick = new PickTask { WavePickId = wavePickId, UserId = userId, Started = DateTime.UtcNow };
            _db.Add(pick);
            await _db.SaveChangesAsync();
            return pick.Id;
        }

        public async Task CompletePickAsync(Guid pickTaskId, bool isShortPick)
        {
            var pick = await _db.Set<PickTask>().FindAsync(pickTaskId);
            if (pick == null) throw new Exception("PickTask not found");
            pick.Completed = DateTime.UtcNow;
            pick.IsShortPick = isShortPick;
            await _db.SaveChangesAsync();
        }

        public async Task<Guid> StartPackAsync(Guid pickTaskId, Guid userId, string? packageLabel)
        {
            var pack = new PackTask { PickTaskId = pickTaskId, UserId = userId, Started = DateTime.UtcNow, PackageLabel = packageLabel };
            _db.Add(pack);
            await _db.SaveChangesAsync();
            return pack.Id;
        }

        public async Task CompletePackAsync(Guid packTaskId)
        {
            var pack = await _db.Set<PackTask>().FindAsync(packTaskId);
            if (pack == null) throw new Exception("PackTask not found");
            pack.Completed = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        public async Task<Guid> DispatchAsync(Guid packTaskId, Guid carrierId, string? trackingNumber)
        {
            var dispatch = new Dispatch { PackTaskId = packTaskId, CarrierId = carrierId, Dispatched = DateTime.UtcNow, TrackingNumber = trackingNumber };
            _db.Add(dispatch);
            await _db.SaveChangesAsync();
            return dispatch.Id;
        }
    }
}
