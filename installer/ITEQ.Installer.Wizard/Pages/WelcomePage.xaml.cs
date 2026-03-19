using System.Windows.Controls;
using System.Windows;

namespace ITEQ.Installer.Wizard.Pages
{
    public partial class WelcomePage : Page
    {
        public WelcomePage()
        {
            InitializeComponent();
        }

        private void Next_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new LicensePage());
        }

        private void Uninstall_Click(object sender, RoutedEventArgs e)
        {
            new UninstallWindow().Show();
            Window.GetWindow(this)?.Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Window.GetWindow(this)?.Close();
        }
    }
}