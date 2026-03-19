using System.Net.Http;
using System.Windows.Controls;
using System.Windows;

namespace ITEQ.Installer.Wizard.Pages
{
    public partial class ClientConfigPage : Page
    {
        public ClientConfigPage()
        {
            InitializeComponent();
        }

        private async void TestConnection_Click(object sender, RoutedEventArgs e)
        {
            string server = ServerIpBox.Text;
            string port = ServerPortBox.Text;
            if (string.IsNullOrWhiteSpace(port)) port = "5401";
            string url = $"http://{server}:{port}/health";
            using var client = new HttpClient();
            try
            {
                var response = await client.GetAsync(url);
                if (response.IsSuccessStatusCode)
                    TestResultBlock.Text = "Connection successful.";
                else
                    TestResultBlock.Text = $"Failed: {response.StatusCode}";
            }
            catch
            {
                TestResultBlock.Text = "Connection failed.";
            }
        }

        private void Next_Click(object sender, RoutedEventArgs e)
        {
            // Collect config and navigate
            NavigationService?.Navigate(new ReadyPage());
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }
    }
}