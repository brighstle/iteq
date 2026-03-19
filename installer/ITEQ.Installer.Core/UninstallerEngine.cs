using System;
using System.IO;
using System.Threading.Tasks;

namespace ITEQ.Installer.Core
{
    public class UninstallerEngine
    {
        private readonly InstallConfig _config;

        public UninstallerEngine(InstallConfig config)
        {
            _config = config;
        }

        public async Task UninstallAsync(IProgress<(int percent, string message)> progress)
        {
            // 1. Stop and remove the Windows service
            progress.Report((10, "Stopping ITEQ Server service..."));
            await RunProcessAsync("sc.exe", "stop ITEQ.Server");
            await Task.Delay(1500);

            progress.Report((25, "Removing ITEQ Server service..."));
            await RunProcessAsync("sc.exe", "delete ITEQ.Server");
            await Task.Delay(500);

            // 2. Remove shortcuts
            progress.Report((40, "Removing shortcuts..."));
            RemoveShortcuts();

            // 3. Remove registry uninstall entry
            progress.Report((55, "Removing registry entries..."));
            InstallerEngine.RemoveUninstallEntry();

            // 4. Delete data folder
            progress.Report((70, "Removing application data..."));
            DeleteDirectory(_config.DataPath);

            // 5. Delete install folder (last — uninstall.exe is inside it)
            //    Schedule deletion via cmd so the running exe can be removed after exit
            progress.Report((90, "Removing installed files..."));
            ScheduleInstallDirDelete(_config.InstallPath);

            progress.Report((100, "Uninstall complete."));
        }

        private static void RemoveShortcuts()
        {
            string desktopLnk = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "ITEQ POS.lnk");
            if (File.Exists(desktopLnk))
                File.Delete(desktopLnk);

            string startMenuDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "ITEQ");
            DeleteDirectory(startMenuDir);
        }

        private static void DeleteDirectory(string path)
        {
            if (Directory.Exists(path))
            {
                try { Directory.Delete(path, recursive: true); }
                catch { /* best-effort */ }
            }
        }

        /// <summary>
        /// Schedules deletion of the install directory (which contains the running uninstall.exe)
        /// by spawning a detached cmd.exe that waits for this process to exit, then deletes the folder.
        /// </summary>
        private static void ScheduleInstallDirDelete(string installPath)
        {
            int pid = Environment.ProcessId;
            string args = $"/c taskkill /f /pid {pid} & timeout /t 2 & rmdir /s /q \"{installPath}\"";
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = args,
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
            });
        }

        private static async Task<int> RunProcessAsync(string fileName, string arguments)
        {
            var psi = new System.Diagnostics.ProcessStartInfo(fileName, arguments)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using var proc = System.Diagnostics.Process.Start(psi);
            if (proc == null) return -1;
            await proc.WaitForExitAsync();
            return proc.ExitCode;
        }
    }
}
