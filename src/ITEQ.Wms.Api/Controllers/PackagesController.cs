using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using ITEQ.Wms.Infrastructure;
using ITEQ.Wms.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace ITEQ.Wms.Api.Controllers
{
    [ApiController]
    [Route("api/wms/packages")]
    [Authorize]
    public class PackagesController : ControllerBase
    {
        private readonly WmsDbContext _db;
        private readonly PackingService _packing;
        public PackagesController(WmsDbContext db, PackingService packing)
        {
            _db = db;
            _packing = packing;
        }

        [HttpPost("create")]
        public async Task<ActionResult<Guid>> Create([FromBody] CreatePackageRequest req)
        {
            var pkg = await _packing.CreatePackageAsync(req.WaveId, req.OrderId, req.User);
            return Ok(pkg.Id);
        }

        [HttpPost("{id}/add-line")]
        public async Task<ActionResult> AddLine(Guid id, [FromBody] AddPackageLineRequest req)
        {
            await _packing.AddToPackageAsync(id, req.ProductId, req.Qty, req.LotNo, req.SerialNo);
            return Ok();
        }

        [HttpPost("{id}/seal")]
        public async Task<ActionResult> Seal(Guid id)
        {
            await _packing.SealPackageAsync(id);
            return Ok();
        }

        [HttpGet("/api/wms/orders/{orderId}/packages")]
        public async Task<ActionResult<List<Package>>> GetByOrder(Guid orderId)
        {
            var pkgs = await _db.Packages.Where(p => p.OrderId == orderId).ToListAsync();
            return Ok(pkgs);
        }
    }

    public class CreatePackageRequest
    {
        public Guid WaveId { get; set; }
        public Guid OrderId { get; set; }
        public string User { get; set; } = string.Empty;
    }
    public class AddPackageLineRequest
    {
        public Guid ProductId { get; set; }
        public decimal Qty { get; set; }
        public string? LotNo { get; set; }
        public string? SerialNo { get; set; }
    }
}
