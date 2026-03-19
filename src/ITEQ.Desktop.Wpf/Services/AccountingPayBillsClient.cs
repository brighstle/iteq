using System.Threading.Tasks;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Services
{
    public class AccountingPayBillsClient
    {
        private readonly ApiClient _api;
        public AccountingPayBillsClient(ApiClient api) => _api = api;

        public async Task<bool> PostPaymentAsync(PayBillsViewModel vm)
        {
            // TODO: Map vm to APPayment DTO and call API
            return true;
        }
    }
}