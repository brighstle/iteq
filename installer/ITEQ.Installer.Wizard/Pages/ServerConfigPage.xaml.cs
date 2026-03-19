using ITEQ.Installer.Core;
using System.Windows.Controls;
using System.Windows;

namespace ITEQ.Installer.Wizard.Pages
{
    public partial class ServerConfigPage : Page
    {
        public ServerConfigPage()
        {
            InitializeComponent();
            ExistingPgRadio.Checked += (s, e) => PgConfigPanel.Visibility = Visibility.Visible;
            ExistingPgRadio.Unchecked += (s, e) => PgConfigPanel.Visibility = Visibility.Collapsed;
            InstallPgRadio.Checked += (s, e) => PgConfigPanel.Visibility = Visibility.Collapsed;
        }

        private void Next_Click(object sender, RoutedEventArgs e)
        {
            var config = InstallConfig.Current;
            config.IsServerInstall = true;
            config.IsSingleMode = SingleModeRadio.IsChecked == true;
            config.UseExistingPostgres = ExistingPgRadio.IsChecked == true;

            if (config.UseExistingPostgres)
            {
                config.PgHost = string.IsNullOrWhiteSpace(PgHostBox.Text) ? "localhost" : PgHostBox.Text.Trim();
                config.PgPort = string.IsNullOrWhiteSpace(PgPortBox.Text) ? "5432" : PgPortBox.Text.Trim();
                config.PgDatabase = string.IsNullOrWhiteSpace(PgDbBox.Text) ? "iteqdb" : PgDbBox.Text.Trim();
                config.PgUser = string.IsNullOrWhiteSpace(PgUserBox.Text) ? "postgres" : PgUserBox.Text.Trim();
                config.PgPassword = PgPassBox.Password;
            }

            NavigationService?.Navigate(new ReadyPage());
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }
    }
}