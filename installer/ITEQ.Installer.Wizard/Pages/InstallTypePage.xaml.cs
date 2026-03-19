using System.Windows.Controls;
using System.Windows;

namespace ITEQ.Installer.Wizard.Pages
{
    public partial class InstallTypePage : Page
    {
        public InstallTypePage()
        {
            InitializeComponent();
        }

        private void Next_Click(object sender, RoutedEventArgs e)
        {
            if (ServerRadio.IsChecked == true)
                NavigationService?.Navigate(new ServerConfigPage());
            else if (ClientRadio.IsChecked == true)
                NavigationService?.Navigate(new ClientConfigPage());
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }
    }
}