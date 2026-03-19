using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ITEQ.Wms.Infrastructure;
using ITEQ.Wms.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace ITEQ.Wms.Api.Controllers
{
    /// <summary>
    /// Putaway Automation API — Intelligent bin assignment and putaway rule management
    /// Provides bin suggestions based on warehouse rules, zone capacity, and inventory rules
    /// All suggestions are advisory - warehouse staff make final placement decisions
    /// </summary>
    [ApiController]
    [Route("api/wms/putaway")]
    [Authorize]
    public class PutawayController : ControllerBase
    {
        private readonly WmsDbContext _db;
        private readonly PutawayRuleService _putawayRuleService;
        private readonly PutawayService _putawayService;
        private readonly ILogger<PutawayController> _logger;

        public PutawayController(
            WmsDbContext db,
            PutawayRuleService putawayRuleService,
            PutawayService putawayService,
            ILogger<PutawayController> logger)
        {
            _db = db;
            _putawayRuleService = putawayRuleService;
            _putawayService = putawayService;
            _logger = logger;
        }

        // ── BIN SUGGESTIONS ────────────────────────────────────────────────
        /// <summary>
        /// Get intelligent bin suggestion for a product and quantity
        /// Analyzes warehouse rules and bin capacity to recommend optimal placement
        /// </summary>
        [HttpGet("suggest-bin")]
        public async Task<IActionResult> SuggestBin(
            [FromQuery] Guid productId,
            [FromQuery] Guid warehouseId,
            [FromQuery] decimal quantity)
        {
            if (productId == Guid.Empty || warehouseId == Guid.Empty || quantity <= 0)
                return BadRequest(new { error = "ProductId, WarehouseId, and Quantity are required and must be valid" });

            try
            {
                var suggestion = await _putawayRuleService.SuggestBinAsync(productId, warehouseId, quantity);
                if (!suggestion.IsSuccess)
                    return Ok(suggestion); // Return with FallbackToManual = true

                _logger.LogInformation("Bin suggestion provided: Warehouse={WarehouseId} Product={ProductId} Bin={BinId}",
                    warehouseId, productId, suggestion.SuggestedBinId);

                return Ok(suggestion);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error suggesting bin");
                return StatusCode(500, new { error = "Failed to suggest bin", details = ex.Message });
            }
        }

        // ── ZONE ANALYSIS ──────────────────────────────────────────────────
        /// <summary>
        /// Get capacity and utilization stats for all zones in a warehouse
        /// Helps identify bottlenecks and plan warehouse layout adjustments
        /// </summary>
        [HttpGet("zones/{warehouseId}/capacity")]
        public async Task<IActionResult> GetZoneCapacities(Guid warehouseId)
        {
            if (warehouseId == Guid.Empty)
                return BadRequest(new { error = "WarehouseId is required" });

            try
            {
                var capacities = await _putawayRuleService.GetZoneCapacitiesAsync(warehouseId);

                return Ok(new
                {
                    warehouseId,
                    zones = capacities,
                    summary = new
                    {
                        totalZones = capacities.Count,
                        nearCapacity = capacities.FindAll(z => z.IsNearCapacity).Count,
                        totalCapacity = 0, // Calculate in response if needed
                        avgUtilization = 0
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching zone capacities");
                return StatusCode(500, new { error = "Failed to fetch zone capacities", details = ex.Message });
            }
        }

        // ── AVAILABLE BINS ────────────────────────────────────────────────
        /// <summary>
        /// Find all available bins in a warehouse sorted by utilization
        /// Used by warehouse staff to locate bins for manual putaway
        /// </summary>
        [HttpGet("available-bins")]
        public async Task<IActionResult> FindAvailableBins([FromQuery] Guid warehouseId)
        {
            if (warehouseId == Guid.Empty)
                return BadRequest(new { error = "WarehouseId is required" });

            try
            {
                var bins = await _putawayRuleService.FindAvailableBinsAsync(warehouseId);

                _logger.LogInformation("Found {BinCount} available bins in warehouse {WarehouseId}",
                    bins.Count, warehouseId);

                return Ok(new
                {
                    warehouseId,
                    availableBinCount = bins.Count,
                    bins
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error finding available bins");
                return StatusCode(500, new { error = "Failed to find available bins", details = ex.Message });
            }
        }

        // ── LOG PUTAWAY DECISION ────────────────────────────────────────────
        /// <summary>
        /// Log a putaway decision (accepted or overridden suggestion)
        /// Helps track automation effectiveness and tune rules
        /// </summary>
        [HttpPost("log-decision")]
        public async Task<IActionResult> LogPutawayDecision([FromBody] LogPutawayDecisionRequest req)
        {
            if (req == null || req.PutawayTaskId == Guid.Empty)
                return BadRequest(new { error = "PutawayTaskId is required" });

            try
            {
                var userId = User.Identity?.Name ?? "system";

                await _putawayRuleService.LogPutawaySuggestionAsync(
                    req.PutawayTaskId,
                    req.SuggestedBinId,
                    req.ActualBinId,
                    req.Accepted,
                    userId,
                    req.Notes
                );

                _logger.LogInformation(
                    "Logged putaway decision: Task={TaskId} Suggested={SuggestedBin} Actual={ActualBin} Accepted={Accepted}",
                    req.PutawayTaskId, req.SuggestedBinId, req.ActualBinId, req.Accepted);

                return Ok(new { message = "Putaway decision logged successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error logging putaway decision");
                return StatusCode(500, new { error = "Failed to log putaway decision", details = ex.Message });
            }
        }

        // ── AUTOMATION EFFECTIVENESS ────────────────────────────────────────
        /// <summary>
        /// Get statistics on putaway suggestion effectiveness
        /// Shows acceptance rate and recommendations for rule tuning
        /// </summary>
        [HttpGet("effectiveness")]
        public async Task<IActionResult> GetEffectivenessStats([FromQuery] int dayCount = 30)
        {
            if (dayCount <= 0) dayCount = 30;

            try
            {
                var stats = await _putawayRuleService.GetEffectivenessStatsAsync(dayCount);
                return Ok(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching effectiveness stats");
                return StatusCode(500, new { error = "Failed to fetch effectiveness stats", details = ex.Message });
            }
        }

        // ── DTOs ───────────────────────────────────────────────────────────
        public class LogPutawayDecisionRequest
        {
            public Guid PutawayTaskId { get; set; }
            public Guid? SuggestedBinId { get; set; }
            public Guid? ActualBinId { get; set; }
            public bool Accepted { get; set; }
            public string? Notes { get; set; }
        }
    }
}
