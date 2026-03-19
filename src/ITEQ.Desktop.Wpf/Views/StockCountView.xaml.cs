using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class StockCountView : UserControl
    {
        private readonly StockCountViewModel _vm;

        public StockCountView()
        {
            InitializeComponent();
            var api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (!string.IsNullOrWhiteSpace(token))
                api.SetToken(token);
            _vm = new StockCountViewModel(api);
            DataContext = _vm;
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) =>
            _vm.RefreshCommand.Execute(null);

        private void NewCount_Click(object sender, RoutedEventArgs e) =>
            MessageBox.Show("New stock count dialog — implementation pending.", "New Count",
                MessageBoxButton.OK, MessageBoxImage.Information);

        private async void Activate_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.SelectedCount == null)
            {
                MessageBox.Show("Select a count session to activate.", "No selection", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            await _vm.ActivateAsync();
        }

        private async void PostVariances_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.SelectedCount == null)
            {
                MessageBox.Show("Select a count session to post.", "No selection", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var confirm = MessageBox.Show(
                "Post all variances? This will adjust stock and unfreeze bins.",
                "Confirm Post", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm == MessageBoxResult.Yes)
                await _vm.PostVariancesAsync();
        }
    }
}
