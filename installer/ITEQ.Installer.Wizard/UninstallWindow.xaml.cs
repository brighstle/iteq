using ITEQ.Installer.Core;
using System;
using System.Windows;

namespace ITEQ.Installer.Wizard
{
    public partial class UninstallWindow : Window
    {
        public UninstallWindow()
        {
            InitializeComponent();
        }

        private async void Uninstall_Click(object sender, RoutedEventArgs e)
        {
            UninstallButton.IsEnabled = false;
            CancelButton.IsEnabled = false;

            var engine = new UninstallerEngine(InstallConfig.Current);
            var progress = new Progress<(int percent, string message)>(update =>
            {
                UninstallProgressBar.Value = update.percent;
                StatusText.Text = update.message;
            });

            try
            {
                await engine.UninstallAsync(progress);
                MessageBox.Show("ITEQ Enterprise has been successfully uninstalled.",
                    "Uninstall Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                Application.Current.Shutdown();
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Error: {ex.Message}";
                UninstallButton.IsEnabled = true;
                CancelButton.IsEnabled = true;
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}
