using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.Infrastructure.Services
{
    public class VatService
    {
        private readonly ITEQDbContext _db;
        public VatService(ITEQDbContext db) => _db = db;

        public async Task<Guid> AddRateAsync(VatRate rate)
        {
            _db.Add(rate);
            await _db.SaveChangesAsync();
            return rate.Id;
        }

        public async Task<Guid> AddCategoryAsync(VatCategory cat)
        {
            _db.Add(cat);
            await _db.SaveChangesAsync();
            return cat.Id;
        }

        public async Task<Guid> PostVatAsync(Guid salesOrderId, decimal amount, decimal vatAmount, string reference)
        {
            var posting = new VatPosting { SalesOrderId = salesOrderId, Amount = amount, VatAmount = vatAmount, Date = DateTime.UtcNow, Reference = reference };
            _db.Add(posting);
            await _db.SaveChangesAsync();
            return posting.Id;
        }

        public async Task<List<VatPosting>> GetVatPostingsAsync(DateTime? from = null, DateTime? to = null)
        {
            var q = _db.Set<VatPosting>().AsNoTracking();
            if (from.HasValue) q = q.Where(v => v.Date >= from.Value);
            if (to.HasValue) q = q.Where(v => v.Date <= to.Value);
            return await q.ToListAsync();
        }

        public async Task<decimal> GetVatSummaryAsync(DateTime? from = null, DateTime? to = null)
        {
            var q = _db.Set<VatPosting>().AsNoTracking();
            if (from.HasValue) q = q.Where(v => v.Date >= from.Value);
            if (to.HasValue) q = q.Where(v => v.Date <= to.Value);
            return await q.SumAsync(v => v.VatAmount);
        }
    }
}
