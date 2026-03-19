using System.Threading.Tasks;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Services
{
    public class ReconciliationClient
    {
        private readonly ApiClient _api;
        public ReconciliationClient(ApiClient api) => _api = api;

        public async Task<bool> AutoMatchAsync(ReconcileViewModel vm)
        {
            // TODO: Call API to auto-match transactions
            return true;
        }

        public async Task<bool> CloseReconciliationAsync(ReconcileViewModel vm)
        {
            // TODO: Call API to close reconciliation
            return true;
        }
    }
}