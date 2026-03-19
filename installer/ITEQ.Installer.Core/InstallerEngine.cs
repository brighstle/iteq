using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace ITEQ.Installer.Core
{
    public class InstallerEngine
    {
        private const string UninstallRegKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\ITEQ";
        private readonly InstallConfig _config;

        public InstallerEngine(InstallConfig config)
        {
            _config = config;
        }

        public async Task InstallAsync(IProgress<(int percent, string message)> progress)
        {
            // 1. Create install directories
            progress.Report((5, "Creating directories..."));
            Directory.CreateDirectory(Path.Combine(_config.InstallPath, "Server"));
            Directory.CreateDirectory(Path.Combine(_config.InstallPath, "Desktop"));
            Directory.CreateDirectory(_config.DataPath);
            Directory.CreateDirectory(Path.Combine(_config.DataPath, "Logs"));

            // 2. Copy server files
            progress.Report((20, "Installing server files..."));
            string payloadPath = Path.Combine(AppContext.BaseDirectory, "payload");
            
            if (!Directory.Exists(payloadPath))
            {
                throw new DirectoryNotFoundException($"Installer payload directory not found at: {payloadPath}. " +
                    $"The installer package may be corrupted. AppContext.BaseDirectory: {AppContext.BaseDirectory}");
            }

            string serverPayload = Path.Combine(payloadPath, "server");
            if (!Directory.Exists(serverPayload))
            {
                throw new DirectoryNotFoundException($"Server payload directory not found at: {serverPayload}");
            }
            CopyDirectory(serverPayload, Path.Combine(_config.InstallPath, "Server"));

            // 3. Copy desktop app files
            progress.Report((40, "Installing desktop application..."));
            string desktopPayload = Path.Combine(payloadPath, "desktop");
            if (!Directory.Exists(desktopPayload))
            {
                throw new DirectoryNotFoundException($"Desktop payload directory not found at: {desktopPayload}");
            }
            CopyDirectory(desktopPayload, Path.Combine(_config.InstallPath, "Desktop"));

            // Verify desktop executable was copied successfully
            if (!File.Exists(_config.DesktopExePath))
            {
                throw new FileNotFoundException($"Desktop application failed to copy. Expected at: {_config.DesktopExePath}");
            }

            // 4. Write server configuration
            progress.Report((55, "Writing configuration..."));
            WriteServerConfig();

            // 5. Register Windows Service for the backend API
            progress.Report((65, "Registering background service..."));
            await RegisterWindowsServiceAsync();

            // 6. Start the service
            progress.Report((75, "Starting ITEQ Server service..."));
            await StartWindowsServiceAsync();

            // 7. Create desktop and start menu shortcuts
            progress.Report((85, "Creating shortcuts..."));
            PostInstallActions.CreateITEQShortcuts();

            // 8. Register in Add/Remove Programs and copy uninstaller
            progress.Report((95, "Registering uninstaller..."));
            CopyUninstallerToInstallDir();
            RegisterUninstallEntry();

            progress.Report((100, "Installation complete!"));
        }

        private void CopyUninstallerToInstallDir()
        {
            string uninstallDest = Path.Combine(_config.InstallPath, "uninstall.exe");
            string selfExe = Environment.ProcessPath ?? string.Empty;
            if (!string.IsNullOrEmpty(selfExe) && File.Exists(selfExe))
                File.Copy(selfExe, uninstallDest, overwrite: true);
        }

        private void RegisterUninstallEntry()
        {
            string uninstallExe = Path.Combine(_config.InstallPath, "uninstall.exe");
            string displayIcon = File.Exists(_config.DesktopExePath) ? _config.DesktopExePath : uninstallExe;

            long estimatedSizeKb = GetDirectorySizeKb(_config.InstallPath);

            using var key = Registry.LocalMachine.CreateSubKey(UninstallRegKey, writable: true);
            key.SetValue("DisplayName", "ITEQ Enterprise");
            key.SetValue("DisplayVersion", "1.0.0");
            key.SetValue("Publisher", "ITEQ Solutions Ltd");
            key.SetValue("InstallLocation", _config.InstallPath);
            key.SetValue("UninstallString", $"\"{uninstallExe}\" /uninstall");
            key.SetValue("QuietUninstallString", $"\"{uninstallExe}\" /uninstall /quiet");
            key.SetValue("DisplayIcon", displayIcon);
            key.SetValue("NoModify", 1, RegistryValueKind.DWord);
            key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            key.SetValue("EstimatedSize", (int)Math.Min(estimatedSizeKb, int.MaxValue), RegistryValueKind.DWord);
        }

        public static void RemoveUninstallEntry()
        {
            Registry.LocalMachine.DeleteSubKeyTree(UninstallRegKey, throwOnMissingSubKey: false);
        }

        private static long GetDirectorySizeKb(string path)
        {
            if (!Directory.Exists(path)) return 0;
            long bytes = 0;
            foreach (string f in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
            {
                try { bytes += new FileInfo(f).Length; } catch { }
            }
            return bytes / 1024;
        }

        private void WriteServerConfig()
        {
            var config = new
            {
                DbConnectionString = _config.ConnectionString,
                HttpPort = _config.ApiPort,
                LogPath = Path.Combine(_config.DataPath, "Logs")
            };

            string json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(Path.Combine(_config.DataPath, "server.json"), json);
        }

        private async Task RegisterWindowsServiceAsync()
        {
            // Remove existing service if it was installed before
            await RunProcessAsync("sc.exe", "stop ITEQ.Server");
            await RunProcessAsync("sc.exe", "delete ITEQ.Server");
            await Task.Delay(1500);

            await RunProcessAsync("sc.exe",
                $"create ITEQ.Server binPath= \"{_config.ServerExePath}\" DisplayName= \"ITEQ Server\" start= auto");
            await RunProcessAsync("sc.exe",
                "description ITEQ.Server \"ITEQ Enterprise Server - Backend API\"");
        }

        private async Task StartWindowsServiceAsync()
        {
            await RunProcessAsync("sc.exe", "start ITEQ.Server");
            await Task.Delay(2000);
        }

        private static async Task<int> RunProcessAsync(string fileName, string arguments)
        {
            var psi = new ProcessStartInfo(fileName, arguments)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using var proc = Process.Start(psi);
            if (proc == null) return -1;
            await proc.WaitForExitAsync();
            return proc.ExitCode;
        }

        private static void CopyDirectory(string source, string destination)
        {
            if (!Directory.Exists(source))
            {
                throw new DirectoryNotFoundException($"Source directory not found: {source}");
            }

            Directory.CreateDirectory(destination);

            var files = Directory.GetFiles(source, "*", SearchOption.AllDirectories);
            if (files.Length == 0)
            {
                throw new InvalidOperationException($"No files found in source directory: {source}");
            }

            foreach (string file in files)
            {
                try
                {
                    string relativePath = Path.GetRelativePath(source, file);
                    string destFile = Path.Combine(destination, relativePath);
                    Directory.CreateDirectory(Path.GetDirectoryName(destFile)!);
                    
                    // Copy with retry logic for file locks
                    int retries = 3;
                    while (retries > 0)
                    {
                        try
                        {
                            File.Copy(file, destFile, overwrite: true);
                            break; // Success
                        }
                        catch (IOException) when (retries > 1)
                        {
                            retries--;
                            System.Threading.Thread.Sleep(100);
                        }
                    }

                    // Verify the file was copied
                    if (!File.Exists(destFile))
                    {
                        throw new InvalidOperationException($"File copy verification failed: {destFile}");
                    }
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException($"Failed to copy file: {file} -> {Path.Combine(destination, Path.GetRelativePath(source, file))}", ex);
                }
            }
        }
    }
}
