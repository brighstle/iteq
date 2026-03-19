using System.Collections.Generic;
using System.Threading.Tasks;

namespace ITEQ.Client.Common
{
    public class ReportsClient : ApiClientBase
    {
        public ReportsClient(string baseUrl) : base(baseUrl) { }

        public async Task<List<object>> GetReportAsync(string reportType)
        {
            return await GetAsync<List<object>>($"/api/reports/{reportType}");
        }
    }
}
