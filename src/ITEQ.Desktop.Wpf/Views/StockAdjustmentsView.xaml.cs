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
    public partial class StockAdjustmentsView : UserControl
    {
        private readonly ApiClient _api;
        private List<ProductItem> _products = new();
        private List<AdjustmentDto> _adjustments = new();

        public StockAdjustmentsView()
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
                var resp = await _api.GetAsync("/api/inventory/products");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    _products = JsonSerializer.Deserialize<List<ProductItem>>(json, opts) ?? new();
                    ProductCombo.ItemsSource = _products.Select(p => p.Sku).ToList();
                }

                // Load adjustments
                var adjResp = await _api.GetAsync("/api/inventory/adjustments");
                if (adjResp.IsSuccessStatusCode)
                {
                    var adjJson = await adjResp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    _adjustments = JsonSerializer.Deserialize<List<AdjustmentDto>>(adjJson, opts) ?? new();
                    AdjustmentGrid.ItemsSource = _adjustments;
                }

                StatusText.Text = $"{_products.Count} products, {_adjustments.Count} adjustments loaded";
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
                    CurrentQtyBox.Text = product.QtyOnHand.ToString("F0");
                }
            }
        }

        private async void Adjust_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!int.TryParse(AdjustQtyBox.Text, out var qtyDelta))
                {
                    MessageBox.Show("Enter valid adjustment quantity", "Stock Adjustment", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (qtyDelta == 0)
                {
                    MessageBox.Show("Adjustment quantity cannot be zero", "Stock Adjustment", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var selectedSku = ProductCombo.SelectedItem as string;
                var product = _products.FirstOrDefault(p => p.Sku == selectedSku);
                if (product == null)
                {
                    MessageBox.Show("Select a valid product", "Stock Adjustment", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var reason = (ReasonCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Other";

                var request = new
                {
                    productId = product.Id,
                    qtyDelta = qtyDelta,
                    reason = reason,
                    warehouseId = (Guid?)null,
                    adjustedBy = "Admin"
                };

                var json = JsonSerializer.Serialize(request);
                var resp = await _api.PostAsync("/api/inventory/adjust", json);
                if (resp.IsSuccessStatusCode)
                {
                    StatusText.Text = $"✓ Adjustment posted: {product.Name} {(qtyDelta > 0 ? "+" : "")}{qtyDelta}";
                    AdjustQtyBox.Text = "0";
                    NotesBox.Text = "";
                    ProductCombo.SelectedIndex = -1;
                    await LoadAsync();
                }
                else
                {
                    StatusText.Text = $"Failed to post adjustment: {resp.StatusCode}";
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
            public string Category { get; set; } = "";
            public decimal CostPrice { get; set; }
            public decimal SellPrice { get; set; }
            public int QtyOnHand { get; set; }
        }

        private class AdjustmentDto
        {
            public Guid Id { get; set; }
            public string AdjNo { get; set; } = "";
            public DateTime Date { get; set; }
            public string ItemSku { get; set; } = "";
            public string ItemName { get; set; } = "";
            public string Warehouse { get; set; } = "";
            public string Reason { get; set; } = "";
            public decimal QtyAdjusted { get; set; }
            public string AdjustedBy { get; set; } = "";
            public string Status { get; set; } = "";
        }
    }
}
