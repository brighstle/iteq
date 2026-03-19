using System.Collections.Generic;

namespace ITEQ.Server.Infrastructure.DTOs.Imports
{
    /// <summary>
    /// Extended result for a dry-run import.
    /// No database writes occur; this shows exactly what a real import would do.
    /// </summary>
    public class DryRunImportResult : ImportResult
    {
        public bool IsDryRun { get; } = true;

        /// <summary>Up to 20 sample rows that would be INSERTED.</summary>
        public List<string> SampleInserts { get; set; } = new();

        /// <summary>Up to 20 sample rows that would be UPDATED (already exist by code).</summary>
        public List<string> SampleUpdates { get; set; } = new();

        /// <summary>Number of opening stock entries that would be created.</summary>
        public int StockEntriesWouldCreate { get; set; }

        public void AddSampleInsert(string description)
        {
            if (SampleInserts.Count < 20) SampleInserts.Add(description);
        }

        public void AddSampleUpdate(string description)
        {
            if (SampleUpdates.Count < 20) SampleUpdates.Add(description);
        }
    }

    /// <summary>Combined dry-run result for the /dry-run/all endpoint.</summary>
    public class AllDryRunResult
    {
        public DryRunImportResult Vendors   { get; set; } = new() { Entity = "Vendors"   };
        public DryRunImportResult Products  { get; set; } = new() { Entity = "Products"  };
        public DryRunImportResult Customers { get; set; } = new() { Entity = "Customers" };
    }
}
