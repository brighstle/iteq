using System.Threading.Tasks;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Services
{
    public class TransferFundsClient
    {
        private readonly ApiClient _api;
        public TransferFundsClient(ApiClient api) => _api = api;

        public async Task<bool> TransferAsync(TransferFundsViewModel vm)
        {
            // TODO: Map vm to BankTransaction DTO and call API
            return true;
        }
    }
}