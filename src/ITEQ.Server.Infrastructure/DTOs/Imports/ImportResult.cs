using System.Collections.Generic;

namespace ITEQ.Server.Infrastructure.DTOs.Imports
{
    /// <summary>
    /// Summary returned by each QuickBooks import operation.
    /// </summary>
    public class ImportResult
    {
        public string Entity { get; set; } = string.Empty;
        public int TotalRows { get; set; }
        public int Inserted { get; set; }
        public int Updated { get; set; }
        public int Skipped { get; set; }
        public int Errors { get; set; }

        // Capped at 50 entries each to keep response payloads reasonable
        public List<string> SkippedReasons { get; set; } = new();
        public List<string> ErrorMessages { get; set; } = new();

        public void AddSkip(string reason)
        {
            Skipped++;
            if (SkippedReasons.Count < 50)
                SkippedReasons.Add(reason);
        }

        public void AddError(string message)
        {
            Errors++;
            if (ErrorMessages.Count < 50)
                ErrorMessages.Add(message);
        }
    }

    /// <summary>
    /// Combined result returned by the /all endpoint.
    /// </summary>
    public class AllImportResult
    {
        public ImportResult Customers { get; set; } = new() { Entity = "Customers" };
        public ImportResult Products  { get; set; } = new() { Entity = "Products"  };
        public ImportResult Vendors   { get; set; } = new() { Entity = "Vendors"   };
    }
}
