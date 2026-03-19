using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;

namespace ITEQ.Server.API.Controllers
{
    [ApiController]
    [Route("api/wave")]
    public class WaveController : ControllerBase
    {
        private readonly WaveService _wave;
        public WaveController(WaveService wave) => _wave = wave;

        [HttpPost("reserve/{orderId}")]
        public async Task<Guid> ReserveOrder(Guid orderId) => await _wave.ReserveOrderAsync(orderId);

        [HttpPost("create")]
        public async Task<Guid> CreateWave([FromBody] List<Guid> reservationIds) => await _wave.CreateWaveAsync(reservationIds);

        [HttpPost("pick/{waveId}")]
        public async Task ExecutePick(Guid waveId) => await _wave.ExecutePickAsync(waveId);
    }
}
