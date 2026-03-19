using ITEQ.Installer.Core;
using System;
using System.Windows;
using System.Windows.Controls;

namespace ITEQ.Installer.Wizard.Pages
{
    public partial class ProgressPage : Page
    {
        private bool _installationInProgress = false;

        public ProgressPage()
        {
            InitializeComponent();
            Loaded += async (s, e) => await RunInstallAsync();
        }

        private async System.Threading.Tasks.Task RunInstallAsync()
        {
            _installationInProgress = true;
            BackButton.IsEnabled = false;
            CancelButton.IsEnabled = true;

            var engine = new InstallerEngine(InstallConfig.Current);
            var progress = new Progress<(int percent, string message)>(update =>
            {
                InstallProgressBar.Value = update.percent;
                StatusText.Text = update.message;
            });

            try
            {
                await engine.InstallAsync(progress);
                _installationInProgress = false;
                NavigationService?.Navigate(new FinishPage());
            }
            catch (Exception ex)
            {
                _installationInProgress = false;
                StatusText.Text = $"Error: {ex.Message}";
                CancelButton.IsEnabled = true;
            }
        }

        private void Back_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (!_installationInProgress)
            {
                NavigationService?.GoBack();
            }
        }

        private void Cancel_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}