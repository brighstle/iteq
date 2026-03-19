using ITEQ.Client.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class ReceiveItemsView : UserControl
    {
        private readonly ApiClient _api;
        private List<ProductItemReceive> _products = new();
        private List<SupplierItem> _suppliers = new();

        public ReceiveItemsView()
        {
            InitializeComponent();
            _api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (token != null) _api.SetToken(token);
            DateBox.Text = DateTime.Now.ToString("yyyy-MM-dd");
            Loaded += async (_, _) => await LoadAsync();
        }

        private async Task LoadAsync()
        {
            StatusText.Text = "Loading suppliers and products...";
            try
            {
                // Load suppliers
                var supplierResp = await _api.GetAsync("/api/vendors");
                if (supplierResp.IsSuccessStatusCode)
                {
                    var json = await supplierResp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    _suppliers = JsonSerializer.Deserialize<List<SupplierItem>>(json, opts) ?? new();
                    SupplierCombo.ItemsSource = _suppliers;
                    SupplierCombo.DisplayMemberPath = "Name";
                    SupplierCombo.SelectedValuePath = "Id";
                }

                // Load products
                var prodResp = await _api.GetAsync("/api/inventory/products");
                if (prodResp.IsSuccessStatusCode)
                {
                    var json = await prodResp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    _products = JsonSerializer.Deserialize<List<ProductItemReceive>>(json, opts) ?? new();
                    ProductsGrid.ItemsSource = _products;
                    StatusText.Text = $"✓ {_suppliers.Count} suppliers, {_products.Count} products loaded";
                }
                else
                {
                    StatusText.Text = $"Failed to load products: {prodResp.StatusCode}";
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Error: {ex.Message}";
            }
        }

        private async void SaveAll_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Validate supplier
                if (SupplierCombo.SelectedItem == null)
                {
                    MessageBox.Show("Select a supplier", "Receive Items", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Get items with qty > 0
                var itemsToReceive = _products.Where(p => p.QtyToReceive > 0).ToList();
                if (itemsToReceive.Count == 0)
                {
                    MessageBox.Show("Enter quantities to receive for at least one product", "Receive Items", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var supplier = SupplierCombo.SelectedItem as SupplierItem;
                var reference = RefBox.Text;
                if (string.IsNullOrWhiteSpace(reference))
                {
                    MessageBox.Show("Enter a reference (GRN/PO#)", "Receive Items", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                StatusText.Text = "Saving...";
                int successCount = 0;

                foreach (var item in itemsToReceive)
                {
                    var request = new
                    {
                        productId = item.Id,
                        quantity = item.QtyToReceive,
                        cost = item.CostPrice,
                        reference = $"{reference}-{item.Sku}"
                    };

                    var json = JsonSerializer.Serialize(request);
                    var resp = await _api.PostAsync("/api/inventory/stockin", json);
                    if (resp.IsSuccessStatusCode)
                    {
                        successCount++;
                    }
                }

                if (successCount > 0)
                {
                    StatusText.Text = $"✓ {successCount} items received from {supplier?.Name ?? "Unknown"}";

                    // Clear grid and reset form
                    foreach (var p in _products)
                        p.QtyToReceive = 0;
                    ProductsGrid.ItemsSource = null;
                    ProductsGrid.ItemsSource = _products;
                    RefBox.Text = "";
                    SupplierCombo.SelectedIndex = -1;
                }
                else
                {
                    StatusText.Text = "Failed to receive items";
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Error: {ex.Message}";
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => _ = LoadAsync();

        private class ProductItemReceive : INotifyPropertyChanged
        {
            public Guid Id { get; set; }
            public string Sku { get; set; } = "";
            public string Name { get; set; } = "";
            public string Category { get; set; } = "";
            public decimal CostPrice { get; set; }
            public decimal SellPrice { get; set; }
            public int QtyOnHand { get; set; }

            private int _qtyToReceive = 0;
            public int QtyToReceive
            {
                get => _qtyToReceive;
                set
                {
                    if (_qtyToReceive != value)
                    {
                        _qtyToReceive = value;
                        OnPropertyChanged(nameof(QtyToReceive));
                        OnPropertyChanged(nameof(TotalReceiveValue));
                    }
                }
            }

            public decimal TotalReceiveValue => QtyToReceive * CostPrice;

            public event PropertyChangedEventHandler? PropertyChanged;
            private void OnPropertyChanged(string propName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
        }

        private class SupplierItem
        {
            public Guid Id { get; set; }
            public string Name { get; set; } = "";
            public string Code { get; set; } = "";
        }
    }
}
