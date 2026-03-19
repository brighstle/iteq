using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using ITEQ.Client.Common;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class AddEditUserDialog : Window
    {
        private readonly ApiClient _api;
        private List<(string Id, string Name)> _roles = new();
        private string _userId = ""; // Empty for new user, set for edit

        public string ResultUsername { get; set; } = "";
        public string ResultEmail { get; set; } = "";
        public string ResultPassword { get; set; } = "";
        public string ResultRoleId { get; set; } = "";

        public AddEditUserDialog(string userId = "")
        {
            InitializeComponent();
            _userId = userId;
            _api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (token != null) _api.SetToken(token);
            Loaded += async (_, _) => await LoadAsync();
        }

        private async Task LoadAsync()
        {
            try
            {
                // Load roles
                var rolesResp = await _api.GetAsync("api/admin/roles");
                if (rolesResp.IsSuccessStatusCode)
                {
                    var json = await rolesResp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var roleList = JsonSerializer.Deserialize<List<RoleItem>>(json, opts) ?? new();
                    foreach (var role in roleList)
                    {
                        _roles.Add((role.Id, role.Name));
                    }
                    RoleCombo.ItemsSource = _roles;
                    if (_roles.Count > 0) RoleCombo.SelectedIndex = 0;
                }

                // Load user data if editing
                if (!string.IsNullOrEmpty(_userId))
                {
                    Title = "Edit User";
                    PasswordLabel.Visibility = Visibility.Collapsed;
                    PasswordBox.Visibility = Visibility.Collapsed;
                    SaveButton.Content = "Update";
                    // In a full implementation, load user data here
                }
                else
                {
                    Title = "Add User";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading roles: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            var username = UsernameBox.Text?.Trim() ?? "";
            var email = EmailBox.Text?.Trim() ?? "";
            var password = PasswordBox.Password ?? "";
            var selectedRole = RoleCombo.SelectedItem as (string Id, string Name)? ?? ("", "");

            if (string.IsNullOrWhiteSpace(username))
            {
                MessageBox.Show("Username is required", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Check password for new user
            if (string.IsNullOrEmpty(_userId) && string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Password is required for new user", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (string.IsNullOrEmpty(_userId))
                {
                    // Create new user
                    var req = new
                    {
                        username,
                        password,
                        email,
                        roleId = selectedRole.Id
                    };
                    var resp = await _api.PostAsync("api/admin/users", req);
                    if (!resp.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Failed to create user", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }
                else
                {
                    // Update existing user
                    var req = new
                    {
                        email,
                        roleId = selectedRole.Id
                    };
                    var resp = await _api.PutAsync($"api/admin/users/{_userId}", new System.Net.Http.StringContent(
                        JsonSerializer.Serialize(req),
                        System.Text.Encoding.UTF8,
                        "application/json"
                    ));
                    if (!resp.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Failed to update user", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }

                ResultUsername = username;
                ResultEmail = email;
                ResultPassword = password;
                ResultRoleId = selectedRole.Id;
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private class RoleItem
        {
            public string Id { get; set; } = "";
            public string Name { get; set; } = "";
        }
    }
}
