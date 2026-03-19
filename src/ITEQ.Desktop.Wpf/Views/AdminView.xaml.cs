using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ITEQ.Client.Common;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class AdminView : UserControl
    {
        private readonly ApiClient _api;
        private List<UserDto> _allUsers = new();
        private List<RoleDto> _allRoles = new();
        private List<BranchDto> _allBranches = new();
        private List<SettingDto> _allSettings = new();

        public AdminView()
        {
            InitializeComponent();
            _api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (token != null) _api.SetToken(token);
            Loaded += async (_, _) => await LoadAllAsync();
        }

        private async Task LoadAllAsync()
        {
            try
            {
                await LoadUsersAsync();
                await LoadRolesAsync();
                await LoadSettingsAsync();
                await LoadBranchesAsync();
                await LoadAuditLogAsync();
                await LoadBackupHistoryAsync();

                // Set default backup path
                BackupPathBox.Text = @"C:\ProgramData\ITEQ\Backups";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading admin data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Users Tab ────────────────────────────────────────────────────────

        private async Task LoadUsersAsync()
        {
            try
            {
                var resp = await _api.GetAsync("api/admin/users");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    _allUsers = JsonSerializer.Deserialize<List<UserDto>>(json, opts) ?? new();
                    UsersGrid.ItemsSource = _allUsers;
                    UsersStatus.Text = $"Loaded {_allUsers.Count} users";
                }
            }
            catch (Exception ex)
            {
                UsersStatus.Text = $"Error loading users: {ex.Message}";
            }
        }

        private async void AddUser_Click(object s, RoutedEventArgs e)
        {
            var dlg = new AddEditUserDialog("");
            if (dlg.ShowDialog() == true)
            {
                await LoadUsersAsync();
                MessageBox.Show("User created successfully", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void EditUser_Click(object s, RoutedEventArgs e)
        {
            var selected = UsersGrid.SelectedItem as UserDto;
            if (selected == null)
            {
                MessageBox.Show("Please select a user to edit", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var dlg = new AddEditUserDialog(selected.Id);
            if (dlg.ShowDialog() == true)
            {
                _ = LoadUsersAsync();
                MessageBox.Show("User updated successfully", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private async void ResetPwd_Click(object s, RoutedEventArgs e)
        {
            var selected = UsersGrid.SelectedItem as UserDto;
            if (selected == null)
            {
                MessageBox.Show("Please select a user", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dlg = new Window
            {
                Title = "Reset Password",
                Width = 320,
                Height = 210,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Window.GetWindow(this),
                ResizeMode = ResizeMode.NoResize
            };
            var sp = new StackPanel { Margin = new Thickness(16, 16, 16, 16) };
            sp.Children.Add(new TextBlock { Text = "New Password:", Margin = new Thickness(0, 0, 0, 4), FontSize = 12 });
            var pwdBox = new PasswordBox { Padding = new Thickness(8, 6, 8, 6), FontSize = 13 };
            sp.Children.Add(pwdBox);

            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
            var btnOK = new Button { Content = "Reset", Padding = new Thickness(14, 8, 14, 8), Background = System.Windows.Media.Brushes.LimeGreen, Foreground = System.Windows.Media.Brushes.White, Width = 80, Margin = new Thickness(0, 0, 8, 0) };
            var btnCancel = new Button { Content = "Cancel", Padding = new Thickness(14, 8, 14, 8), Width = 80 };
            btnPanel.Children.Add(btnOK);
            btnPanel.Children.Add(btnCancel);
            sp.Children.Add(btnPanel);
            dlg.Content = sp;

            btnOK.Click += async (_, __) =>
            {
                var newPwd = pwdBox.Password;
                if (string.IsNullOrWhiteSpace(newPwd))
                {
                    MessageBox.Show("Password cannot be empty", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                try
                {
                    var req = new { NewPassword = newPwd };
                    var content = new System.Net.Http.StringContent(JsonSerializer.Serialize(req), System.Text.Encoding.UTF8, "application/json");
                    var resp = await _api.PostAsync($"api/admin/users/{selected.Id}/reset-password", content);
                    if (resp.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Password reset successfully", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                        dlg.Close();
                    }
                    else
                        MessageBox.Show("Failed to reset password", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };

            btnCancel.Click += (_, __) => dlg.Close();
            dlg.ShowDialog();
        }

        private async void DeactivateUser_Click(object s, RoutedEventArgs e)
        {
            var selected = UsersGrid.SelectedItem as UserDto;
            if (selected == null)
            {
                MessageBox.Show("Please select a user", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (MessageBox.Show($"Deactivate user '{selected.Username}'?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                try
                {
                    var resp = await _api.PostAsync($"api/admin/users/{selected.Id}/deactivate", new System.Net.Http.StringContent(""));
                    if (resp.IsSuccessStatusCode)
                    {
                        await LoadUsersAsync();
                        MessageBox.Show("User deactivated", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // ── Roles Tab ────────────────────────────────────────────────────────

        private async Task LoadRolesAsync()
        {
            try
            {
                var resp = await _api.GetAsync("api/admin/roles");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    _allRoles = JsonSerializer.Deserialize<List<RoleDto>>(json, opts) ?? new();
                    RolesGrid.ItemsSource = _allRoles;
                }
            }
            catch { }
        }

        private void RolesGrid_SelectionChanged(object s, SelectionChangedEventArgs e)
        {
            var selected = RolesGrid.SelectedItem as RoleDto;
            if (selected != null)
                _ = LoadRolePermissionsAsync(selected.Id);
        }

        private async Task LoadRolePermissionsAsync(string roleId)
        {
            try
            {
                var resp = await _api.GetAsync($"api/admin/roles/{roleId}/permissions");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var data = JsonSerializer.Deserialize<PermissionsDto>(json, opts) ?? new();

                    PermissionsPanel.Children.Clear();
                    var allPerms = new[] { "Sales", "Inventory", "Banking", "Reports", "Admin", "Users", "Settings" };
                    foreach (var perm in allPerms)
                    {
                        var chk = new CheckBox { Content = perm, Margin = new Thickness(0, 4, 0, 0), IsChecked = data.Permissions.Contains(perm) };
                        chk.Tag = perm;
                        PermissionsPanel.Children.Add(chk);
                    }
                }
            }
            catch { }
        }

        private async void AddRole_Click(object s, RoutedEventArgs e)
        {
            var inputDlg = new Window
            {
                Title = "Add Role",
                Width = 300,
                Height = 200,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Window.GetWindow(this),
                ResizeMode = ResizeMode.NoResize
            };
            var sp = new StackPanel { Margin = new Thickness(16, 16, 16, 16) };
            sp.Children.Add(new TextBlock { Text = "Role Name:", Margin = new Thickness(0, 0, 0, 6), FontSize = 12 });
            var nameBox = new TextBox { Padding = new Thickness(8, 6, 8, 6), FontSize = 13 };
            sp.Children.Add(nameBox);

            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 20, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
            var btnOK = new Button { Content = "Add Role", Padding = new Thickness(14, 8, 14, 8), Background = System.Windows.Media.Brushes.Green, Foreground = System.Windows.Media.Brushes.White, MinWidth = 90, Margin = new Thickness(0, 0, 8, 0) };
            var btnCancel = new Button { Content = "Cancel", Padding = new Thickness(14, 8, 14, 8), MinWidth = 80 };
            btnPanel.Children.Add(btnOK);
            btnPanel.Children.Add(btnCancel);
            sp.Children.Add(btnPanel);
            inputDlg.Content = sp;
            inputDlg.Loaded += (_, __) => nameBox.Focus();

            btnOK.Click += async (_, __) =>
            {
                var name = nameBox.Text?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(name))
                {
                    MessageBox.Show("Role name cannot be empty", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                try
                {
                    btnOK.IsEnabled = false;
                    var req = new { Name = name };
                    var resp = await _api.PostAsync("api/admin/roles", req);
                    if (resp.IsSuccessStatusCode)
                    {
                        await LoadRolesAsync();
                        inputDlg.Close();
                        MessageBox.Show($"Role '{name}' created successfully", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        var body = await resp.Content.ReadAsStringAsync();
                        MessageBox.Show($"Failed to create role: {resp.StatusCode}\n{body}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        btnOK.IsEnabled = true;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    btnOK.IsEnabled = true;
                }
            };

            btnCancel.Click += (_, __) => inputDlg.Close();
            inputDlg.ShowDialog();
        }

        private async void RenameRole_Click(object s, RoutedEventArgs e)
        {
            var selected = RolesGrid.SelectedItem as RoleDto;
            if (selected == null)
            {
                MessageBox.Show("Please select a role to rename", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var inputDlg = new Window
            {
                Title = "Rename Role",
                Width = 300,
                Height = 200,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Window.GetWindow(this),
                ResizeMode = ResizeMode.NoResize
            };
            var sp = new StackPanel { Margin = new Thickness(16, 16, 16, 16) };
            sp.Children.Add(new TextBlock { Text = "New Role Name:", Margin = new Thickness(0, 0, 0, 6), FontSize = 12 });
            var nameBox = new TextBox { Padding = new Thickness(8, 6, 8, 6), FontSize = 13, Text = selected.Name };
            sp.Children.Add(nameBox);

            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 20, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
            var btnOK = new Button { Content = "Rename", Padding = new Thickness(14, 8, 14, 8), Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0, 102, 204)), Foreground = System.Windows.Media.Brushes.White, MinWidth = 80, Margin = new Thickness(0, 0, 8, 0) };
            var btnCancel = new Button { Content = "Cancel", Padding = new Thickness(14, 8, 14, 8), MinWidth = 80 };
            btnPanel.Children.Add(btnOK);
            btnPanel.Children.Add(btnCancel);
            sp.Children.Add(btnPanel);
            inputDlg.Content = sp;
            inputDlg.Loaded += (_, __) => { nameBox.Focus(); nameBox.SelectAll(); };

            btnOK.Click += async (_, __) =>
            {
                var name = nameBox.Text?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(name))
                {
                    MessageBox.Show("Role name cannot be empty", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                try
                {
                    btnOK.IsEnabled = false;
                    var req = new { Name = name };
                    var content = new System.Net.Http.StringContent(JsonSerializer.Serialize(req), System.Text.Encoding.UTF8, "application/json");
                    var resp = await _api.PutAsync($"api/admin/roles/{selected.Id}", content);
                    if (resp.IsSuccessStatusCode)
                    {
                        await LoadRolesAsync();
                        inputDlg.Close();
                        MessageBox.Show($"Role renamed to '{name}'", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        var body = await resp.Content.ReadAsStringAsync();
                        MessageBox.Show($"Failed to rename role: {resp.StatusCode}\n{body}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        btnOK.IsEnabled = true;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    btnOK.IsEnabled = true;
                }
            };

            btnCancel.Click += (_, __) => inputDlg.Close();
            inputDlg.ShowDialog();
        }

        private async void SavePermissions_Click(object s, RoutedEventArgs e)
        {
            var selected = RolesGrid.SelectedItem as RoleDto;
            if (selected == null) return;

            var selectedPerms = PermissionsPanel.Children.OfType<CheckBox>()
                .Where(c => c.IsChecked == true)
                .Select(c => c.Tag?.ToString() ?? "")
                .ToList();

            try
            {
                var req = new PermissionsDto { RoleId = selected.Id, Permissions = selectedPerms };
                var content = new System.Net.Http.StringContent(JsonSerializer.Serialize(req), System.Text.Encoding.UTF8, "application/json");
                var resp = await _api.PutAsync($"api/admin/roles/{selected.Id}/permissions", content);
                if (resp.IsSuccessStatusCode)
                    MessageBox.Show("Permissions saved", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Company Info Tab ────────────────────────────────────────────────

        private async Task LoadCompanyInfoAsync()
        {
            try
            {
                var resp = await _api.GetAsync("api/admin/settings");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var settings = JsonSerializer.Deserialize<List<SettingDto>>(json, opts) ?? new();

                    foreach (var s in settings.Where(x => x.Group == "company"))
                    {
                        switch (s.SettingKey)
                        {
                            case "company.name": CompanyNameBox.Text = s.SettingValue; break;
                            case "company.address": CompanyAddressBox.Text = s.SettingValue; break;
                            case "company.phone": CompanyPhoneBox.Text = s.SettingValue; break;
                            case "company.email": CompanyEmailBox.Text = s.SettingValue; break;
                            case "company.website": CompanyWebsiteBox.Text = s.SettingValue; break;
                            case "company.kra_pin": KraPinBox.Text = s.SettingValue; break;
                        }
                    }
                }
            }
            catch { }
        }

        private async void SaveCompany_Click(object s, RoutedEventArgs e)
        {
            try
            {
                var settings = new[]
                {
                    new SettingDto { SettingKey = "company.name", SettingValue = CompanyNameBox.Text, Group = "company" },
                    new SettingDto { SettingKey = "company.address", SettingValue = CompanyAddressBox.Text, Group = "company" },
                    new SettingDto { SettingKey = "company.phone", SettingValue = CompanyPhoneBox.Text, Group = "company" },
                    new SettingDto { SettingKey = "company.email", SettingValue = CompanyEmailBox.Text, Group = "company" },
                    new SettingDto { SettingKey = "company.website", SettingValue = CompanyWebsiteBox.Text, Group = "company" },
                    new SettingDto { SettingKey = "company.kra_pin", SettingValue = KraPinBox.Text, Group = "company" }
                };

                var content = new System.Net.Http.StringContent(JsonSerializer.Serialize(settings), System.Text.Encoding.UTF8, "application/json");
                var resp = await _api.PutAsync("api/admin/settings", content);
                if (resp.IsSuccessStatusCode)
                    CompanyStatus.Text = "✓ Saved successfully";
                else
                    CompanyStatus.Text = "✗ Save failed";
            }
            catch (Exception ex)
            {
                CompanyStatus.Text = $"✗ Error: {ex.Message}";
            }
        }

        // ── Settings Tab ────────────────────────────────────────────────────

        private async Task LoadSettingsAsync()
        {
            try
            {
                var resp = await _api.GetAsync("api/admin/settings");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    _allSettings = JsonSerializer.Deserialize<List<SettingDto>>(json, opts) ?? new();

                    foreach (var s in _allSettings)
                    {
                        switch (s.SettingKey)
                        {
                            case "pos.tax_rate": TaxRateBox.Text = s.SettingValue; break;
                            case "pos.currency": CurrencyBox.Text = s.SettingValue; break;
                            case "pos.receipt_header": ReceiptHeaderBox.Text = s.SettingValue; break;
                            case "pos.receipt_footer": ReceiptFooterBox.Text = s.SettingValue; break;
                            case "inventory.default_reorder_level": ReorderLevelBox.Text = s.SettingValue; break;
                            case "inventory.default_uom": DefaultUomBox.Text = s.SettingValue; break;
                            case "financial.fiscal_year_start": FiscalYearBox.Text = s.SettingValue; break;
                            case "financial.vat_registration_no": VatRegBox.Text = s.SettingValue; break;
                        }
                    }

                    await LoadCompanyInfoAsync();
                }
            }
            catch { }
        }

        private async void SaveSettings_Click(object s, RoutedEventArgs e)
        {
            try
            {
                var settings = new[]
                {
                    new SettingDto { SettingKey = "pos.tax_rate", SettingValue = TaxRateBox.Text, Group = "pos" },
                    new SettingDto { SettingKey = "pos.currency", SettingValue = CurrencyBox.Text, Group = "pos" },
                    new SettingDto { SettingKey = "pos.receipt_header", SettingValue = ReceiptHeaderBox.Text, Group = "pos" },
                    new SettingDto { SettingKey = "pos.receipt_footer", SettingValue = ReceiptFooterBox.Text, Group = "pos" },
                    new SettingDto { SettingKey = "inventory.default_reorder_level", SettingValue = ReorderLevelBox.Text, Group = "inventory" },
                    new SettingDto { SettingKey = "inventory.default_uom", SettingValue = DefaultUomBox.Text, Group = "inventory" },
                    new SettingDto { SettingKey = "financial.fiscal_year_start", SettingValue = FiscalYearBox.Text, Group = "financial" },
                    new SettingDto { SettingKey = "financial.vat_registration_no", SettingValue = VatRegBox.Text, Group = "financial" }
                };

                var content = new System.Net.Http.StringContent(JsonSerializer.Serialize(settings), System.Text.Encoding.UTF8, "application/json");
                var resp = await _api.PutAsync("api/admin/settings", content);
                if (resp.IsSuccessStatusCode)
                    SettingsStatus.Text = "✓ Saved successfully";
                else
                    SettingsStatus.Text = "✗ Save failed";
            }
            catch (Exception ex)
            {
                SettingsStatus.Text = $"✗ Error: {ex.Message}";
            }
        }

        // ── Branches Tab ────────────────────────────────────────────────────

        private async Task LoadBranchesAsync()
        {
            try
            {
                var resp = await _api.GetAsync("api/admin/branches");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    _allBranches = JsonSerializer.Deserialize<List<BranchDto>>(json, opts) ?? new();
                    BranchesGrid.ItemsSource = _allBranches;
                    BranchesStatus.Text = $"Loaded {_allBranches.Count} branches";
                }
            }
            catch (Exception ex)
            {
                BranchesStatus.Text = $"Error: {ex.Message}";
            }
        }

        private async void AddBranch_Click(object s, RoutedEventArgs e)
        {
            var dlg = new Window
            {
                Title = "Add Branch",
                Width = 340,
                Height = 260,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Window.GetWindow(this),
                ResizeMode = ResizeMode.NoResize
            };
            var sp = new StackPanel { Margin = new Thickness(16, 16, 16, 16) };
            sp.Children.Add(new TextBlock { Text = "Branch Code:", Margin = new Thickness(0, 0, 0, 4), FontSize = 12 });
            var codeBox = new TextBox { Padding = new Thickness(8, 6, 8, 6), FontSize = 13, MaxLength = 20 };
            sp.Children.Add(codeBox);
            sp.Children.Add(new TextBlock { Text = "Branch Name:", Margin = new Thickness(0, 16, 0, 4), FontSize = 12 });
            var nameBox = new TextBox { Padding = new Thickness(8, 6, 8, 6), FontSize = 13 };
            sp.Children.Add(nameBox);

            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 20, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
            var btnOK = new Button { Content = "Add Branch", Padding = new Thickness(14, 8, 14, 8), Background = System.Windows.Media.Brushes.Green, Foreground = System.Windows.Media.Brushes.White, MinWidth = 90, Margin = new Thickness(0, 0, 8, 0) };
            var btnCancel = new Button { Content = "Cancel", Padding = new Thickness(14, 8, 14, 8), MinWidth = 80 };
            btnPanel.Children.Add(btnOK);
            btnPanel.Children.Add(btnCancel);
            sp.Children.Add(btnPanel);
            dlg.Content = sp;
            dlg.Loaded += (_, __) => codeBox.Focus();

            btnOK.Click += async (_, __) =>
            {
                var code = codeBox.Text?.Trim() ?? "";
                var name = nameBox.Text?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                {
                    MessageBox.Show("Branch code and name are required", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                try
                {
                    btnOK.IsEnabled = false;
                    var req = new { Code = code, Name = name };
                    var resp = await _api.PostAsync("api/admin/branches", req);
                    if (resp.IsSuccessStatusCode)
                    {
                        await LoadBranchesAsync();
                        dlg.Close();
                        MessageBox.Show($"Branch '{name}' added successfully", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        var body = await resp.Content.ReadAsStringAsync();
                        MessageBox.Show($"Failed to add branch: {resp.StatusCode}\n{body}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        btnOK.IsEnabled = true;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    btnOK.IsEnabled = true;
                }
            };

            btnCancel.Click += (_, __) => dlg.Close();
            dlg.ShowDialog();
        }

        private async void EditBranch_Click(object s, RoutedEventArgs e)
        {
            var selected = BranchesGrid.SelectedItem as BranchDto;
            if (selected == null)
            {
                MessageBox.Show("Please select a branch to edit", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dlg = new Window
            {
                Title = "Edit Branch",
                Width = 340,
                Height = 260,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Window.GetWindow(this),
                ResizeMode = ResizeMode.NoResize
            };
            var sp = new StackPanel { Margin = new Thickness(16, 16, 16, 16) };
            sp.Children.Add(new TextBlock { Text = "Branch Code (read-only):", Margin = new Thickness(0, 0, 0, 4), FontSize = 12 });
            var codeBox = new TextBox { Padding = new Thickness(8, 6, 8, 6), FontSize = 13, Text = selected.Code, IsReadOnly = true, Background = System.Windows.Media.Brushes.WhiteSmoke, Foreground = System.Windows.Media.Brushes.Gray };
            sp.Children.Add(codeBox);
            sp.Children.Add(new TextBlock { Text = "Branch Name:", Margin = new Thickness(0, 16, 0, 4), FontSize = 12 });
            var nameBox = new TextBox { Padding = new Thickness(8, 6, 8, 6), FontSize = 13, Text = selected.Name };
            sp.Children.Add(nameBox);

            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 20, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
            var btnOK = new Button { Content = "Save Changes", Padding = new Thickness(14, 8, 14, 8), Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0, 102, 204)), Foreground = System.Windows.Media.Brushes.White, MinWidth = 100, Margin = new Thickness(0, 0, 8, 0) };
            var btnCancel = new Button { Content = "Cancel", Padding = new Thickness(14, 8, 14, 8), MinWidth = 80 };
            btnPanel.Children.Add(btnOK);
            btnPanel.Children.Add(btnCancel);
            sp.Children.Add(btnPanel);
            dlg.Content = sp;
            dlg.Loaded += (_, __) => { nameBox.Focus(); nameBox.SelectAll(); };

            btnOK.Click += async (_, __) =>
            {
                var name = nameBox.Text?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(name))
                {
                    MessageBox.Show("Branch name is required", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                try
                {
                    btnOK.IsEnabled = false;
                    var req = new { Name = name };
                    var content = new System.Net.Http.StringContent(JsonSerializer.Serialize(req), System.Text.Encoding.UTF8, "application/json");
                    var resp = await _api.PutAsync($"api/admin/branches/{selected.Id}", content);
                    if (resp.IsSuccessStatusCode)
                    {
                        await LoadBranchesAsync();
                        dlg.Close();
                        MessageBox.Show($"Branch updated successfully", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        var body = await resp.Content.ReadAsStringAsync();
                        MessageBox.Show($"Failed to update branch: {resp.StatusCode}\n{body}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        btnOK.IsEnabled = true;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    btnOK.IsEnabled = true;
                }
            };

            btnCancel.Click += (_, __) => dlg.Close();
            dlg.ShowDialog();
        }

        // ── Audit Log Tab ────────────────────────────────────────────────────

        private async Task LoadAuditLogAsync()
        {
            try
            {
                var resp = await _api.GetAsync("api/admin/audit-log");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var logs = JsonSerializer.Deserialize<List<AuditDto>>(json, opts) ?? new();
                    AuditGrid.ItemsSource = logs;
                }
            }
            catch { }
        }

        private async void RefreshAudit_Click(object s, RoutedEventArgs e) =>
            await LoadAuditLogAsync();

        // ── System Tools Tab ────────────────────────────────────────────────

        private async void TestApi_Click(object s, RoutedEventArgs e)
        {
            try
            {
                var resp = await _api.GetAsync("health");
                if (resp.IsSuccessStatusCode)
                    ToolsOutput.Text = "✓ API Connection: OK";
                else
                    ToolsOutput.Text = $"✗ API returned {(int)resp.StatusCode}";
            }
            catch (Exception ex)
            {
                ToolsOutput.Text = $"✗ Cannot reach API:\n{ex.Message}";
            }
        }

        private async void ViewVersion_Click(object s, RoutedEventArgs e)
        {
            try
            {
                var resp = await _api.GetAsync("version");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    ToolsOutput.Text = $"API Version:\n{json}";
                }
            }
            catch (Exception ex)
            {
                ToolsOutput.Text = $"Error: {ex.Message}";
            }
        }

        private async void PingDb_Click(object s, RoutedEventArgs e)
        {
            try
            {
                var resp = await _api.GetAsync("db/ping");
                if (resp.IsSuccessStatusCode)
                    ToolsOutput.Text = "✓ Database Ping: OK";
                else
                    ToolsOutput.Text = $"✗ Database returned {(int)resp.StatusCode}";
            }
            catch (Exception ex)
            {
                ToolsOutput.Text = $"✗ Database Error:\n{ex.Message}";
            }
        }

        // ── Backup & Restore Handlers ────────────────────────────────────────
        private async void BackupFull_Click(object sender, RoutedEventArgs e) => await PerformBackup("full", "Full Database Backup");
        private async void BackupInventory_Click(object sender, RoutedEventArgs e) => await PerformBackup("inventory", "Inventory Data Backup");
        private async void BackupSales_Click(object sender, RoutedEventArgs e) => await PerformBackup("sales", "Sales & Customers Backup");
        private async void BackupFinancial_Click(object sender, RoutedEventArgs e) => await PerformBackup("financial", "Financial Data Backup");
        private async void BackupConfig_Click(object sender, RoutedEventArgs e) => await PerformBackup("config", "Configuration Backup");

        private async Task PerformBackup(string backupType, string displayName)
        {
            try
            {
                BackupStatus.Text = $"Creating {displayName}...";

                // Call backend backup endpoint
                var request = new { backupType = backupType, timestamp = DateTime.Now };
                var json = JsonSerializer.Serialize(request);
                var resp = await _api.PostAsync("/api/admin/backup", json);

                if (resp.IsSuccessStatusCode)
                {
                    var respJson = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var result = JsonSerializer.Deserialize<dynamic>(respJson, opts);

                    BackupStatus.Text = $"✓ {displayName} completed successfully";
                    await LoadBackupHistoryAsync();
                }
                else
                {
                    BackupStatus.Text = $"✗ Backup failed: {resp.StatusCode}";
                }
            }
            catch (Exception ex)
            {
                BackupStatus.Text = $"✗ Error: {ex.Message}";
            }
        }

        private void BrowseBackupPath_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFolderDialog();
            if (dialog.ShowDialog() == true)
            {
                BackupPathBox.Text = dialog.FolderName;
            }
        }

        private async void SaveBackupSettings_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                BackupStatus.Text = "Saving backup settings...";

                var settings = new
                {
                    backupPath = BackupPathBox.Text,
                    autoBackupSchedule = (BackupScheduleCombo.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "None",
                    retentionDays = int.TryParse(BackupRetentionBox.Text, out var days) ? days : 30
                };

                var json = JsonSerializer.Serialize(settings);
                var resp = await _api.PostAsync("/api/admin/backup-settings", json);

                if (resp.IsSuccessStatusCode)
                {
                    BackupStatus.Text = "✓ Backup settings saved successfully";
                }
                else
                {
                    BackupStatus.Text = $"✗ Failed to save settings: {resp.StatusCode}";
                }
            }
            catch (Exception ex)
            {
                BackupStatus.Text = $"✗ Error: {ex.Message}";
            }
        }

        private async Task LoadBackupHistoryAsync()
        {
            try
            {
                var resp = await _api.GetAsync("/api/admin/backups");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var backups = JsonSerializer.Deserialize<List<BackupDto>>(json, opts) ?? new();
                    BackupsGrid.ItemsSource = backups.OrderByDescending(b => b.CreatedAt).ToList();
                }
            }
            catch (Exception ex)
            {
                BackupStatus.Text = $"Error loading backup history: {ex.Message}";
            }
        }

        private async void RestoreBackup_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var backup = (sender as Button)?.DataContext as BackupDto;
                if (backup == null) return;

                var result = MessageBox.Show(
                    $"Restore from backup '{backup.Filename}'?\n\nThis will overwrite current data.",
                    "Confirm Restore",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes) return;

                BackupStatus.Text = $"Restoring from {backup.Filename}...";

                var request = new { backupFilename = backup.Filename };
                var json = JsonSerializer.Serialize(request);
                var resp = await _api.PostAsync("/api/admin/restore", json);

                if (resp.IsSuccessStatusCode)
                {
                    BackupStatus.Text = $"✓ Restore completed successfully";
                    await LoadBackupHistoryAsync();
                }
                else
                {
                    BackupStatus.Text = $"✗ Restore failed: {resp.StatusCode}";
                }
            }
            catch (Exception ex)
            {
                BackupStatus.Text = $"✗ Error: {ex.Message}";
            }
        }

        private async void DeleteBackup_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var backup = (sender as Button)?.DataContext as BackupDto;
                if (backup == null) return;

                var result = MessageBox.Show(
                    $"Delete backup '{backup.Filename}'?\n\nThis cannot be undone.",
                    "Confirm Delete",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes) return;

                var request = new { backupFilename = backup.Filename };
                var json = JsonSerializer.Serialize(request);
                var resp = await _api.DeleteAsync($"/api/admin/backup/{Uri.EscapeDataString(backup.Filename)}");

                if (resp.IsSuccessStatusCode)
                {
                    BackupStatus.Text = $"✓ Backup deleted";
                    await LoadBackupHistoryAsync();
                }
                else
                {
                    BackupStatus.Text = $"✗ Delete failed: {resp.StatusCode}";
                }
            }
            catch (Exception ex)
            {
                BackupStatus.Text = $"✗ Error: {ex.Message}";
            }
        }
    }

    // ── DTOs ─────────────────────────────────────────────────────────────────

    public class UserDto
    {
        public string Id { get; set; } = "";
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";
        public string Role { get; set; } = "";
        public string Status { get; set; } = "";
    }

    public class RoleDto
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
    }

    public class PermissionsDto
    {
        public string RoleId { get; set; } = "";
        public List<string> Permissions { get; set; } = new();
    }

    public class SettingDto
    {
        public string SettingKey { get; set; } = "";
        public string SettingValue { get; set; } = "";
        public string Group { get; set; } = "";
    }

    public class BranchDto
    {
        public string Id { get; set; } = "";
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public string Status { get; set; } = "";
    }

    public class AuditDto
    {
        public DateTime Timestamp { get; set; }
        public string User { get; set; } = "";
        public string Action { get; set; } = "";
        public string Entity { get; set; } = "";
        public string Details { get; set; } = "";
    }

    public class BackupDto
    {
        public string Filename { get; set; } = "";
        public string BackupType { get; set; } = "";
        public string Size { get; set; } = "";
        public DateTime CreatedAt { get; set; }
    }
}
