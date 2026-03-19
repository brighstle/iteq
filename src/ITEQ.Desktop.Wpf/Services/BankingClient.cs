using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Services
{
    public class BankingClient
    {
        private readonly ApiClient _api;
        public BankingClient(ApiClient api) => _api = api;

        public async Task<List<BankAccountDto>> GetBankAccountsAsync()
        {
            var resp = await _api.GetAsync("/api/accounting/banking/accounts?branchId=00000000-0000-0000-0000-000000000001");
            if (!resp.IsSuccessStatusCode) return new();
            var json = await resp.Content.ReadAsStringAsync();
            // TODO: Parse JSON to List<BankAccountDto>
            return new();
        }

        public async Task<List<BankTransactionDto>> GetTransactionsAsync(string accountId, DateTime start, DateTime end, bool clearedOnly)
        {
            var url = $"/api/accounting/banking/transactions?branchId=00000000-0000-0000-0000-000000000001&accountId={accountId}&from={start:yyyy-MM-dd}&to={end:yyyy-MM-dd}&cleared={clearedOnly}";
            var resp = await _api.GetAsync(url);
            if (!resp.IsSuccessStatusCode) return new();
            var json = await resp.Content.ReadAsStringAsync();
            // TODO: Parse JSON to List<BankTransactionDto>
            return new();
        }
    }
}