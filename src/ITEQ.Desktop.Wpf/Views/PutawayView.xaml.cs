using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class PutawayView : UserControl
    {
        private readonly PutawayViewModel _vm;

        public PutawayView()
        {
            InitializeComponent();
            var api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (!string.IsNullOrWhiteSpace(token))
                api.SetToken(token);
            _vm = new PutawayViewModel(api);
            DataContext = _vm;
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) =>
            _vm.RefreshCommand.Execute(null);

        private async void ConfirmPutaway_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.SelectedTask == null)
            {
                MessageBox.Show("Please select a putaway task.", "No selection", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            await _vm.ConfirmPutawayAsync();
        }
    }
}
