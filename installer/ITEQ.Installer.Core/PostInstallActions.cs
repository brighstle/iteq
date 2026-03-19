using System;
using System.IO;
using System.Threading;

namespace ITEQ.Installer.Core
{
    public static class PostInstallActions
    {
        private const int MaxRetries = 5;
        private const int RetryDelayMs = 500;

        public static void CreateITEQShortcuts()
        {
            string exePath = InstallConfig.Current.DesktopExePath;
            
            // Wait for file to be released by file system
            if (!WaitForFileReady(exePath, MaxRetries, RetryDelayMs))
            {
                throw new FileNotFoundException($"Desktop application failed to copy to: {exePath}. File was not found after {MaxRetries} retries.");
            }

            if (!File.Exists(exePath))
            {
                throw new FileNotFoundException($"Desktop application not found at: {exePath}");
            }

            // Verify file is accessible and not locked
            try
            {
                using (var stream = File.Open(exePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    stream.Close();
                }
            }
            catch (IOException ex)
            {
                throw new IOException($"Desktop application file is locked or inaccessible: {exePath}", ex);
            }

            string iconPath = exePath; // Use the executable as the icon source

            try
            {
                ShortcutHelper.CreateDesktopShortcut("ITEQ POS", exePath, "--module=pos", iconPath);
                ShortcutHelper.CreateStartMenuShortcut("ITEQ POS", exePath, "--module=pos", iconPath);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to create shortcuts for desktop application at: {exePath}", ex);
            }
        }

        /// <summary>
        /// Waits for a file to become ready (exists and is not locked)
        /// </summary>
        private static bool WaitForFileReady(string filePath, int maxRetries, int delayMs)
        {
            for (int i = 0; i < maxRetries; i++)
            {
                if (File.Exists(filePath))
                {
                    try
                    {
                        using (var stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                        {
                            stream.Close();
                        }
                        return true; // File is ready
                    }
                    catch (IOException)
                    {
                        // File exists but is locked, retry
                        if (i < maxRetries - 1)
                            Thread.Sleep(delayMs);
                    }
                }
                else
                {
                    // File doesn't exist yet, retry
                    if (i < maxRetries - 1)
                        Thread.Sleep(delayMs);
                }
            }
            return false;
        }
    }
}