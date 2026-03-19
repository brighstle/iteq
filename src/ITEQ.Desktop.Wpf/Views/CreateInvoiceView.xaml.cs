using System.Windows.Controls;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class CreateInvoiceView : UserControl
    {
        public CreateInvoiceView()
        {
            InitializeComponent();
            var api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (!string.IsNullOrWhiteSpace(token))
                api.SetToken(token);
            DataContext = new CreateInvoiceViewModel(api);
        }
    }
}
