using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Windows;
using ITEQ.Client.Common;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class StockTransferDialog : Window
    {
        private readonly ApiClient _api;

        public StockTransferDialog(ApiClient api, List<ProductItem> products, List<WarehouseItem> warehouses)
        {
            InitializeComponent();
            _api = api;

            ProductCombo.ItemsSource = products;
            FromWarehouseCombo.ItemsSource = new List<WarehouseItem>(warehouses);
            ToWarehouseCombo.ItemsSource = new List<WarehouseItem>(warehouses);
            if (FromWarehouseCombo.Items.Count > 0) FromWarehouseCombo.SelectedIndex = 0;
            if (ToWarehouseCombo.Items.Count > 1) ToWarehouseCombo.SelectedIndex = 1;
            else if (ToWarehouseCombo.Items.Count > 0) ToWarehouseCombo.SelectedIndex = 0;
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
            if (FromWarehouseCombo.SelectedItem is not WarehouseItem fromWh)
            {
                ErrorText.Text = "Select source warehouse.";
                return;
            }
            if (ToWarehouseCombo.SelectedItem is not WarehouseItem toWh)
            {
                ErrorText.Text = "Select destination warehouse.";
                return;
            }
            if (fromWh.Id == toWh.Id)
            {
                ErrorText.Text = "Source and destination must differ.";
                return;
            }
            if (!int.TryParse(QtyBox.Text, out int qty) || qty <= 0)
            {
                ErrorText.Text = "Enter a valid quantity.";
                return;
            }

            try
            {
                var payload = new
                {
                    productId = product.Id,
                    fromWarehouseId = fromWh.Id,
                    toWarehouseId = toWh.Id,
                    quantity = qty,
                    reference = ReferenceBox.Text.Trim(),
                    requestedBy = string.IsNullOrWhiteSpace(RequestedByBox.Text) ? "System" : RequestedByBox.Text.Trim()
                };

                var json = JsonSerializer.Serialize(payload);
                var content = new System.Net.Http.StringContent(json, System.Text.Encoding.UTF8, "application/json");
                var resp = await _api.PostAsync("/api/inventory/transfers", content);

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
}
