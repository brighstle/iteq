using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ITEQ.Client.Common;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class VendorsView : UserControl
    {
        private readonly ApiClient _api;
        private List<VendorRow> _rows = new();

        public VendorsView()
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
                var resp = await _api.GetAsync("/api/vendors");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    _rows = JsonSerializer.Deserialize<List<VendorRow>>(json, opts) ?? new();
                    VendorsGrid.ItemsSource = _rows;
                    FooterText.Text = $"{_rows.Count} vendor(s) loaded.";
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
        {
            var dlg = new VendorDialog(_api);
            if (dlg.ShowDialog() == true)
                _ = LoadAsync();
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            var selected = VendorsGrid.SelectedItem as VendorRow;
            if (selected == null)
            {
                MessageBox.Show("Select a vendor to edit.", "Edit", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var dlg = new VendorDialog(_api) { EditId = Guid.Parse(selected.Id) };
            dlg.NameBox.Text = selected.Name;
            dlg.CodeBox.Text = selected.Code;
            dlg.PhoneBox.Text = selected.Phone;
            dlg.EmailBox.Text = selected.Email;
            dlg.LocationBox.Text = selected.Location;
            if (dlg.ShowDialog() == true)
                _ = LoadAsync();
        }

        private async void Delete_Click(object sender, RoutedEventArgs e)
        {
            var selected = VendorsGrid.SelectedItem as VendorRow;
            if (selected == null)
            {
                MessageBox.Show("Select a vendor to delete.", "Delete", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var result = MessageBox.Show($"Delete '{selected.Name}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;
            try
            {
                var resp = await _api.DeleteAsync($"/api/vendors/{selected.Id}");
                if (resp.IsSuccessStatusCode)
                    await LoadAsync();
                else
                    FooterText.Text = $"Delete failed: {(int)resp.StatusCode}";
            }
            catch (Exception ex)
            {
                FooterText.Text = $"Delete error: {ex.Message}";
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => _ = LoadAsync();

        private class VendorRow
        {
            public string Id { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string Code { get; set; } = string.Empty;
            public string Phone { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string Location { get; set; } = string.Empty;
            public decimal Balance { get; set; }
        }
    }
}
