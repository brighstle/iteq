using System;
using System.Text;
using System.Text.Json;
using System.Windows;
using ITEQ.Client.Common;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class AddUserDialog : Window
    {
        private readonly ApiClient _api;

        public AddUserDialog(ApiClient api)
        {
            InitializeComponent();
            _api = api;
        }

        private async void Create_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = string.Empty;
            if (string.IsNullOrWhiteSpace(UsernameBox.Text)) { ErrorText.Text = "Username required."; return; }
            if (string.IsNullOrWhiteSpace(PwdBox.Password)) { ErrorText.Text = "Password required."; return; }
            if (PwdBox.Password != PwdConfirmBox.Password) { ErrorText.Text = "Passwords do not match."; return; }

            var role = (RoleBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString() ?? "viewer";
            var payload = new { Username = UsernameBox.Text.Trim(), FullName = FullNameBox.Text.Trim(), Password = PwdBox.Password, Role = role };
            var content = new System.Net.Http.StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            try
            {
                var resp = await _api.PostAsync("auth/register", content);
                if (resp.IsSuccessStatusCode)
                    DialogResult = true;
                else
                    ErrorText.Text = $"Error {(int)resp.StatusCode}: {await resp.Content.ReadAsStringAsync()}";
            }
            catch (Exception ex)
            {
                ErrorText.Text = ex.Message;
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
