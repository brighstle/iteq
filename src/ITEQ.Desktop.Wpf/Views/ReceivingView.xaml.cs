using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class ReceivingView : UserControl
    {
        private readonly ReceivingViewModel _vm;

        public ReceivingView()
        {
            InitializeComponent();
            var api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (!string.IsNullOrWhiteSpace(token))
                api.SetToken(token);
            _vm = new ReceivingViewModel(api);
            DataContext = _vm;
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) =>
            _vm.RefreshCommand.Execute(null);

        private void NewReceipt_Click(object sender, RoutedEventArgs e) =>
            MessageBox.Show("New receipt dialog — implementation pending.", "New Receipt",
                MessageBoxButton.OK, MessageBoxImage.Information);

        private async void PostReceipt_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.SelectedReceipt == null)
            {
                MessageBox.Show("Please select a receipt to post.", "No selection", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            await _vm.PostReceiptAsync();
        }

        private async void GeneratePutaway_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.SelectedReceipt == null)
            {
                MessageBox.Show("Please select a receipt.", "No selection", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            await _vm.GeneratePutawayAsync();
        }
    }
}
