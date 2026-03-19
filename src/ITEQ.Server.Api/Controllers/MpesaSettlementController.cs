using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;

namespace ITEQ.Server.API.Controllers
{
    [ApiController]
    [Route("api/mpesa")]
    public class MpesaSettlementController : ControllerBase
    {
        private readonly MpesaSettlementService _mpesa;
        public MpesaSettlementController(MpesaSettlementService mpesa) => _mpesa = mpesa;

        [HttpPost("settlement")]
        public async Task<Guid> AddSettlement(MpesaSettlement settlement) => await _mpesa.AddSettlementAsync(settlement);

        [HttpGet("uncleared")]
        public async Task<List<MpesaSettlement>> GetUncleared() => await _mpesa.GetUnclearedAsync();

        [HttpPost("clear/{settlementId}")]
        public async Task Clear(Guid settlementId) => await _mpesa.ClearSettlementAsync(settlementId);
    }
}
