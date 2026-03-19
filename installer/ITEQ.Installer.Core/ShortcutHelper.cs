using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace ITEQ.Installer.Core
{
    public static class ShortcutHelper
    {
        // IShellLink and ShellLink COM interfaces via P/Invoke — no COMReference needed in .csproj
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        private class ShellLinkClass { }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown),
         Guid("000214F9-0000-0000-C000-000000000046")]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszFile, int cchMaxPath, IntPtr pfd, int fFlags);
            void GetIDList(out IntPtr ppidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszName, int cchMaxName);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszDir, int cchMaxPath);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszArgs, int cchMaxPath);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
            void GetHotkey(out short pwHotkey);
            void SetHotkey(short wHotkey);
            void GetShowCmd(out int piShowCmd);
            void SetShowCmd(int iShowCmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszIconPath, int cchIconPath, out int piIcon);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, int dwReserved);
            void Resolve(IntPtr hwnd, int fFlags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
        }

        public static void CreateDesktopShortcut(string shortcutName, string targetPath, string? arguments = null, string? iconPath = null)
        {
            string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string shortcutPath = Path.Combine(desktopPath, shortcutName + ".lnk");
            CreateShortcut(shortcutPath, targetPath, arguments, iconPath);
        }

        public static void CreateStartMenuShortcut(string shortcutName, string targetPath, string? arguments = null, string? iconPath = null)
        {
            string startMenuPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "ITEQ");
            Directory.CreateDirectory(startMenuPath);
            string shortcutPath = Path.Combine(startMenuPath, shortcutName + ".lnk");
            CreateShortcut(shortcutPath, targetPath, arguments, iconPath);
        }

        private static void CreateShortcut(string shortcutPath, string targetPath, string? arguments, string? iconPath)
        {
            var link = (IShellLinkW)new ShellLinkClass();
            link.SetPath(targetPath);
            link.SetWorkingDirectory(Path.GetDirectoryName(targetPath) ?? string.Empty);

            if (!string.IsNullOrEmpty(arguments))
                link.SetArguments(arguments);

            if (!string.IsNullOrEmpty(iconPath) && File.Exists(iconPath))
                link.SetIconLocation(iconPath, 0);

            var persist = (IPersistFile)link;
            persist.Save(shortcutPath, false);
        }
    }
}
