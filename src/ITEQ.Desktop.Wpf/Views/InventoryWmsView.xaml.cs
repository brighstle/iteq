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
    public partial class InventoryWmsView : UserControl
    {
        private readonly ApiClient _api;
        private List<ItemRow> _rows = new();

        public InventoryWmsView()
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
                var resp = await _api.GetAsync("/api/inventory/products");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    _rows = JsonSerializer.Deserialize<List<ItemRow>>(json, opts) ?? new();
                    ItemsGrid.ItemsSource = _rows;
                    FooterText.Text = $"{_rows.Count} item(s) loaded.";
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
            var dlg = new ItemDialog(_api);
            if (dlg.ShowDialog() == true)
                _ = LoadAsync();
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            var selected = ItemsGrid.SelectedItem as ItemRow;
            if (selected == null)
            {
                MessageBox.Show("Select an item to edit.", "Edit", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var dlg = new ItemDialog(_api) { EditId = Guid.Parse(selected.Id) };
            dlg.SkuBox.Text = selected.Sku;
            dlg.NameBox.Text = selected.Name;
            dlg.CategoryBox.Text = selected.Category;
            dlg.CostPriceBox.Text = selected.CostPrice.ToString("F2");
            dlg.SellPriceBox.Text = selected.SellPrice.ToString("F2");
            dlg.QtyBox.Text = selected.QtyOnHand.ToString("F0");
            dlg.BarcodeBox.Text = selected.Barcode ?? "";
            if (dlg.ShowDialog() == true)
                _ = LoadAsync();
        }

        private async void Delete_Click(object sender, RoutedEventArgs e)
        {
            var selected = ItemsGrid.SelectedItem as ItemRow;
            if (selected == null)
            {
                MessageBox.Show("Select an item to delete.", "Delete", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var result = MessageBox.Show($"Delete '{selected.Name}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;
            try
            {
                var resp = await _api.DeleteAsync($"/api/inventory/products/{selected.Id}");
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

        private void ScanSearch_KeyDown(object sender, KeyEventArgs e)
        {
            var term = ScanSearchBox.Text.Trim();
            if (string.IsNullOrEmpty(term))
            {
                ItemsGrid.ItemsSource = _rows;
                FooterText.Text = $"{_rows.Count} item(s) loaded.";
                return;
            }
            var filtered = _rows.Where(r =>
                (!string.IsNullOrEmpty(r.Barcode) && r.Barcode.Equals(term, StringComparison.OrdinalIgnoreCase)) ||
                r.Sku.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.Name.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
            ItemsGrid.ItemsSource = filtered;
            FooterText.Text = filtered.Count == 0
                ? $"No items match '{term}'."
                : $"{filtered.Count} item(s) found.";
            if (filtered.Count == 1)
                ItemsGrid.SelectedIndex = 0;
        }

        private class ItemRow
        {
            public string Id { get; set; } = string.Empty;
            public string Sku { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public string? Barcode { get; set; }
            public decimal QtyOnHand { get; set; }
            public decimal CostPrice { get; set; }
            public decimal SellPrice { get; set; }
        }
    }
}
