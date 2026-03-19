using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;
using System.Collections.Generic;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class StockAdjustView : UserControl
    {
        private readonly ApiClient _api;

        public StockAdjustView()
        {
            InitializeComponent();
            _api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (!string.IsNullOrWhiteSpace(token))
                _api.SetToken(token);
            DataContext = new StockAdjustViewModel(_api);
        }

        private async void NewAdjust_Click(object sender, RoutedEventArgs e)
        {
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            // Load products
            var products = new List<ProductItem>();
            try
            {
                var r = await _api.GetAsync("/api/inventory/products");
                if (r.IsSuccessStatusCode)
                {
                    var body = await r.Content.ReadAsStringAsync();
                    var items = JsonSerializer.Deserialize<List<ProductItem>>(body, opts) ?? new();
                    products = items;
                }
            }
            catch { }

            // Load warehouses
            var warehouses = new List<WarehouseItem>();
            try
            {
                var r = await _api.GetAsync("/api/wms/warehouses");
                if (r.IsSuccessStatusCode)
                {
                    var body = await r.Content.ReadAsStringAsync();
                    var items = JsonSerializer.Deserialize<List<WarehouseItem>>(body, opts) ?? new();
                    warehouses = items;
                }
            }
            catch { }

            var dlg = new StockAdjustDialog(_api, products, warehouses) { Owner = Window.GetWindow(this) };
            if (dlg.ShowDialog() == true && DataContext is StockAdjustViewModel vm)
                vm.RefreshCommand.Execute(null);
        }
    }
}
