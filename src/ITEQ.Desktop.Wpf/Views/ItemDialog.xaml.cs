using System;
using System.Windows;
using ITEQ.Client.Common;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class ItemDialog : Window
    {
        private readonly ApiClient _api;
        public Guid? EditId { get; set; }

        public ItemDialog(ApiClient api = null)
        {
            InitializeComponent();
            _api = api ?? new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (token != null) _api.SetToken(token);
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(SkuBox.Text))
            {
                ErrorText.Text = "SKU is required.";
                return;
            }
            if (string.IsNullOrWhiteSpace(NameBox.Text))
            {
                ErrorText.Text = "Name is required.";
                return;
            }

            try
            {
                ErrorText.Text = "";
                var payload = new
                {
                    sku = SkuBox.Text.Trim(),
                    name = NameBox.Text.Trim(),
                    category = CategoryBox.Text?.Trim() ?? "",
                    barcode = BarcodeBox.Text.Trim(),
                    costPrice = decimal.TryParse(CostPriceBox.Text, out var cp) ? cp : 0m,
                    sellPrice = decimal.TryParse(SellPriceBox.Text, out var sp) ? sp : 0m,
                    qtyOnHand = decimal.TryParse(QtyBox.Text, out var qty) ? qty : 0m,
                    isActive = ActiveCheck.IsChecked ?? true
                };

                System.Net.Http.HttpResponseMessage resp;
                if (EditId.HasValue)
                {
                    var json = System.Text.Json.JsonSerializer.Serialize(payload);
                    var content = new System.Net.Http.StringContent(json, System.Text.Encoding.UTF8, "application/json");
                    resp = await _api.PutAsync($"/api/inventory/products/{EditId:D}", content);
                }
                else
                {
                    var json = System.Text.Json.JsonSerializer.Serialize(payload);
                    var content = new System.Net.Http.StringContent(json, System.Text.Encoding.UTF8, "application/json");
                    resp = await _api.PostAsync("/api/inventory/products", content);
                }

                if (resp.IsSuccessStatusCode)
                {
                    DialogResult = true;
                    Close();
                }
                else
                {
                    var body = await resp.Content.ReadAsStringAsync();
                    ErrorText.Text = $"Error: {(int)resp.StatusCode} - {body[..Math.Min(body.Length, 60)]}";
                }
            }
            catch (Exception ex)
            {
                ErrorText.Text = $"Error: {ex.Message[..Math.Min(ex.Message.Length, 60)]}";
            }
        }
        private void GenerateBarcode_Click(object sender, RoutedEventArgs e)
        {
            BarcodeBox.Text = $"200{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() % 10_000_000_000:D10}";
        }
    }
}
