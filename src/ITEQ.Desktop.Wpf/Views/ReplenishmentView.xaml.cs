using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class ReplenishmentView : UserControl
    {
        private readonly ReplenishmentViewModel _vm;

        public ReplenishmentView()
        {
            InitializeComponent();
            var api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (!string.IsNullOrWhiteSpace(token))
                api.SetToken(token);
            _vm = new ReplenishmentViewModel(api);
            DataContext = _vm;
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) =>
            _vm.RefreshCommand.Execute(null);

        private async void AutoReplenish_Click(object sender, RoutedEventArgs e) =>
            await _vm.AutoReplenishAsync();

        private async void ConfirmTask_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.SelectedTask == null)
            {
                MessageBox.Show("Please select a task to confirm.", "No selection", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            await _vm.ConfirmTaskAsync();
        }

        private async void CancelTask_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.SelectedTask == null)
            {
                MessageBox.Show("Please select a task to cancel.", "No selection", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var confirm = MessageBox.Show("Cancel this replenishment task?", "Confirm",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm == MessageBoxResult.Yes)
                await _vm.CancelTaskAsync();
        }
    }
}
