using System.Threading.Tasks;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Services
{
    public class AccountingInvoiceClient
    {
        private readonly ApiClient _api;
        public AccountingInvoiceClient(ApiClient api) => _api = api;

        public async Task<bool> SaveDraftAsync(CreateInvoiceViewModel vm)
        {
            // TODO: Map vm to ARInvoice DTO and call API
            return true;
        }

        public async Task<bool> PostInvoiceAsync(CreateInvoiceViewModel vm)
        {
            // TODO: Map vm to ARInvoice DTO and call API
            return true;
        }

        public async Task<bool> VoidInvoiceAsync(CreateInvoiceViewModel vm)
        {
            // TODO: Call API to void invoice
            return true;
        }
    }
}