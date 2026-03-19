using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;
using System;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class WarehouseView : UserControl
    {
        private readonly ApiClient _api;

        public WarehouseView()
        {
            InitializeComponent();
            _api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (!string.IsNullOrWhiteSpace(token))
                _api.SetToken(token);
            DataContext = new WarehouseViewModel(_api);
        }

        private void AddWarehouse_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new WarehouseDialog(_api) { Owner = Window.GetWindow(this) };
            if (dlg.ShowDialog() == true && DataContext is WarehouseViewModel vm)
                vm.RefreshCommand.Execute(null);
        }

        private void EditWarehouse_Click(object sender, RoutedEventArgs e)
        {
            var dg = FindDataGrid(this);
            if (dg?.SelectedItem is not WarehouseDto selected)
            {
                MessageBox.Show("Select a warehouse to edit.", "Edit", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var dlg = new WarehouseDialog(_api) { Owner = Window.GetWindow(this), EditId = Guid.Parse(selected.Id) };
            dlg.CodeBox.Text = selected.Code;
            dlg.NameBox.Text = selected.Name;
            dlg.ActiveCheck.IsChecked = selected.IsActive;
            dlg.TitleText.Text = "Edit Warehouse";
            if (dlg.ShowDialog() == true && DataContext is WarehouseViewModel vm)
                vm.RefreshCommand.Execute(null);
        }

        private async void DeleteWarehouse_Click(object sender, RoutedEventArgs e)
        {
            var dg = FindDataGrid(this);
            if (dg?.SelectedItem is not WarehouseDto selected)
            {
                MessageBox.Show("Select a warehouse to delete.", "Delete", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (MessageBox.Show($"Delete warehouse '{selected.Name}'?", "Confirm",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                var resp = await _api.DeleteAsync($"/api/wms/warehouses/{selected.Id}");
                if (resp.IsSuccessStatusCode && DataContext is WarehouseViewModel vm)
                    vm.RefreshCommand.Execute(null);
                else
                    MessageBox.Show($"Delete failed: {(int)resp.StatusCode}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static DataGrid? FindDataGrid(System.Windows.DependencyObject parent)
        {
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
                if (child is DataGrid dg) return dg;
                var found = FindDataGrid(child);
                if (found != null) return found;
            }
            return null;
        }

        // ─ WMS Navigation Handlers ─────────────────────────────────────────
        private void Navigate_WarehouseSetup(object sender, RoutedEventArgs e) => NavigateToModule("warehouse");
        private void Navigate_Receiving(object sender, RoutedEventArgs e) => NavigateToModule("receiving");
        private void Navigate_Putaway(object sender, RoutedEventArgs e) => NavigateToModule("putaway");
        private void Navigate_WavePicking(object sender, RoutedEventArgs e) => NavigateToModule("wavepicking");
        private void Navigate_StockCount(object sender, RoutedEventArgs e) => NavigateToModule("stockcount");
        private void Navigate_Replenishment(object sender, RoutedEventArgs e) => NavigateToModule("replenishment");
        private void Navigate_LoadingSheets(object sender, RoutedEventArgs e) => NavigateToModule("loadingsheets");
        private void Navigate_Deliveries(object sender, RoutedEventArgs e) => NavigateToModule("deliveries");
        private void Navigate_Dispatch(object sender, RoutedEventArgs e) => NavigateToModule("dispatch");

        // ─ Inventory Navigation Handlers ──────────────────────────────────
        private void Navigate_StockLedger(object sender, RoutedEventArgs e) => NavigateToModule("stockledger");
        private void Navigate_StockTransfers(object sender, RoutedEventArgs e) => NavigateToModule("transfers");
        private void Navigate_StockAdjust(object sender, RoutedEventArgs e) => NavigateToModule("stockadjust");
        private void Navigate_ReorderLevels(object sender, RoutedEventArgs e) => NavigateToModule("reorderlevels");

        // ─ Helper Method to Navigate ───────────────────────────────────────
        private void NavigateToModule(string key)
        {
            var shell = Window.GetWindow(this) as ShellView;
            if (shell != null)
                shell.Navigate(key);
        }
    }
}

