using System;
using System.Windows;
using System.Windows.Controls;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class InventoryDashboardView : UserControl
    {
        public InventoryDashboardView()
        {
            InitializeComponent();
        }

        private void ReceiveItems_Click(object sender, RoutedEventArgs e) => OpenWindow(new ReceiveItemsView(), "Receive Items");
        private void Adjustments_Click(object sender, RoutedEventArgs e) => OpenWindow(new StockAdjustmentsView(), "Stock Adjustments");
        private void Transfers_Click(object sender, RoutedEventArgs e) => OpenWindow(new StockTransfersView(), "Stock Transfers");
        private void Ledger_Click(object sender, RoutedEventArgs e) => OpenWindow(new InventoryLedgerView(), "Stock Ledger");
        private void Reorder_Click(object sender, RoutedEventArgs e) => OpenWindow(new ReorderLevelsView(), "Reorder Levels");
        private void Items_Click(object sender, RoutedEventArgs e) => OpenWindow(new InventoryWmsView(), "Items Master");

        private void OpenWindow(UserControl view, string title)
        {
            var window = new Window
            {
                Title = title,
                Width = 1200,
                Height = 600,
                Content = view,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Window.GetWindow(this)
            };
            window.Show();
            StatusText.Text = $"{title} opened";
        }
    }
}
