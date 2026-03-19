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
    [Route("api/bankrecon")]
    [Authorize]
    public class BankReconController : ControllerBase
    {
        private readonly BankReconService _recon;
        public BankReconController(BankReconService recon) => _recon = recon;

        [HttpPost("accounts")]
        public async Task<Guid> AddBankAccount(BankAccount account) => await _recon.AddBankAccountAsync(account);

        [HttpPost("import/{accountId}")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> ImportStatement(Guid accountId, IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { error = "A CSV file must be uploaded." });

            await using var stream = file.OpenReadStream();
            await _recon.ImportStatementCsvAsync(accountId, stream);
            return Ok(new { imported = true });
        }

        [HttpGet("unmatched/{accountId}")]
        public async Task<List<BankStatement>> GetUnmatched(Guid accountId) => await _recon.GetUnmatchedStatementsAsync(accountId);

        [HttpPost("match/{statementId}")]
        public async Task Match(Guid statementId) => await _recon.MatchStatementAsync(statementId);
    }
}
