namespace ITEQ.Server.Domain.Entities
{
    /// <summary>
    /// System-wide configuration settings (key/value pairs, grouped by category)
    /// Examples: company.name, pos.tax_rate, pos.currency, inventory.reorder_level, etc.
    /// </summary>
    public class SystemSetting
    {
        public int Id { get; set; }
        public string SettingKey { get; set; } = string.Empty;     // e.g. "company.name", "pos.tax_rate"
        public string SettingValue { get; set; } = string.Empty;   // e.g. "ITEQ Solutions Ltd", "16"
        public string Group { get; set; } = string.Empty;          // "company", "pos", "inventory", "financial", "system"
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}
