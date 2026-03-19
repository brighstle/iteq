using ITEQ.Installer.Core;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace ITEQ.Installer.Wizard.Pages
{
    public partial class FinishPage : Page
    {
        public FinishPage()
        {
            InitializeComponent();
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            // Allow navigating back to review installation settings
            NavigationService?.GoBack();
        }

        private void Finish_Click(object sender, RoutedEventArgs e)
        {
            if (LaunchCheckBox.IsChecked == true)
            {
                string exePath = InstallConfig.Current.DesktopExePath;
                if (File.Exists(exePath))
                    Process.Start(new ProcessStartInfo(exePath) { UseShellExecute = true });
            }
            Application.Current.Shutdown();
        }
    }
}