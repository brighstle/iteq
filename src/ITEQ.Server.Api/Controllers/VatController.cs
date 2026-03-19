using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITEQ.Server.API.Controllers
{
    [ApiController]
    [Route("api/vat")]
    [Authorize]
    public class VatController : ControllerBase
    {
        private readonly VatService _vat;
        public VatController(VatService vat) => _vat = vat;

        [HttpPost("rate")]
        public async Task<Guid> AddRate(VatRate rate) => await _vat.AddRateAsync(rate);

        [HttpPost("category")]
        public async Task<Guid> AddCategory(VatCategory cat) => await _vat.AddCategoryAsync(cat);

        [HttpPost("post")]
        public async Task<Guid> PostVat([FromBody] VatPosting posting) => await _vat.PostVatAsync(posting.SalesOrderId, posting.Amount, posting.VatAmount, posting.Reference);

        [HttpGet("postings")]
        public async Task<List<VatPosting>> GetVatPostings([FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null) => await _vat.GetVatPostingsAsync(from, to);

        [HttpGet("summary")]
        public async Task<decimal> GetVatSummary([FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null) => await _vat.GetVatSummaryAsync(from, to);
    }
}
