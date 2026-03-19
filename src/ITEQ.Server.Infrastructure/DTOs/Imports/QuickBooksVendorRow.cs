namespace ITEQ.Server.Infrastructure.DTOs.Imports
{
    /// <summary>
    /// Intermediate DTO populated from a single QuickBooks POS Vendor Export CSV row.
    /// </summary>
    public class QuickBooksVendorRow
    {
        /// <summary>Company name (or First+Last if company is blank).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Contact person's full name (First + Last).</summary>
        public string ContactPerson { get; set; } = string.Empty;

        /// <summary>Mapped from "Account #" / "Account No". Auto-generated from Name if blank.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Primary phone number.</summary>
        public string Phone { get; set; } = string.Empty;

        /// <summary>Email address.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Composed from Address fields (Address 1, City, State, Zip).</summary>
        public string Location { get; set; } = string.Empty;

        public bool IsValid => !string.IsNullOrWhiteSpace(Name);

        public string? ValidationError => IsValid ? null : "Blank vendor name";
    }
}
