using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Services;

namespace ITEQ.Server.Api.Controllers
{
    [ApiController]
    [Route("gl")]
    [Authorize]
    public class GLController : ControllerBase
    {
        private readonly ITEQDbContext _db;
        private readonly GLPostingService _gl;
        public GLController(ITEQDbContext db, GLPostingService gl)
        {
            _db = db;
            _gl = gl;
        }

        [HttpPost("post")]
        public async Task<IActionResult> PostJournal([FromBody] PostJournalRequest req)
        {
            if (await _gl.IsPeriodLocked(req.Journal.Date))
                return BadRequest(new { error = "Period is locked" });
            var id = await _gl.PostJournalAsync(req.Journal, req.Entries);
            return Ok(new { id });
        }

        [HttpPost("reverse/{id}")]
        public async Task<IActionResult> ReverseJournal(Guid id, [FromBody] string reason)
        {
            var reversalId = await _gl.ReverseJournalAsync(id, reason);
            return Ok(new { reversalId });
        }

        [HttpGet("trial-balance")]
        public async Task<IActionResult> TrialBalance(DateTime from, DateTime to)
        {
            var entries = await _db.GLEntries
                .Where(e => e.Journal != null && e.Journal.Date >= from && e.Journal.Date <= to)
                .ToListAsync();
            var tb = entries.GroupBy(e => e.AccountId)
                .Select(g => new
                {
                    AccountId = g.Key,
                    Debit = g.Sum(x => x.Debit),
                    Credit = g.Sum(x => x.Credit),
                    Balance = g.Sum(x => x.Debit) - g.Sum(x => x.Credit)
                });
            return Ok(tb);
        }

        public class PostJournalRequest
        {
            public GLJournal Journal { get; set; } = null!;
            public List<GLEntry> Entries { get; set; } = new();
        }
    }
}
