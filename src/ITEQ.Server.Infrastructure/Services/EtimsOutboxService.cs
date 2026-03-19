using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.Infrastructure.Services
{
    public class EtimsOutboxService
    {
        private readonly ITEQDbContext _db;
        public EtimsOutboxService(ITEQDbContext db) => _db = db;

        public async Task<Guid> EnqueueAsync(string type, Guid refId, object payload)
        {
            var outbox = new EtimsOutbox
            {
                Type = type,
                RefId = refId,
                Payload = JsonSerializer.Serialize(payload),
                Created = DateTime.UtcNow,
                Status = "Pending"
            };
            _db.Add(outbox);
            await _db.SaveChangesAsync();
            return outbox.Id;
        }

        public async Task<List<EtimsOutbox>> GetPendingAsync()
        {
            return await _db.Set<EtimsOutbox>().Where(o => o.Status == "Pending").ToListAsync();
        }

        public async Task MarkSentAsync(Guid id, string response)
        {
            var o = await _db.Set<EtimsOutbox>().FindAsync(id);
            if (o != null) { o.Status = "Sent"; o.Response = response; await _db.SaveChangesAsync(); }
        }

        public async Task MarkFailedAsync(Guid id, string response)
        {
            var o = await _db.Set<EtimsOutbox>().FindAsync(id);
            if (o != null) { o.Status = "Failed"; o.Response = response; o.RetryCount++; o.LastTried = DateTime.UtcNow; await _db.SaveChangesAsync(); }
        }
    }
}
