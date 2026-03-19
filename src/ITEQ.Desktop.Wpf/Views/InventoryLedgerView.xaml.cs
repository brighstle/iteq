using ITEQ.Client.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class InventoryLedgerView : UserControl
    {
        private readonly ApiClient _api;
        private List<ProductItem> _products = new();
        private List<LedgerEntryDto> _allEntries = new();

        public InventoryLedgerView()
        {
            InitializeComponent();
            _api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (token != null) _api.SetToken(token);
            ToDateBox.Text = DateTime.Now.ToString("yyyy-MM-dd");
            Loaded += async (_, _) => await LoadAsync();
        }

        private async Task LoadAsync()
        {
            StatusText.Text = "Loading...";
            try
            {
                // Load products
                var prodResp = await _api.GetAsync("/api/inventory/products");
                if (prodResp.IsSuccessStatusCode)
                {
                    var json = await prodResp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    _products = JsonSerializer.Deserialize<List<ProductItem>>(json, opts) ?? new();
                    ProductCombo.ItemsSource = new List<string> { "All" }.Concat(_products.Select(p => p.Sku)).ToList();
                    ProductCombo.SelectedIndex = 0;
                }

                // Load ledger
                var ledgerResp = await _api.GetAsync("/api/inventory/ledger");
                if (ledgerResp.IsSuccessStatusCode)
                {
                    var json = await ledgerResp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    _allEntries = JsonSerializer.Deserialize<List<LedgerEntryDto>>(json, opts) ?? new();
                    LedgerGrid.ItemsSource = _allEntries.OrderByDescending(e => e.Date).ToList();
                }

                StatusText.Text = $"{_products.Count} products, {_allEntries.Count} ledger entries loaded";
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Error: {ex.Message}";
            }
        }

        private void Filter_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var selectedSku = ProductCombo.SelectedItem as string;
                var filtered = _allEntries;

                if (!string.IsNullOrEmpty(selectedSku) && selectedSku != "All")
                {
                    var product = _products.FirstOrDefault(p => p.Sku == selectedSku);
                    if (product != null)
                        filtered = filtered.Where(f => f.ProductId == product.Id).ToList();
                }

                if (DateTime.TryParse(FromDateBox.Text, out var fromDate))
                    filtered = filtered.Where(f => f.Date >= fromDate).ToList();

                if (DateTime.TryParse(ToDateBox.Text, out var toDate))
                    filtered = filtered.Where(f => f.Date <= toDate.AddDays(1)).ToList();

                LedgerGrid.ItemsSource = filtered.OrderByDescending(e => e.Date).ToList();
                StatusText.Text = $"Showing {filtered.Count} ledger entries";
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Filter error: {ex.Message}";
            }
        }

        private void Export_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dlg = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "CSV files (*.csv)|*.csv",
                    FileName = $"stock_ledger_{DateTime.Now:yyyyMMdd_HHmm}.csv"
                };
                if (dlg.ShowDialog() != true) return;

                var entries = LedgerGrid.ItemsSource as List<LedgerEntryDto>;
                var sb = new StringBuilder();
                sb.AppendLine("Date,Product ID,Warehouse ID,Qty In,Qty Out,Balance");
                foreach (var entry in entries ?? new())
                    sb.AppendLine($"{entry.Date:yyyy-MM-dd HH:mm},{entry.ProductId},{entry.WarehouseId},{entry.QtyIn:F0},{entry.QtyOut:F0},{entry.Balance:F0}");

                System.IO.File.WriteAllText(dlg.FileName, sb.ToString());
                StatusText.Text = $"✓ Exported to {System.IO.Path.GetFileName(dlg.FileName)}";
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Export error: {ex.Message}";
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => _ = LoadAsync();

        private class ProductItem
        {
            public Guid Id { get; set; }
            public string Sku { get; set; } = "";
            public string Name { get; set; } = "";
        }

        private class LedgerEntryDto
        {
            public Guid Id { get; set; }
            public Guid ProductId { get; set; }
            public Guid WarehouseId { get; set; }
            public DateTime Date { get; set; }
            public decimal QtyIn { get; set; }
            public decimal QtyOut { get; set; }
            public decimal Balance { get; set; }
        }
    }
}
