namespace ITEQ.Server.Infrastructure.DTOs.Imports
{
    /// <summary>
    /// Intermediate DTO populated from a single QuickBooks POS Customer Export CSV row.
    /// Supports all common QuickBooks POS column name variants (V8, V12, Multi-store).
    /// </summary>
    public class QuickBooksCustomerRow
    {
        /// <summary>Full customer display name (First+Last, or Company).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Mapped from "Account #" / "Account No". Auto-generated from Name if blank.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Primary phone number.</summary>
        public string Phone { get; set; } = string.Empty;

        /// <summary>Email address.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Composed from Bill Address fields.</summary>
        public string Location { get; set; } = string.Empty;

        /// <summary>Open/AR balance.</summary>
        public decimal Balance { get; set; }

        /// <summary>True if the row has enough data to be worth importing.</summary>
        public bool IsValid => !string.IsNullOrWhiteSpace(Name);

        public string? ValidationError => IsValid ? null : "Blank customer name";
    }
}
