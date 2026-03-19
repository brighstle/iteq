using System.Threading.Tasks;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Services
{
    public class AccountingPaymentClient
    {
        private readonly ApiClient _api;
        public AccountingPaymentClient(ApiClient api) => _api = api;

        public async Task<bool> PostPaymentAsync(ReceivePaymentViewModel vm)
        {
            // TODO: Map vm to ARPayment DTO and call API
            return true;
        }
    }
}