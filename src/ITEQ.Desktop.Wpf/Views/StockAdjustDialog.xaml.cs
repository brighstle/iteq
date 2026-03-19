using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Windows;
using ITEQ.Client.Common;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class StockAdjustDialog : Window
    {
        private readonly ApiClient _api;

        public StockAdjustDialog(ApiClient api, List<ProductItem> products, List<WarehouseItem> warehouses)
        {
            InitializeComponent();
            _api = api;

            ProductCombo.ItemsSource = products;
            WarehouseCombo.ItemsSource = warehouses;
            if (WarehouseCombo.Items.Count > 0) WarehouseCombo.SelectedIndex = 0;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";

            if (ProductCombo.SelectedItem is not ProductItem product)
            {
                ErrorText.Text = "Select a product.";
                return;
            }
            if (!int.TryParse(QtyBox.Text, out int qty) || qty <= 0)
            {
                ErrorText.Text = "Enter a valid quantity.";
                return;
            }
            if (string.IsNullOrWhiteSpace(ReasonBox.Text))
            {
                ErrorText.Text = "Reason is required.";
                return;
            }

            int qtyDelta = (RadioOut.IsChecked == true) ? -qty : qty;
            Guid? warehouseId = (WarehouseCombo.SelectedItem is WarehouseItem wh) ? wh.Id : (Guid?)null;

            try
            {
                var payload = new
                {
                    productId = product.Id,
                    warehouseId,
                    qtyDelta,
                    reason = ReasonBox.Text.Trim(),
                    adjustedBy = string.IsNullOrWhiteSpace(AdjustedByBox.Text) ? "System" : AdjustedByBox.Text.Trim()
                };

                var json = JsonSerializer.Serialize(payload);
                var content = new System.Net.Http.StringContent(json, System.Text.Encoding.UTF8, "application/json");
                var resp = await _api.PostAsync("/api/inventory/adjust", content);

                if (resp.IsSuccessStatusCode)
                {
                    DialogResult = true;
                    Close();
                }
                else
                {
                    var body = await resp.Content.ReadAsStringAsync();
                    ErrorText.Text = $"Error {(int)resp.StatusCode}: {body[..Math.Min(body.Length, 80)]}";
                }
            }
            catch (Exception ex)
            {
                ErrorText.Text = $"Error: {ex.Message[..Math.Min(ex.Message.Length, 80)]}";
            }
        }
    }

    public class ProductItem
    {
        public Guid Id { get; set; }
        public string Sku { get; set; } = "";
        public string Name { get; set; } = "";
        public string Display => $"{Sku} – {Name}";
    }

    public class WarehouseItem
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
    }
}
