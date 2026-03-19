using System.Windows;
using ITEQ.Client.Common;
using System.Net.Http;
using System.Text.Json;

namespace ITEQ.WMS.Views
{
    public partial class LoginView : Window
    {
        public LoginView()
        {
            InitializeComponent();
        }

        private async void Login_Click(object sender, RoutedEventArgs e)
        {
            var username = UsernameBox.Text;
            var password = PasswordBox.Password;
            var client = new HttpClientWrapper();
            var resp = await client.PostAsync("/auth/login", new StringContent(JsonSerializer.Serialize(new { username, password }), System.Text.Encoding.UTF8, "application/json"));
            if (resp.IsSuccessStatusCode)
            {
                var json = await resp.Content.ReadAsStringAsync();
                var obj = JsonSerializer.Deserialize<LoginResult>(json);
                if (!string.IsNullOrEmpty(obj?.Token))
                {
                    TokenStorage.SaveToken(obj.Token);
                    client.SetToken(obj.Token);
                    DialogResult = true;
                    Close();
                }
                else
                {
                    ErrorText.Text = "Login failed.";
                }
            }
            else
            {
                ErrorText.Text = "Invalid credentials.";
            }
        }

        private class LoginResult
        {
            public string? Token { get; set; }
        }
    }
}
