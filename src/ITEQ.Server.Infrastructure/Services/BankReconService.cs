using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.Infrastructure.Services
{
    public class BankReconService
    {
        private readonly ITEQDbContext _db;
        public BankReconService(ITEQDbContext db) => _db = db;

        public async Task<Guid> AddBankAccountAsync(BankAccount account)
        {
            _db.BankAccounts.Add(account);
            await _db.SaveChangesAsync();
            return account.Id;
        }

        public async Task ImportStatementCsvAsync(Guid bankAccountId, Stream csvStream)
        {
            using var reader = new StreamReader(csvStream);
            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                var parts = line.Split(',');
                if (parts.Length < 4) continue;
                if (!DateTime.TryParse(parts[0].Trim(), out var date)) continue;
                if (!decimal.TryParse(parts[1].Trim(), out var amount)) continue;
                var stmt = new BankStatement
                {
                    BankAccountId = bankAccountId,
                    Date = date,
                    Amount = amount,
                    Reference = parts[2].Trim(),
                    Description = parts[3].Trim()
                };
                _db.BankStatements.Add(stmt);
            }
            await _db.SaveChangesAsync();
        }

        public async Task<List<BankStatement>> GetUnmatchedStatementsAsync(Guid bankAccountId)
        {
            return await _db.BankStatements.AsNoTracking().Where(s => s.BankAccountId == bankAccountId && !s.IsMatched).ToListAsync();
        }

        public async Task MatchStatementAsync(Guid statementId)
        {
            var stmt = await _db.BankStatements.FindAsync(statementId);
            if (stmt != null) { stmt.IsMatched = true; await _db.SaveChangesAsync(); }
        }
    }
}
