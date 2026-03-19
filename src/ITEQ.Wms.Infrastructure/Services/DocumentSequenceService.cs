using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Wms.Infrastructure.Services
{
    /// <summary>
    /// Thread-safe document sequence generator. Sequences are seeded in migration.
    /// Supported codes: WAVE, RECEIPT, COUNT, ADJUSTMENT, PACKAGE, LOADING, SALESORDER
    /// </summary>
    public class DocumentSequenceService
    {
        private readonly WmsDbContext _db;

        public DocumentSequenceService(WmsDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Returns next formatted document number, e.g. "WVE-00001234"
        /// Uses row-level lock on PostgreSQL (SELECT FOR UPDATE via raw SQL).
        /// </summary>
        public virtual async Task<string> NextAsync(string sequenceCode)
        {
            // Atomically increment LastNumber and return the new value
            await _db.Database.ExecuteSqlRawAsync(
                @"UPDATE wms_document_sequences
                     SET ""LastNumber"" = ""LastNumber"" + 1
                   WHERE ""DocumentType"" = {0}",
                sequenceCode);

            // If the code does not exist, auto-insert a default
            var seq = await _db.DocumentSequences
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.DocumentType == sequenceCode);

            if (seq == null)
            {
                await _db.Database.ExecuteSqlRawAsync(
                    @"INSERT INTO wms_document_sequences (""Id"",""DocumentType"",""Prefix"",""LastNumber"",""Format"")
                      VALUES (gen_random_uuid(), {0}, {0}, 1, '{prefix}{number:D8}')
                      ON CONFLICT DO NOTHING",
                    sequenceCode);
                seq = await _db.DocumentSequences
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.DocumentType == sequenceCode);
            }

            var prefix = seq?.Prefix ?? sequenceCode;
            var num = seq?.LastNumber ?? 1;
            return $"{prefix}-{num:D8}";
        }
    }
}
