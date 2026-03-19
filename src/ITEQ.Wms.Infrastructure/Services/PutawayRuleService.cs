using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ITEQ.Wms.Infrastructure.Services
{
    /// <summary>
    /// Putaway rule engine for intelligent bin assignment.
    /// Suggests bins based on warehouse structure, zone types, and capacity.
    /// All suggestions are optional - manual putaway remains the primary flow.
    ///
    /// Phase 2A: Foundation methods for reporting and audit.
    /// Phase 2B: PutawayRule table and rules engine implementation.
    /// </summary>
    public class PutawayRuleService
    {
        private readonly WmsDbContext _db;
        private readonly ILogger<PutawayRuleService> _logger;

        public PutawayRuleService(WmsDbContext db, ILogger<PutawayRuleService> logger)
        {
            _db = db;
            _logger = logger;
        }

        /// <summary>
        /// Suggests the best available bin for a product.
        /// Phase 2D: Evaluates configured PutawayRules in priority order, then falls back to capacity-based selection.
        /// </summary>
        public async Task<PutawayBinSuggestionDto> SuggestBinAsync(
            Guid productId,
            Guid warehouseId,
            decimal quantity)
        {
            try
            {
                if (productId == Guid.Empty || warehouseId == Guid.Empty || quantity <= 0)
                {
                    return new PutawayBinSuggestionDto
                    {
                        IsSuccess = false,
                        Message = "Invalid parameters",
                        FallbackToManual = true
                    };
                }

                // Step 1: Check active PutawayRules in priority order
                var activeRules = await _db.PutawayRules
                    .Where(r => r.WarehouseId == warehouseId && r.IsActive)
                    .OrderByDescending(r => r.Priority)
                    .ToListAsync();

                foreach (var rule in activeRules)
                {
                    // Step 2: Find a zone assignment for this rule
                    var zoneAssignment = await _db.PutawayZoneAssignments
                        .Where(z => z.ZoneId == rule.SuggestedZoneId && z.IsActive)
                        .OrderByDescending(z => z.Priority)
                        .FirstOrDefaultAsync();

                    if (zoneAssignment == null) continue;

                    // Step 3: Find an available bin in the suggested zone
                    var suggestedBin = await _db.Bins
                        .Where(b => b.ZoneId == rule.SuggestedZoneId && !b.IsFrozen)
                        .Where(b => (b.CapacityQty ?? 0) > (b.MaxQty ?? 0))
                        .Where(b => ((b.CapacityQty ?? 0) - (b.MaxQty ?? 0)) >= quantity)
                        .OrderBy(b => (b.MaxQty ?? 0) / (decimal)(b.CapacityQty ?? 1)) // Lowest utilization first
                        .FirstOrDefaultAsync();

                    if (suggestedBin != null)
                    {
                        var zone = await _db.Zones.FindAsync(rule.SuggestedZoneId);
                        return new PutawayBinSuggestionDto
                        {
                            IsSuccess = true,
                            SuggestedBinId = suggestedBin.Id,
                            SuggestedBinCode = suggestedBin.Code,
                            AvailableCapacity = (suggestedBin.CapacityQty ?? 0) - (suggestedBin.MaxQty ?? 0),
                            FallbackToManual = false,
                            Reason = $"Rule: {rule.RuleName} (Priority {rule.Priority})",
                            ZoneName = zone?.Name ?? "Unknown",
                            RuleApplied = rule.RuleName
                        };
                    }
                }

                // Step 4: No rule matched - fall back to capacity-only bin selection
                var availableBins = await _db.Bins
                    .Where(b => b.WarehouseId == warehouseId && !b.IsFrozen)
                    .Where(b => (b.CapacityQty ?? 0) > (b.MaxQty ?? 0))
                    .Where(b => ((b.CapacityQty ?? 0) - (b.MaxQty ?? 0)) >= quantity)
                    .OrderBy(b => (b.MaxQty ?? 0) / (decimal)(b.CapacityQty ?? 1)) // Lowest utilization first
                    .FirstOrDefaultAsync();

                if (availableBins == null)
                {
                    return new PutawayBinSuggestionDto
                    {
                        IsSuccess = false,
                        Message = "No available bins with capacity",
                        FallbackToManual = true
                    };
                }

                var fallbackZone = await _db.Zones.FindAsync(availableBins.ZoneId);
                return new PutawayBinSuggestionDto
                {
                    IsSuccess = true,
                    SuggestedBinId = availableBins.Id,
                    SuggestedBinCode = availableBins.Code,
                    AvailableCapacity = (availableBins.CapacityQty ?? 0) - (availableBins.MaxQty ?? 0),
                    FallbackToManual = false,
                    Reason = "Suggested based on bin capacity (no matching rule)",
                    ZoneName = fallbackZone?.Name ?? "Unassigned",
                    RuleApplied = null
                };
            }
            catch (Exception ex)
            {
                _logger.LogError($"SuggestBin error: {ex.Message}");
                return new PutawayBinSuggestionDto
                {
                    IsSuccess = false,
                    Message = "Error suggesting bin",
                    FallbackToManual = true
                };
            }
        }

        /// <summary>
        /// Gets zone capacity information for a warehouse.
        /// Useful for identifying bottlenecks and planning warehouse layout.
        /// </summary>
        public async Task<List<ZoneCapacityDto>> GetZoneCapacitiesAsync(Guid warehouseId)
        {
            try
            {
                var zones = await _db.Zones
                    .Where(z => z.WarehouseId == warehouseId)
                    .ToListAsync();

                var capacities = new List<ZoneCapacityDto>();

                foreach (var zone in zones)
                {
                    var binCount = await _db.Bins
                        .CountAsync(b => b.ZoneId == zone.Id);

                    var totalCapacity = await _db.Bins
                        .Where(b => b.ZoneId == zone.Id)
                        .SumAsync(b => (decimal?)b.CapacityQty ?? 0);

                    var currentOccupancy = await _db.Bins
                        .Where(b => b.ZoneId == zone.Id)
                        .SumAsync(b => (decimal?)b.MaxQty ?? 0);

                    var utilization = totalCapacity > 0 ? (currentOccupancy / totalCapacity) * 100 : 0;

                    capacities.Add(new ZoneCapacityDto
                    {
                        ZoneId = zone.Id,
                        ZoneName = zone.Name,
                        ZoneType = zone.ZoneType,
                        BinCount = binCount,
                        TotalCapacity = (int)totalCapacity,
                        CurrentOccupancy = (int)currentOccupancy,
                        UtilizationPercent = utilization,
                        AvailableSpace = (int)(totalCapacity - currentOccupancy),
                        IsNearCapacity = utilization >= 80
                    });
                }

                return capacities;
            }
            catch (Exception ex)
            {
                _logger.LogError($"GetZoneCapacities error: {ex.Message}");
                return new List<ZoneCapacityDto>();
            }
        }

        /// <summary>
        /// Finds bins with available capacity in a warehouse.
        /// Phase 2D: Joins with Zone table to populate real zone names.
        /// </summary>
        public async Task<List<BinAvailabilityDto>> FindAvailableBinsAsync(Guid warehouseId)
        {
            try
            {
                var result = await (
                    from b in _db.Bins
                    where b.WarehouseId == warehouseId && !b.IsFrozen
                    join z in _db.Zones on b.ZoneId equals z.Id into zoneJoin
                    from zone in zoneJoin.DefaultIfEmpty()
                    select new BinAvailabilityDto
                    {
                        BinId = b.Id,
                        BinCode = b.Code,
                        ZoneName = zone != null ? zone.Name : "Unassigned",
                        ZoneType = zone != null ? zone.ZoneType : null,
                        TotalCapacity = (int)(b.CapacityQty ?? 0),
                        CurrentQuantity = (int)(b.MaxQty ?? 0),
                        AvailableCapacity = (int)((b.CapacityQty ?? 0) - (b.MaxQty ?? 0)),
                        IsPick = b.IsPickBin,
                        IsBulk = b.IsBulkBin,
                        MinQty = (int)b.MinQty,
                        MaxQty = (int?)(b.MaxQty ?? 0)
                    }
                ).OrderBy(b => b.CurrentQuantity / (decimal)(b.TotalCapacity > 0 ? b.TotalCapacity : 1))
                 .ToListAsync();

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError($"FindAvailableBins error: {ex.Message}");
                return new List<BinAvailabilityDto>();
            }
        }

        /// <summary>
        /// Logs a putaway decision (accepted or overridden) to audit trail and task log.
        /// Helps track automation effectiveness and rule tuning.
        /// </summary>
        public async Task LogPutawaySuggestionAsync(
            Guid putawayTaskId,
            Guid? suggestedBinId,
            Guid? actualBinId,
            bool accepted,
            string userId,
            string notes = null)
        {
            try
            {
                var auditLog = new WmsAuditLog
                {
                    Id = Guid.NewGuid(),
                    EntityType = "PUTAWAY_SUGGESTION",
                    EntityId = putawayTaskId,
                    Action = accepted ? "ACCEPTED" : "OVERRIDDEN",
                    OldValue = suggestedBinId?.ToString(),
                    NewValue = actualBinId?.ToString(),
                    PerformedBy = userId ?? "system",
                    PerformedAt = DateTime.UtcNow,
                    IpAddress = "0.0.0.0"
                };

                _db.AuditLogs.Add(auditLog);

                // Phase 2D: Also log to dedicated PutawayTaskLog table
                if (suggestedBinId.HasValue)
                {
                    var taskLog = new PutawayTaskLog
                    {
                        Id = Guid.NewGuid(),
                        PutawayTaskId = putawayTaskId,
                        SuggestedBinId = suggestedBinId.Value,
                        ActualBinId = actualBinId,
                        Status = accepted ? "COMPLETED" : "OVERRIDDEN",
                        AssignedAt = DateTime.UtcNow,
                        CompletedAt = accepted ? DateTime.UtcNow : null,
                        CompletedBy = userId ?? "system",
                        Notes = notes
                    };
                    _db.PutawayTaskLogs.Add(taskLog);
                }

                await _db.SaveChangesAsync();

                _logger.LogInformation(
                    $"Logged putaway: Task={putawayTaskId}, Suggested={suggestedBinId}, Actual={actualBinId}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"LogPutawaySuggestion failed: {ex.Message}");
                // Don't throw - audit failure shouldn't block putaway
            }
        }

        /// <summary>
        /// Gets statistics about putaway suggestions and acceptance rates.
        /// Useful for evaluating automation effectiveness.
        /// </summary>
        public async Task<PutawayEffectivenessDto> GetEffectivenessStatsAsync(int dayCount = 30)
        {
            try
            {
                var cutoffDate = DateTime.UtcNow.AddDays(-dayCount);

                var suggestions = await _db.AuditLogs
                    .Where(a => a.EntityType == "PUTAWAY_SUGGESTION" && a.PerformedAt >= cutoffDate)
                    .ToListAsync();

                var totalSuggestions = suggestions.Count();
                var accepted = suggestions.Where(s => s.Action == "ACCEPTED").Count();
                var overridden = suggestions.Where(s => s.Action == "OVERRIDDEN").Count();
                var acceptanceRate = totalSuggestions > 0 ? (accepted / (decimal)totalSuggestions) * 100 : 0m;

                return new PutawayEffectivenessDto
                {
                    Period = $"Last {dayCount} days",
                    TotalSuggestions = totalSuggestions,
                    AcceptedCount = accepted,
                    OverriddenCount = overridden,
                    AcceptanceRate = acceptanceRate,
                    Recommendation = totalSuggestions > 0 && acceptanceRate < 70m
                        ? "Putaway rules may need tuning"
                        : "Putaway rules are effective"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError($"GetEffectivenessStats error: {ex.Message}");
                return new PutawayEffectivenessDto { Period = $"Last {dayCount} days" };
            }
        }
    }

    public class PutawayBinSuggestionDto
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; } = string.Empty;
        public Guid? SuggestedBinId { get; set; }
        public string SuggestedBinCode { get; set; } = string.Empty;
        public bool FallbackToManual { get; set; }
        public decimal AvailableCapacity { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string? ZoneName { get; set; }
        public string? RuleApplied { get; set; }
    }

    public class ZoneCapacityDto
    {
        public Guid ZoneId { get; set; }
        public string ZoneName { get; set; } = string.Empty;
        public string ZoneType { get; set; } = string.Empty;
        public int BinCount { get; set; }
        public int TotalCapacity { get; set; }
        public int CurrentOccupancy { get; set; }
        public decimal UtilizationPercent { get; set; }
        public int AvailableSpace { get; set; }
        public bool IsNearCapacity { get; set; }
    }

    public class BinAvailabilityDto
    {
        public Guid BinId { get; set; }
        public string BinCode { get; set; } = string.Empty;
        public string ZoneName { get; set; } = string.Empty;
        public string ZoneType { get; set; } = string.Empty;
        public int TotalCapacity { get; set; }
        public int CurrentQuantity { get; set; }
        public int AvailableCapacity { get; set; }
        public bool IsPick { get; set; }
        public bool IsBulk { get; set; }
        public int MinQty { get; set; }
        public int? MaxQty { get; set; }
    }

    public class PutawayEffectivenessDto
    {
        public string Period { get; set; } = string.Empty;
        public int TotalSuggestions { get; set; }
        public int AcceptedCount { get; set; }
        public int OverriddenCount { get; set; }
        public decimal AcceptanceRate { get; set; }
        public string Recommendation { get; set; } = string.Empty;
    }
}
