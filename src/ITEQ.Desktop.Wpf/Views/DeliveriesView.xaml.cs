using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class DeliveriesView : UserControl
    {
        private DeliveriesViewModel _viewModel;

        public DeliveriesView()
        {
            InitializeComponent();
            var api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (!string.IsNullOrWhiteSpace(token))
                api.SetToken(token);
            _viewModel = new DeliveriesViewModel(api);
            DataContext = _viewModel;

            // Initialize view modes
            _viewModel.ViewModes = new System.Collections.ObjectModel.ObservableCollection<string>
            {
                "By Loading Sheet",
                "By Route",
                "By Driver"
            };
            _viewModel.SelectedViewMode = "By Loading Sheet";
        }

        private async void UpdateStatus_Click(object sender, RoutedEventArgs e)
        {
            var selectedItem = DeliveriesGrid.SelectedItem as DeliveryDto;
            if (selectedItem == null)
            {
                MessageBox.Show("Please select a delivery to update.", "No Selection", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            _viewModel.SetSelectedItem(selectedItem);
            _viewModel.UpdateStatusCommand.Execute(null);
        }

        private async void ViewMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_viewModel == null) return;

            // Hide/show filters based on view mode
            switch (_viewModel.SelectedViewMode)
            {
                case "By Route":
                    RouteLabel.Visibility = Visibility.Visible;
                    RouteCombo.Visibility = Visibility.Visible;
                    DriverLabel.Visibility = Visibility.Hidden;
                    DriverCombo.Visibility = Visibility.Hidden;
                    await _viewModel.LoadRoutesAsync();
                    break;

                case "By Driver":
                    RouteLabel.Visibility = Visibility.Hidden;
                    RouteCombo.Visibility = Visibility.Hidden;
                    DriverLabel.Visibility = Visibility.Visible;
                    DriverCombo.Visibility = Visibility.Visible;
                    await _viewModel.LoadDriversAsync();
                    break;

                default: // By Loading Sheet
                    RouteLabel.Visibility = Visibility.Hidden;
                    RouteCombo.Visibility = Visibility.Hidden;
                    DriverLabel.Visibility = Visibility.Hidden;
                    DriverCombo.Visibility = Visibility.Hidden;
                    break;
            }

            // Reload data with new view mode
            _viewModel.RefreshCommand.Execute(null);
        }

        private async void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_viewModel == null) return;
            _viewModel.RefreshCommand.Execute(null);
        }
    }
}
