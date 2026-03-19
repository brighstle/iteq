using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;
using System.Windows.Controls;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class StockLedgerView : UserControl
    {
        public StockLedgerView()
        {
            InitializeComponent();
            var api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (!string.IsNullOrWhiteSpace(token))
                api.SetToken(token);
            DataContext = new StockLedgerViewModel(api);
        }
    }
}
