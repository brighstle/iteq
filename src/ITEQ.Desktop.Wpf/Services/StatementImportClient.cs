using System.Threading.Tasks;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Services
{
    public class StatementImportClient
    {
        private readonly ApiClient _api;
        public StatementImportClient(ApiClient api) => _api = api;

        public async Task<bool> ImportStatementAsync(StatementImportViewModel vm)
        {
            // TODO: Map vm to BankStatement DTO and call API
            return true;
        }
    }
}