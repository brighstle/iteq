using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Client.Common.Models;

namespace ITEQ.Client.Common
{
    public class BankingClient : ApiClientBase
    {
        public BankingClient(string baseUrl) : base(baseUrl) { }

        public async Task<List<Models.BankAccountDto>> GetBankAccountsAsync()
        {
            return await GetAsync<List<Models.BankAccountDto>>("/api/banking/accounts");
        }

        public async Task WriteCheckAsync(object check)
        {
            await PostAsync("/api/banking/checks", check);
        }

        public async Task MakeDepositAsync(object deposit)
        {
            await PostAsync("/api/banking/deposits", deposit);
        }
    }
}
