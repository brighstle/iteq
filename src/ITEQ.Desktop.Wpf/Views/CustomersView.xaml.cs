using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ITEQ.Client.Common;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class CustomersView : UserControl
    {
        private readonly ApiClient _api;
        private List<CustomerRow> _rows = new();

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
            StatusText.Text = "Loading...";
            try
            {
                var resp = await _api.GetAsync("api/customers");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    _rows = JsonSerializer.Deserialize<List<CustomerRow>>(json, opts) ?? new();
                    CustomersGrid.ItemsSource = _rows;
                    FooterText.Text = $"{_rows.Count} customer(s) loaded.";
                }
                else
                {
                    FooterText.Text = $"Server returned {(int)resp.StatusCode}.";
                }
            }
            catch (Exception ex)
            {
                FooterText.Text = $"Load error: {ex.Message}";
            }
            StatusText.Text = string.Empty;
        }

        private void Add_Click(object sender, RoutedEventArgs e)
            => MessageBox.Show("Add Customer — coming soon.", "Customers", MessageBoxButton.OK, MessageBoxImage.Information);

        private void Edit_Click(object sender, RoutedEventArgs e)
            => MessageBox.Show("Edit Customer — coming soon.", "Customers", MessageBoxButton.OK, MessageBoxImage.Information);

        private void Delete_Click(object sender, RoutedEventArgs e)
            => MessageBox.Show("Delete Customer — coming soon.", "Customers", MessageBoxButton.OK, MessageBoxImage.Information);

        private void Refresh_Click(object sender, RoutedEventArgs e) => _ = LoadAsync();

        private class CustomerRow
        {
            public long Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Phone { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string Address { get; set; } = string.Empty;
            public decimal Balance { get; set; }
        }
    }
}
