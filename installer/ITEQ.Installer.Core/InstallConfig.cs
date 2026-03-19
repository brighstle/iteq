using System.IO;

namespace ITEQ.Installer.Core
{
    public class InstallConfig
    {
        public static InstallConfig Current { get; } = new InstallConfig();

        // Installation mode
        public bool IsServerInstall { get; set; }
        public bool IsSingleMode { get; set; } = true; // server + client on same machine

        // PostgreSQL
        public bool UseExistingPostgres { get; set; } = true;
        public string PgHost { get; set; } = "localhost";
        public string PgPort { get; set; } = "5432";
        public string PgDatabase { get; set; } = "iteqdb";
        public string PgUser { get; set; } = "postgres";
        public string PgPassword { get; set; } = "";

        // Install paths
        public string InstallPath { get; set; } = @"C:\Program Files\ITEQ";
        public string DataPath { get; set; } = @"C:\ProgramData\ITEQ";

        // API
        public int ApiPort { get; set; } = 5401;

        public string ConnectionString =>
            $"Host={PgHost};Port={PgPort};Database={PgDatabase};Username={PgUser};Password={PgPassword}";

        public string ServerExePath => Path.Combine(InstallPath, "Server", "ITEQ.Server.Api.exe");
        public string DesktopExePath => Path.Combine(InstallPath, "Desktop", "ITEQ.Desktop.Wpf.exe");
    }
}
