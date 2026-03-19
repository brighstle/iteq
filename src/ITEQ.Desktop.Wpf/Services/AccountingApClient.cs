using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Services
{
    public class AccountingApClient
    {
        private readonly ApiClient _api;
        public AccountingApClient(ApiClient api) => _api = api;

        public async Task<List<VendorDto>> GetVendorsAsync()
        {
            var resp = await _api.GetAsync("/api/accounting/ap/vendors?branchId=00000000-0000-0000-0000-000000000001");
            if (!resp.IsSuccessStatusCode) return new();
            var json = await resp.Content.ReadAsStringAsync();
            // TODO: Parse JSON to List<VendorDto>
            return new();
        }
    }
}