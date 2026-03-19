using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.Infrastructure.Services
{
    public class WaveService
    {
        private readonly ITEQDbContext _db;
        public WaveService(ITEQDbContext db) => _db = db;

        public async Task<Guid> ReserveOrderAsync(Guid salesOrderId)
        {
            var order = await _db.Set<SalesOrder>().Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == salesOrderId);
            if (order == null) throw new Exception("Order not found");
            foreach (var item in order.Items)
            {
                var res = new Reservation
                {
                    SalesOrderId = salesOrderId,
                    ProductId = item.ProductId,
                    Quantity = (int)item.Qty,
                    Date = DateTime.UtcNow
                };
                _db.Add(res);
            }
            await _db.SaveChangesAsync();
            return salesOrderId;
        }

        public async Task<Guid> CreateWaveAsync(List<Guid> reservationIds)
        {
            var wave = new Wave { Date = DateTime.UtcNow };
            foreach (var rid in reservationIds)
            {
                var res = await _db.Set<Reservation>().FirstOrDefaultAsync(r => r.Id == rid);
                if (res == null) continue;
                // Find bin with stock (simplified FIFO)
                var bin = await _db.Bins.FirstOrDefaultAsync();
                wave.Picks.Add(new WavePick { ReservationId = rid, BinId = bin?.Id ?? Guid.Empty, Quantity = res.Quantity });
            }
            _db.Add(wave);
            await _db.SaveChangesAsync();
            return wave.Id;
        }

        public async Task ExecutePickAsync(Guid waveId)
        {
            var wave = await _db.Set<Wave>().Include(w => w.Picks).FirstOrDefaultAsync(w => w.Id == waveId);
            if (wave == null) throw new Exception("Wave not found");
            foreach (var pick in wave.Picks)
            {
                var res = await _db.Set<Reservation>().FirstOrDefaultAsync(r => r.Id == pick.ReservationId);
                if (res != null) res.IsPicked = true;
            }
            await _db.SaveChangesAsync();
        }
    }
}
