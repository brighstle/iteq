using ITEQ.Client.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class StockTransfersView : UserControl
    {
        private readonly ApiClient _api;
        private List<ProductItem> _products = new();
        private List<WarehouseItem> _warehouses = new();
        private List<TransferDto> _transfers = new();

        public StockTransfersView()
        {
            InitializeComponent();
            _api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (token != null) _api.SetToken(token);
            Loaded += async (_, _) => await LoadAsync();
            ProductCombo.SelectionChanged += ProductCombo_SelectionChanged;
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
                    ProductCombo.ItemsSource = _products.Select(p => p.Sku).ToList();
                }

                // Load transfers
                var transResp = await _api.GetAsync("/api/inventory/transfers");
                if (transResp.IsSuccessStatusCode)
                {
                    var json = await transResp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    _transfers = JsonSerializer.Deserialize<List<TransferDto>>(json, opts) ?? new();
                    TransferGrid.ItemsSource = _transfers;
                }

                StatusText.Text = $"{_products.Count} products, {_transfers.Count} transfers loaded";
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Error: {ex.Message}";
            }
        }

        private void ProductCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ProductCombo.SelectedItem is string sku)
            {
                var product = _products.FirstOrDefault(p => p.Sku == sku);
                if (product != null)
                {
                    AvailableBox.Text = product.QtyOnHand.ToString("F0");
                }
            }
        }

        private async void Transfer_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!int.TryParse(QtyBox.Text, out var qty) || qty <= 0)
                {
                    MessageBox.Show("Enter valid quantity", "Stock Transfer", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var selectedSku = ProductCombo.SelectedItem as string;
                var product = _products.FirstOrDefault(p => p.Sku == selectedSku);
                if (product == null)
                {
                    MessageBox.Show("Select a valid product", "Stock Transfer", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var fromWarehouse = FromWarehouseCombo.SelectedItem as string;
                var toWarehouse = ToWarehouseCombo.SelectedItem as string;

                if (string.IsNullOrEmpty(fromWarehouse) || string.IsNullOrEmpty(toWarehouse))
                {
                    MessageBox.Show("Select both source and destination warehouses", "Stock Transfer", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (fromWarehouse == toWarehouse)
                {
                    MessageBox.Show("Source and destination warehouses must be different", "Stock Transfer", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var request = new
                {
                    productId = product.Id,
                    fromWarehouseId = Guid.NewGuid(),
                    toWarehouseId = Guid.NewGuid(),
                    quantity = qty,
                    reference = RefBox.Text,
                    requestedBy = "Admin"
                };

                var json = JsonSerializer.Serialize(request);
                var resp = await _api.PostAsync("/api/inventory/transfers", json);
                if (resp.IsSuccessStatusCode)
                {
                    StatusText.Text = $"✓ Transfer created: {product.Name} x{qty} from {fromWarehouse} to {toWarehouse}";
                    QtyBox.Text = "0";
                    RefBox.Text = "";
                    ProductCombo.SelectedIndex = -1;
                    await LoadAsync();
                }
                else
                {
                    StatusText.Text = $"Failed to create transfer: {resp.StatusCode}";
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Error: {ex.Message}";
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => _ = LoadAsync();

        private class ProductItem
        {
            public Guid Id { get; set; }
            public string Sku { get; set; } = "";
            public string Name { get; set; } = "";
            public int QtyOnHand { get; set; }
        }

        private class WarehouseItem
        {
            public Guid Id { get; set; }
            public string Name { get; set; } = "";
        }

        private class TransferDto
        {
            public Guid Id { get; set; }
            public string TransferNo { get; set; } = "";
            public string FromWarehouse { get; set; } = "";
            public string ToWarehouse { get; set; } = "";
            public string ItemSku { get; set; } = "";
            public string ItemName { get; set; } = "";
            public decimal Qty { get; set; }
            public string Status { get; set; } = "";
            public string RequestedBy { get; set; } = "";
            public DateTime Date { get; set; }
        }
    }
}
