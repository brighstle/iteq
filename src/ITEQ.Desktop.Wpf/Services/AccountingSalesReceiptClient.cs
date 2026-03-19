using System.Threading.Tasks;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Services
{
    public class AccountingSalesReceiptClient
    {
        private readonly ApiClient _api;
        public AccountingSalesReceiptClient(ApiClient api) => _api = api;

        public async Task<bool> PostSaleAsync(SalesReceiptViewModel vm)
        {
            // TODO: Map vm to SalesReceipt DTO and call API
            return true;
        }
    }
}