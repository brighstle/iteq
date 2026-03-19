using System.Threading.Tasks;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Services
{
    public class AccountingCreditMemoClient
    {
        private readonly ApiClient _api;
        public AccountingCreditMemoClient(ApiClient api) => _api = api;

        public async Task<bool> PostCreditMemoAsync(CreditMemoViewModel vm)
        {
            // TODO: Map vm to ARCreditMemo DTO and call API
            return true;
        }

        public async Task<bool> VoidCreditMemoAsync(CreditMemoViewModel vm)
        {
            // TODO: Call API to void credit memo
            return true;
        }
    }
}