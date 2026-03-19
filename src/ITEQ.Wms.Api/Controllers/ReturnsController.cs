using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using ITEQ.Wms.Infrastructure;
using ITEQ.Wms.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ITEQ.Wms.Api.Controllers
{
    /// <summary>
    /// Returns Management API — Handles customer returns, supplier defects, and replacements
    /// Supports full lifecycle: DRAFT → POSTED → RECEIVED
    /// </summary>
    [ApiController]
    [Route("api/wms/returns")]
    [Authorize]
    public class ReturnsController : ControllerBase
    {
        private readonly WmsDbContext _db;
        private readonly DocumentSequenceService _docSeq;
        private readonly PutawayRuleService _putawayRuleService;
        private readonly ILogger<ReturnsController> _logger;

        public ReturnsController(WmsDbContext db, DocumentSequenceService docSeq, PutawayRuleService putawayRuleService, ILogger<ReturnsController> logger)
        {
            _db = db;
            _docSeq = docSeq;
            _putawayRuleService = putawayRuleService;
            _logger = logger;
        }

        // ── RETURN REASONS ────────────────────────────────────────────────
        /// <summary>
        /// Get list of available return reasons (lookup table)
        /// </summary>
        [HttpGet("reasons")]
        public async Task<IActionResult> GetReasons([FromQuery] bool activeOnly = true)
        {
            try
            {
                var query = _db.ReturnReasons.AsQueryable();
                if (activeOnly) query = query.Where(r => r.IsActive);

                var reasons = await query
                    .OrderBy(r => r.Code)
                    .Select(r => new { r.Id, r.Code, r.Description, r.IsActive })
                    .ToListAsync();

                return Ok(reasons);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching return reasons");
                return StatusCode(500, new { error = "Failed to fetch return reasons", details = ex.Message });
            }
        }

        // ── LIST RETURNS ──────────────────────────────────────────────────
        /// <summary>
        /// List all returns with optional filters by warehouse, status, type
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> List(
            [FromQuery] Guid? warehouseId,
            [FromQuery] string? status,
            [FromQuery] string? returnType,
            [FromQuery] int skip = 0,
            [FromQuery] int take = 50)
        {
            try
            {
                var query = _db.ReturnHeaders
                    .Include(r => r.Lines)
                    .Include(r => r.AuditLogs)
                    .AsQueryable();

                if (warehouseId.HasValue)
                    query = query.Where(r => r.WarehouseId == warehouseId.Value);

                if (!string.IsNullOrEmpty(status))
                    query = query.Where(r => r.Status == status);

                if (!string.IsNullOrEmpty(returnType))
                    query = query.Where(r => r.ReturnType == returnType);

                var returns = await query
                    .OrderByDescending(r => r.CreatedAt)
                    .Skip(skip)
                    .Take(take)
                    .ToListAsync();

                return Ok(new { total = await query.CountAsync(), data = returns });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error listing returns");
                return StatusCode(500, new { error = "Failed to list returns", details = ex.Message });
            }
        }

        // ── GET SINGLE RETURN ──────────────────────────────────────────────
        /// <summary>
        /// Get a single return header with all lines and receipt data
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> Get(Guid id)
        {
            try
            {
                var returnHeader = await _db.ReturnHeaders
                    .Include(r => r.Lines).ThenInclude(l => l.ReceiptLines)
                    .Include(r => r.AuditLogs)
                    .FirstOrDefaultAsync(r => r.Id == id);

                if (returnHeader == null)
                    return NotFound(new { error = $"Return {id} not found" });

                return Ok(returnHeader);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching return {Id}", id);
                return StatusCode(500, new { error = "Failed to fetch return", details = ex.Message });
            }
        }

        // ── CREATE RETURN ──────────────────────────────────────────────────
        /// <summary>
        /// Create a new return header (Status = DRAFT)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateReturnRequest req)
        {
            if (req == null || string.IsNullOrEmpty(req.ReturnType) || req.WarehouseId == Guid.Empty)
                return BadRequest(new { error = "ReturnType and WarehouseId are required" });

            try
            {
                var returnNo = await _docSeq.NextAsync("RETURN");
                var user = User.Identity?.Name ?? "system";

                var returnHeader = new ReturnHeader
                {
                    Id = Guid.NewGuid(),
                    ReturnNo = returnNo,
                    WarehouseId = req.WarehouseId,
                    SalesOrderId = req.SalesOrderId,
                    PurchaseReceiptId = req.PurchaseReceiptId,
                    ReturnType = req.ReturnType, // CUSTOMER_RETURN, SUPPLIER_DEFECT, SUPPLIER_REPLACEMENT
                    ReturnReason = req.ReturnReason ?? string.Empty,
                    Status = "DRAFT",
                    Notes = req.Notes,
                    CreatedBy = user,
                    CreatedAt = DateTime.UtcNow
                };

                _db.ReturnHeaders.Add(returnHeader);
                await _db.SaveChangesAsync();

                // Create initial audit log
                _db.ReturnAuditLogs.Add(new ReturnAuditLog
                {
                    Id = Guid.NewGuid(),
                    ReturnHeaderId = returnHeader.Id,
                    Action = "CREATED",
                    PerformedBy = user,
                    PerformedAt = DateTime.UtcNow,
                    Notes = "Return header created"
                });
                await _db.SaveChangesAsync();

                _logger.LogInformation("Return created: {ReturnNo}", returnHeader.ReturnNo);
                return CreatedAtAction(nameof(Get), new { id = returnHeader.Id }, returnHeader);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating return");
                return StatusCode(500, new { error = "Failed to create return", details = ex.Message });
            }
        }

        // ── ADD RETURN LINES ────────────────────────────────────────────────
        /// <summary>
        /// Add line items to a return (Status must be DRAFT)
        /// </summary>
        [HttpPost("{id}/lines")]
        public async Task<IActionResult> AddLines(Guid id, [FromBody] List<AddReturnLineRequest> lineRequests)
        {
            if (lineRequests == null || lineRequests.Count == 0)
                return BadRequest(new { error = "At least one line item is required" });

            try
            {
                var returnHeader = await _db.ReturnHeaders
                    .Include(r => r.Lines)
                    .FirstOrDefaultAsync(r => r.Id == id);

                if (returnHeader == null)
                    return NotFound(new { error = $"Return {id} not found" });

                if (returnHeader.Status != "DRAFT")
                    return BadRequest(new { error = "Cannot add lines to a non-draft return" });

                foreach (var lineReq in lineRequests)
                {
                    // Validate product exists
                    var product = await _db.Products.FindAsync(lineReq.ProductId);
                    if (product == null)
                        return BadRequest(new { error = $"Product {lineReq.ProductId} not found" });

                    returnHeader.Lines.Add(new ReturnLine
                    {
                        Id = Guid.NewGuid(),
                        ReturnHeaderId = returnHeader.Id,
                        ProductId = lineReq.ProductId,
                        QtyExpected = lineReq.QtyExpected,
                        QtyReceived = 0,
                        LotNo = lineReq.LotNo,
                        SerialNo = lineReq.SerialNo,
                        Condition = lineReq.Condition ?? "Good",
                        Notes = lineReq.Notes
                    });
                }

                await _db.SaveChangesAsync();
                _logger.LogInformation("Added {Count} lines to return {ReturnId}", lineRequests.Count, id);

                return Ok(returnHeader);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding lines to return {Id}", id);
                return StatusCode(500, new { error = "Failed to add lines", details = ex.Message });
            }
        }

        // ── UPDATE RETURN STATUS ────────────────────────────────────────────
        /// <summary>
        /// Update return status (e.g., DRAFT → POSTED)
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateReturnStatusRequest req)
        {
            if (string.IsNullOrEmpty(req.Status))
                return BadRequest(new { error = "Status is required" });

            try
            {
                var returnHeader = await _db.ReturnHeaders
                    .FirstOrDefaultAsync(r => r.Id == id);

                if (returnHeader == null)
                    return NotFound(new { error = $"Return {id} not found" });

                // Validate status transition
                var allowedTransitions = new HashSet<(string, string)>
                {
                    ("DRAFT",  "POSTED"),
                    ("DRAFT",  "CANCELLED"),
                    ("POSTED", "CANCELLED"),
                };
                if (!allowedTransitions.Contains((returnHeader.Status, req.Status)))
                    return BadRequest(new {
                        error = $"Invalid status transition: {returnHeader.Status} → {req.Status}",
                        hint  = "RECEIVED status is set automatically when all items are received"
                    });

                var oldStatus = returnHeader.Status;
                returnHeader.Status = req.Status;
                await _db.SaveChangesAsync();

                // Create audit log
                var user = User.Identity?.Name ?? "system";
                _db.ReturnAuditLogs.Add(new ReturnAuditLog
                {
                    Id = Guid.NewGuid(),
                    ReturnHeaderId = returnHeader.Id,
                    Action = req.Status.ToUpper(),
                    PerformedBy = user,
                    PerformedAt = DateTime.UtcNow,
                    Notes = req.Notes
                });
                await _db.SaveChangesAsync();

                _logger.LogInformation("Return {ReturnNo} status updated: {OldStatus} → {NewStatus}",
                    returnHeader.ReturnNo, oldStatus, req.Status);

                return Ok(returnHeader);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating return status {Id}", id);
                return StatusCode(500, new { error = "Failed to update return", details = ex.Message });
            }
        }

        // ── CANCEL RETURN ──────────────────────────────────────────────────
        /// <summary>
        /// Cancel a return (only valid when Status is DRAFT)
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> CancelReturn(Guid id)
        {
            try
            {
                var user = User.Identity?.Name ?? "system";
                var returnHeader = await _db.ReturnHeaders.FindAsync(id);
                if (returnHeader == null) return NotFound(new { error = "Return not found" });
                if (returnHeader.Status != "DRAFT")
                    return BadRequest(new { error = "Only DRAFT returns can be cancelled" });

                returnHeader.Status = "CANCELLED";
                _db.ReturnAuditLogs.Add(new ReturnAuditLog
                {
                    Id             = Guid.NewGuid(),
                    ReturnHeaderId = returnHeader.Id,
                    Action         = "CANCELLED",
                    PerformedBy    = user,
                    PerformedAt    = DateTime.UtcNow,
                    Notes          = "Return cancelled via API"
                });
                await _db.SaveChangesAsync();
                return Ok(new { message = $"Return {returnHeader.ReturnNo} cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cancelling return {Id}", id);
                return StatusCode(500, new { error = "Failed to cancel return", details = ex.Message });
            }
        }

        // ── RECORD RECEIPT ──────────────────────────────────────────────────
        /// <summary>
        /// Record receipt of returned items into a bin (Status must be POSTED)
        /// </summary>
        [HttpPost("{id}/receive")]
        public async Task<IActionResult> ReceiveItems(Guid id, [FromBody] ReceiveReturnItemsRequest req)
        {
            if (req == null || req.Items == null || req.Items.Count == 0)
                return BadRequest(new { error = "At least one item must be received" });

            try
            {
                var returnHeader = await _db.ReturnHeaders
                    .Include(r => r.Lines)
                    .FirstOrDefaultAsync(r => r.Id == id);

                if (returnHeader == null)
                    return NotFound(new { error = $"Return {id} not found" });

                if (returnHeader.Status != "POSTED")
                    return BadRequest(new { error = "Return must be POSTED before receiving items" });

                var user = User.Identity?.Name ?? "system";

                foreach (var receiptReq in req.Items)
                {
                    var returnLine = await _db.ReturnLines
                        .FirstOrDefaultAsync(l => l.Id == receiptReq.ReturnLineId && l.ReturnHeaderId == id);

                    if (returnLine == null)
                        return BadRequest(new { error = $"Return line {receiptReq.ReturnLineId} not found in this return" });

                    // Validate bin exists
                    var bin = await _db.Bins.FindAsync(receiptReq.BinId);
                    if (bin == null)
                        return BadRequest(new { error = $"Bin {receiptReq.BinId} not found" });

                    // Create receipt line
                    var receiptLine = new ReturnReceiptLine
                    {
                        Id = Guid.NewGuid(),
                        ReturnLineId = receiptReq.ReturnLineId,
                        BinId = receiptReq.BinId,
                        QtyReceived = receiptReq.QtyReceived,
                        ReceivedAt = DateTime.UtcNow,
                        ReceivedBy = user
                    };

                    _db.ReturnReceiptLines.Add(receiptLine);
                    returnLine.QtyReceived += receiptReq.QtyReceived;
                }

                await _db.SaveChangesAsync();

                // Create audit log
                _db.ReturnAuditLogs.Add(new ReturnAuditLog
                {
                    Id = Guid.NewGuid(),
                    ReturnHeaderId = returnHeader.Id,
                    Action = "ITEMS_RECEIVED",
                    PerformedBy = user,
                    PerformedAt = DateTime.UtcNow,
                    Notes = $"Received {req.Items.Count} item(s)"
                });

                // Check if all items fully received
                var allReceived = returnHeader.Lines.All(l => l.QtyReceived >= l.QtyExpected);
                if (allReceived)
                {
                    returnHeader.Status = "RECEIVED";
                }

                await _db.SaveChangesAsync();

                // Non-blocking putaway suggestions — errors do not affect the receipt response
                try
                {
                    foreach (var receiptReq in req.Items)
                    {
                        var line = returnHeader.Lines.FirstOrDefault(l => l.Id == receiptReq.ReturnLineId);
                        if (line == null) continue;

                        var suggestion = await _putawayRuleService.SuggestBinAsync(
                            line.ProductId, returnHeader.WarehouseId, receiptReq.QtyReceived);

                        if (suggestion.IsSuccess)
                            await _putawayRuleService.LogPutawaySuggestionAsync(
                                Guid.NewGuid(), suggestion.SuggestedBinId, receiptReq.BinId,
                                accepted: suggestion.SuggestedBinId == receiptReq.BinId,
                                userId: user,
                                notes: $"Post-receipt suggestion for return {returnHeader.ReturnNo}");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Putaway suggestion failed for return {ReturnNo} — non-critical",
                        returnHeader.ReturnNo);
                    // Intentionally not rethrowing — receipt is already committed
                }

                _logger.LogInformation("Return {ReturnNo} received {ItemCount} items", returnHeader.ReturnNo, req.Items.Count);

                return Ok(returnHeader);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error receiving return items {Id}", id);
                return StatusCode(500, new { error = "Failed to receive items", details = ex.Message });
            }
        }

        // ── DTOs ───────────────────────────────────────────────────────────
        public class CreateReturnRequest
        {
            public Guid WarehouseId { get; set; }
            public Guid? SalesOrderId { get; set; }
            public Guid? PurchaseReceiptId { get; set; }
            public string ReturnType { get; set; } = string.Empty;
            public string? ReturnReason { get; set; }
            public string? Notes { get; set; }
        }

        public class AddReturnLineRequest
        {
            public Guid ProductId { get; set; }
            public decimal QtyExpected { get; set; }
            public string? LotNo { get; set; }
            public string? SerialNo { get; set; }
            public string? Condition { get; set; }
            public string? Notes { get; set; }
        }

        public class UpdateReturnStatusRequest
        {
            public string Status { get; set; } = string.Empty;
            public string? Notes { get; set; }
        }

        public class ReceiveReturnItemsRequest
        {
            public List<ReceiveReturnItemRequest> Items { get; set; } = new();
        }

        public class ReceiveReturnItemRequest
        {
            public Guid ReturnLineId { get; set; }
            public Guid BinId { get; set; }
            public decimal QtyReceived { get; set; }
        }
    }
}
