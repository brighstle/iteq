using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITEQ.Server.API.Controllers
{
    [ApiController]
    [Route("api/service")]
    [Authorize]
    public class ServiceTicketsController : ControllerBase
    {
        [HttpGet("tickets")]
        public async Task<List<ServiceTicketDto>> GetTickets()
        {
            // Placeholder: returns empty list until service tickets are implemented
            return new List<ServiceTicketDto>();
        }

        [HttpGet("tickets/{id}")]
        public async Task<ActionResult<ServiceTicketDto>> GetTicket(Guid id)
        {
            return NotFound();
        }

        [HttpPost("tickets")]
        public async Task<ActionResult<Guid>> CreateTicket([FromBody] ServiceTicketDto ticket)
        {
            var id = Guid.NewGuid();
            return Ok(id);
        }
    }

    public class ServiceTicketDto
    {
        public Guid Id { get; set; }
        public string TicketNo { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string ProductSku { get; set; } = string.Empty;
        public string Issue { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
        public string AssignedTo { get; set; } = string.Empty;
        public DateTime? ResolvedAt { get; set; }
    }
}
