using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;
using System.Windows.Controls;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class AfterSalesView : UserControl
    {
        public AfterSalesView()
        {
            InitializeComponent();
            var api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (!string.IsNullOrWhiteSpace(token))
                api.SetToken(token);
            DataContext = new AfterSalesViewModel(api);
        }
    }
}
