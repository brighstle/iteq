using System.Windows;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class LoginView : Window
    {
        // Removed duplicate constructor causing CS0111 error

        private async void Login_Click(object sender, RoutedEventArgs e)
        {
            var api = new ApiClient();
            var username = UsernameBox.Text;
            var password = PasswordBox.Password;
            ErrorBlock.Text = "";
            var response = await api.PostAsync("/auth/login", new { username, password });
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var token = System.Text.Json.JsonDocument.Parse(json).RootElement.GetProperty("token").GetString();
                if (!string.IsNullOrEmpty(token))
                {
                    AuthTokenStore.SaveToken(token);
                    api.SetToken(token);
                    // Test /health
                    var healthResp = await api.GetAsync("/health");
                    if (healthResp.IsSuccessStatusCode)
                    {
                        var shell = new ShellView();
                        shell.Show();
                        this.Close();
                    }
                    else
                    {
                        ErrorBlock.Text = "Connection error: /health failed.";
                    }
                }
                else
                {
                    ErrorBlock.Text = "Login failed: No token.";
                }
            }
            else
            {
                ErrorBlock.Text = "Login failed: Invalid credentials.";
            }
        }
    }
}