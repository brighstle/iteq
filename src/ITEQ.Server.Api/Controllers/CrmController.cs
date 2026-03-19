using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITEQ.Server.API.Controllers
{
    [ApiController]
    [Route("api/crm")]
    [Authorize]
    public class CrmController : ControllerBase
    {
        [HttpGet("notes")]
        public async Task<List<CrmNoteDto>> GetNotes()
        {
            // Placeholder: returns empty list until CRM notes are implemented
            return new List<CrmNoteDto>();
        }

        [HttpGet("notes/{id}")]
        public async Task<ActionResult<CrmNoteDto>> GetNote(Guid id)
        {
            return NotFound();
        }

        [HttpPost("notes")]
        public async Task<ActionResult<Guid>> CreateNote([FromBody] CrmNoteDto note)
        {
            var id = Guid.NewGuid();
            return Ok(id);
        }
    }

    public class CrmNoteDto
    {
        public Guid Id { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public DateTime? FollowUpDate { get; set; }
    }
}
