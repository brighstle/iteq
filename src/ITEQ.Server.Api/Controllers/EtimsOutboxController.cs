using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;

namespace ITEQ.Server.API.Controllers
{
    [ApiController]
    [Route("api/etims")] 
    public class EtimsOutboxController : ControllerBase
    {
        private readonly EtimsOutboxService _outbox;
        public EtimsOutboxController(EtimsOutboxService outbox) => _outbox = outbox;

        [HttpPost("enqueue")] 
        public async Task<Guid> Enqueue(string type, Guid refId, object payload) => await _outbox.EnqueueAsync(type, refId, payload);

        [HttpGet("pending")] 
        public async Task<List<EtimsOutbox>> GetPending() => await _outbox.GetPendingAsync();

        [HttpPost("sent/{id}")] 
        public async Task MarkSent(Guid id, [FromBody] string response) => await _outbox.MarkSentAsync(id, response);

        [HttpPost("failed/{id}")] 
        public async Task MarkFailed(Guid id, [FromBody] string response) => await _outbox.MarkFailedAsync(id, response);
    }
}
