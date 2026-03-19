using System;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using ITEQ.Wms.Infrastructure;
using ITEQ.Wms.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Wms.Api.Controllers
{
    [ApiController]
    [Route("api/wms/receiving")]
    [Authorize]
    public class ReceivingController : ControllerBase
    {
        private readonly WmsDbContext _db;
        private readonly InventoryService _inventory;
        private readonly PutawayService _putaway;
        private readonly DocumentSequenceService _docSeq;

        public ReceivingController(
            WmsDbContext db, InventoryService inventory,
            PutawayService putaway, DocumentSequenceService docSeq)
        {
            _db = db;
            _inventory = inventory;
            _putaway = putaway;
            _docSeq = docSeq;
        }

        // ── LIST ─────────────────────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> List([FromQuery] Guid? warehouseId, [FromQuery] string? status)
        {
            var q = _db.PurchaseReceipts.Include(r => r.Lines).AsQueryable();
            if (warehouseId.HasValue) q = q.Where(r => r.WarehouseId == warehouseId.Value);
            if (!string.IsNullOrEmpty(status)) q = q.Where(r => r.Status == status);
            return Ok(await q.OrderByDescending(r => r.CreatedAt).ToListAsync());
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(Guid id)
        {
            var receipt = await _db.PurchaseReceipts.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == id);
            return receipt == null ? NotFound() : Ok(receipt);
        }

        // ── CREATE RECEIPT ───────────────────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] PurchaseReceipt body)
        {
            var receiptNo = await _docSeq.NextAsync("RECEIPT");
            var receipt = new PurchaseReceipt
            {
                Id = Guid.NewGuid(),
                ReceiptNo = receiptNo,
                WarehouseId = body.WarehouseId,
                SupplierId = body.SupplierId,
                SupplierRef = body.SupplierRef,
                ReceiptDate = body.ReceiptDate == default ? DateTime.UtcNow : body.ReceiptDate,
                Status = "Draft",
                Notes = body.Notes,
                CreatedBy = User.Identity?.Name ?? "system",
                CreatedAt = DateTime.UtcNow
            };

            foreach (var line in body.Lines)
            {
                receipt.Lines.Add(new PurchaseReceiptLine
                {
                    Id = Guid.NewGuid(),
                    ReceiptId = receipt.Id,
                    ProductId = line.ProductId,
                    Sku = line.Sku,
                    Uom = line.Uom ?? "EACH",
                    QtyExpected = line.QtyExpected,
                    QtyReceived = 0,
                    UnitCost = line.UnitCost,
                    LotNo = line.LotNo,
                    SerialNo = line.SerialNo,
                    ExpiryDate = line.ExpiryDate,
                    PutawayBinId = line.PutawayBinId
                });
            }

            _db.PurchaseReceipts.Add(receipt);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = receipt.Id }, receipt);
        }

        // ── UPDATE RECEIVED QUANTITIES ────────────────────────────────────────
        [HttpPut("{id}/lines/{lineId}")]
        public async Task<IActionResult> UpdateLine(Guid id, Guid lineId, [FromBody] UpdateLineRequest req)
        {
            var line = await _db.PurchaseReceiptLines.FirstOrDefaultAsync(l => l.Id == lineId && l.ReceiptId == id);
            if (line == null) return NotFound();

            if (req.QtyReceived.HasValue) line.QtyReceived = req.QtyReceived.Value;
            if (req.LotNo != null) line.LotNo = req.LotNo;
            if (req.PutawayBinId.HasValue) line.PutawayBinId = req.PutawayBinId;

            await _db.SaveChangesAsync();
            return Ok(line);
        }

        public class UpdateLineRequest
        {
            public decimal? QtyReceived { get; set; }
            public string? LotNo { get; set; }
            public Guid? PutawayBinId { get; set; }
        }

        // ── POST RECEIPT (receive stock into WMS) ────────────────────────────
        [HttpPost("{id}/post")]
        public async Task<IActionResult> PostReceipt(Guid id)
        {
            var receipt = await _db.PurchaseReceipts
                .Include(r => r.Lines)
                .FirstOrDefaultAsync(r => r.Id == id);
            if (receipt == null) return NotFound();
            if (receipt.Status != "Draft") return BadRequest("Receipt has already been posted");

            var user = User.Identity?.Name ?? "system";

            foreach (var line in receipt.Lines.Where(l => l.QtyReceived > 0))
            {
                var binId = line.PutawayBinId
                    ?? await GetDefaultReceivingBinAsync(receipt.WarehouseId);
                if (binId == Guid.Empty)
                    return BadRequest($"No receiving bin configured for warehouse {receipt.WarehouseId}");

                await _inventory.ReceiveStockAsync(
                    receipt.WarehouseId, binId, line.ProductId,
                    line.QtyReceived, line.UnitCost,
                    $"RECEIPT:{receipt.ReceiptNo}", user,
                    line.LotNo, line.SerialNo);
            }

            receipt.Status = "Posted";
            receipt.PostedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return Ok(receipt);
        }

        // ── GENERATE PUTAWAY TASKS ────────────────────────────────────────────
        [HttpPost("{id}/putaway/generate")]
        public async Task<IActionResult> GeneratePutaway(Guid id)
        {
            var tasks = await _putaway.GeneratePutawayTasksAsync(id);
            return Ok(tasks);
        }

        // ── LIST PUTAWAY TASKS ────────────────────────────────────────────────
        [HttpGet("{id}/putaway")]
        public async Task<IActionResult> GetPutawayTasks(Guid id) =>
            Ok(await _db.PutawayTasks.Where(t => t.ReceiptId == id).ToListAsync());

        // ── CONFIRM PUTAWAY TASK ──────────────────────────────────────────────
        [HttpPost("putaway/{taskId}/confirm")]
        public async Task<IActionResult> ConfirmPutaway(Guid taskId, [FromQuery] Guid? binId)
        {
            var user = User.Identity?.Name ?? "system";
            var task = await _db.PutawayTasks.FindAsync(taskId);
            if (task == null) return NotFound();

            var actualBin = binId ?? task.SuggestedBinId
                ?? await GetDefaultReceivingBinAsync(
                    (await _db.PurchaseReceipts.FindAsync(task.ReceiptId))!.WarehouseId);

            await _putaway.ConfirmPutawayAsync(taskId, actualBin, user);
            return Ok(await _db.PutawayTasks.FindAsync(taskId));
        }

        // ── HELPERS ───────────────────────────────────────────────────────────
        private async Task<Guid> GetDefaultReceivingBinAsync(Guid warehouseId)
        {
            var bin = await _db.Bins
                .Where(b => b.WarehouseId == warehouseId && b.BinType == "Receiving")
                .FirstOrDefaultAsync()
                ?? await _db.Bins.Where(b => b.WarehouseId == warehouseId).FirstOrDefaultAsync();
            return bin?.Id ?? Guid.Empty;
        }
    }
}
