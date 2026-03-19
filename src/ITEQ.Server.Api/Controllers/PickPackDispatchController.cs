using System;
using System.Threading.Tasks;
using ITEQ.Server.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;

namespace ITEQ.Server.API.Controllers
{
    [ApiController]
    [Route("api/pickpackdispatch")]
    public class PickPackDispatchController : ControllerBase
    {
        private readonly PickPackDispatchService _service;
        public PickPackDispatchController(PickPackDispatchService service) => _service = service;

        [HttpPost("pick/start/{wavePickId}/{userId}")]
        public async Task<Guid> StartPick(Guid wavePickId, Guid userId) => await _service.StartPickAsync(wavePickId, userId);

        [HttpPost("pick/complete/{pickTaskId}")]
        public async Task CompletePick(Guid pickTaskId, [FromBody] bool isShortPick) => await _service.CompletePickAsync(pickTaskId, isShortPick);

        [HttpPost("pack/start/{pickTaskId}/{userId}")]
        public async Task<Guid> StartPack(Guid pickTaskId, Guid userId, [FromBody] string? packageLabel) => await _service.StartPackAsync(pickTaskId, userId, packageLabel);

        [HttpPost("pack/complete/{packTaskId}")]
        public async Task CompletePack(Guid packTaskId) => await _service.CompletePackAsync(packTaskId);

        [HttpPost("dispatch/{packTaskId}/{carrierId}")]
        public async Task<Guid> Dispatch(Guid packTaskId, Guid carrierId, [FromBody] string? trackingNumber) => await _service.DispatchAsync(packTaskId, carrierId, trackingNumber);
    }
}
