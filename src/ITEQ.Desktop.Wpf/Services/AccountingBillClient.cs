using System.Threading.Tasks;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Services
{
    public class AccountingBillClient
    {
        private readonly ApiClient _api;
        public AccountingBillClient(ApiClient api) => _api = api;

        public async Task<bool> SaveDraftAsync(EnterBillViewModel vm)
        {
            // TODO: Map vm to APBill DTO and call API
            return true;
        }

        public async Task<bool> PostBillAsync(EnterBillViewModel vm)
        {
            // TODO: Map vm to APBill DTO and call API
            return true;
        }

        public async Task<bool> VoidBillAsync(EnterBillViewModel vm)
        {
            // TODO: Call API to void bill
            return true;
        }
    }
}