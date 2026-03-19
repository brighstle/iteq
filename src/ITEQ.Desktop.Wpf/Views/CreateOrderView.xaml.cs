using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;
using System.Windows.Input;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class CreateOrderView : System.Windows.Controls.UserControl
    {
        private CreateOrderViewModel? _viewModel;

        public CreateOrderView()
        {
            InitializeComponent();
            var api = new ApiClient();

            // Load and set the auth token
            var token = AuthTokenStore.LoadToken();
            if (!string.IsNullOrEmpty(token))
            {
                api.SetToken(token);
            }

            _viewModel = new CreateOrderViewModel(api);
            DataContext = _viewModel;
        }

        private void SearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Return)
            {
                e.Handled = true;
                // Optional: could trigger some search action here
            }
        }
    }
}
