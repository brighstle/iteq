using System.Threading.Tasks;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Services
{
    public class AccountingVendorCreditClient
    {
        private readonly ApiClient _api;
        public AccountingVendorCreditClient(ApiClient api) => _api = api;

        public async Task<bool> PostVendorCreditAsync(VendorCreditViewModel vm)
        {
            // TODO: Map vm to APVendorCredit DTO and call API
            return true;
        }

        public async Task<bool> VoidVendorCreditAsync(VendorCreditViewModel vm)
        {
            // TODO: Call API to void vendor credit
            return true;
        }
    }
}