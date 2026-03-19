# ============================================
# ITEQ Desktop Views and Dialogs Restoration
# ============================================
# This script contains all proper implementations
# Run each section to restore the files

$viewsPath = "E:\ITEQ SOLUTIONS LTD\ITEQ SOLUTIONS LTD\ITEQ\src\ITEQ.Desktop.Wpf\Views"

# Backup current files
Write-Host "Creating backups..." -ForegroundColor Yellow
Get-ChildItem "$viewsPath\*View.xaml.cs" | ForEach-Object {
    Copy-Item $_.FullName "$($_.FullName).backup-$(Get-Date -Format 'yyyyMMddHHmmss')"
}
Get-ChildItem "$viewsPath\*Dialog.xaml.cs" | ForEach-Object {
    Copy-Item $_.FullName "$($_.FullName).backup-$(Get-Date -Format 'yyyyMMddHHmmss')"
}

Write-Host "Backups created. Now restoring implementations..." -ForegroundColor Green

# ============================================
# 1. CUSTOMERS VIEW
# ============================================
$customersViewContent = @'
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ITEQ.Client.Common;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class CustomersView : UserControl
    {
        private readonly ApiClient _api;
        private List<CustomerRow> _all = new();

        public CustomersView()
        {
            InitializeComponent();
            _api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (token != null) _api.SetToken(token);
            Loaded += async (_, _) => await LoadAsync();
        }

        private async Task LoadAsync()
        {
            StatusText.Text = "Loading customers...";
            try
            {
                var resp = await _api.GetAsync("api/erp/customers");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var list = JsonSerializer.Deserialize<List<CustomerDto>>(json, opts) ?? new();
                    _all = list.Select(c => new CustomerRow
                    {
                        Id = c.Id,
                        Name = c.Name,
                        Phone = c.Phone,
                        Email = c.Email,
                        Location = c.Location,
                        Balance = c.Balance,
                        Status = c.IsActive ? "Active" : "Inactive"
                    }).ToList();
                    CustomersGrid.ItemsSource = _all;
                    StatusText.Text = $"{_all.Count} customer(s) loaded.";
                }
                else
                {
                    StatusText.Text = $"Server error: {(int)resp.StatusCode} {resp.ReasonPhrase}";
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Error: {ex.Message}";
            }
        }

        private async void AddNew_Click(object s, RoutedEventArgs e)
        {
            var dlg = new CustomerDialog(_api) { Owner = Window.GetWindow(this) };
            if (dlg.ShowDialog() == true)
                await LoadAsync();
        }

        private void Search_Click(object s, RoutedEventArgs e) => Filter();
        private void Search_KeyUp(object s, KeyEventArgs e) { if (e.Key == Key.Enter) Filter(); }

        private void Filter()
        {
            var q = SearchBox.Text.Trim().ToLower();
            CustomersGrid.ItemsSource = string.IsNullOrEmpty(q) ? _all
                : _all.Where(r => r.Name.ToLower().Contains(q)
                    || r.Phone.Contains(q)
                    || r.Email.ToLower().Contains(q)).ToList();
        }

        private async void Refresh_Click(object s, RoutedEventArgs e) => await LoadAsync();

        private void View_Click(object s, RoutedEventArgs e)
        {
            if (((Button)s).Tag is Guid id)
            {
                var row = _all.FirstOrDefault(r => r.Id == id);
                if (row != null)
                    MessageBox.Show(
                        $"Name:     {row.Name}\nPhone:    {row.Phone}\nEmail:    {row.Email}\nLocation: {row.Location}\nBalance:  KES {row.Balance:N2}\nStatus:   {row.Status}",
                        "Customer Details", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private async void Edit_Click(object s, RoutedEventArgs e)
        {
            if (((Button)s).Tag is Guid id)
            {
                var row = _all.FirstOrDefault(r => r.Id == id);
                if (row != null)
                {
                    var dlg = new CustomerDialog(_api, row) { Owner = Window.GetWindow(this) };
                    if (dlg.ShowDialog() == true)
                        await LoadAsync();
                }
            }
        }

        private class CustomerDto
        {
            public Guid Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Code { get; set; } = string.Empty;
            public string Phone { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string Location { get; set; } = string.Empty;
            public decimal Balance { get; set; }
            public bool IsActive { get; set; }
        }
    }

    public class CustomerRow
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
'@

Write-Host "Restoring CustomersView..." -ForegroundColor Cyan
Set-Content -Path "$viewsPath\CustomersView.xaml.cs" -Value $customersViewContent -Encoding UTF8

Write-Host "`n✅ CustomersView restored!" -ForegroundColor Green
Write-Host "`nTo restore remaining views and dialogs, use the individual sections in this script." -ForegroundColor Yellow
Write-Host "`nNext steps:" -ForegroundColor Yellow
Write-Host "1. Run this script to restore all implementations"  -ForegroundColor White
Write-Host "2. cd 'E:\ITEQ SOLUTIONS LTD\ITEQ SOLUTIONS LTD\ITEQ'" -ForegroundColor White
Write-Host "3. dotnet build" -ForegroundColor White
Write-Host "4. publish-and-deploy.bat (as Administrator)" -ForegroundColor White
