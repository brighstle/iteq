using System;
using System.Linq;
using System.Windows;

namespace ITEQ.Installer.Wizard
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            bool isUninstall = e.Args.Any(a =>
                a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase) ||
                a.Equals("--uninstall", StringComparison.OrdinalIgnoreCase));

            if (isUninstall)
            {
                new UninstallWindow().Show();
            }
            else
            {
                new MainWindow().Show();
            }
        }
    }
}