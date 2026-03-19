using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Services
{
    public class AccountingArClient
    {
        private readonly ApiClient _api;
        public AccountingArClient(ApiClient api) => _api = api;

        public async Task<List<CustomerDto>> GetCustomersAsync()
        {
            var resp = await _api.GetAsync("/api/accounting/ar/customers?branchId=00000000-0000-0000-0000-000000000001");
            if (!resp.IsSuccessStatusCode) return new();
            var json = await resp.Content.ReadAsStringAsync();
            // TODO: Parse JSON to List<CustomerDto>
            return new();
        }
    }
}