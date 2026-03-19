using System;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using ITEQ.Wms.Infrastructure;
using ITEQ.Wms.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ITEQ.Wms.Tests
{
    /// <summary>
    /// Integration tests for PutawayRuleService.
    /// Tests the intelligent bin suggestion algorithm with rules engine, zone assignment,
    /// availability lookup, and audit logging.
    /// </summary>
    public class PutawayRuleServiceTests
    {
        private WmsDbContext GetDb()
        {
            var opts = new DbContextOptionsBuilder<WmsDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new WmsDbContext(opts);
        }

        private PutawayRuleService GetService(WmsDbContext db) =>
            new PutawayRuleService(db, NullLogger<PutawayRuleService>.Instance);

        // ---- Setup helpers ----

        private async Task<(Guid warehouseId, Guid zoneId, Guid binId)> SeedWarehouseZoneBin(
            WmsDbContext db, int capacity = 100, int maxQty = 20, bool isFrozen = false)
        {
            var warehouseId = Guid.NewGuid();
            var locationId = Guid.NewGuid();
            var zoneId = Guid.NewGuid();
            var binId = Guid.NewGuid();

            db.Locations.Add(new Location { Id = locationId, WarehouseId = warehouseId, Name = "L1" });
            db.Zones.Add(new Zone { Id = zoneId, WarehouseId = warehouseId, Name = "GENERAL", ZoneType = "GENERAL" });
            db.Bins.Add(new Bin
            {
                Id = binId,
                LocationId = locationId,
                WarehouseId = warehouseId,
                ZoneId = zoneId,
                Code = "BIN1",
                CapacityQty = capacity,
                MaxQty = maxQty,
                IsFrozen = isFrozen
            });

            await db.SaveChangesAsync();
            return (warehouseId, zoneId, binId);
        }

        // ---- Tests ----

        [Fact]
        public async Task SuggestBin_WithActiveRule_ReturnsBinWithRuleName()
        {
            // Arrange
            var db = GetDb();
            var (warehouseId, zoneId, binId) = await SeedWarehouseZoneBin(db);
            var ruleId = Guid.NewGuid();
            var assignmentId = Guid.NewGuid();

            db.PutawayRules.Add(new PutawayRule
            {
                Id = ruleId,
                WarehouseId = warehouseId,
                RuleName = "COLD_ZONE_RULE",
                SuggestedZoneId = zoneId,
                Priority = 10,
                IsActive = true
            });
            db.PutawayZoneAssignments.Add(new PutawayZoneAssignment
            {
                Id = assignmentId,
                ZoneId = zoneId,
                Priority = 5,
                IsActive = true
            });
            await db.SaveChangesAsync();

            var service = GetService(db);

            // Act
            var result = await service.SuggestBinAsync(Guid.NewGuid(), warehouseId, 10);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(binId, result.SuggestedBinId);
            Assert.Equal("COLD_ZONE_RULE", result.RuleApplied);
            Assert.Contains("COLD_ZONE_RULE", result.Reason);
        }

        [Fact]
        public async Task SuggestBin_HigherPriorityRuleWins()
        {
            // Arrange
            var db = GetDb();
            var (warehouseId1, zoneId1, binId1) = await SeedWarehouseZoneBin(db, capacity: 100, maxQty: 20);
            var locationId2 = Guid.NewGuid();
            var zoneId2 = Guid.NewGuid();
            var binId2 = Guid.NewGuid();

            db.Locations.Add(new Location { Id = locationId2, WarehouseId = warehouseId1, Name = "L2" });
            db.Zones.Add(new Zone { Id = zoneId2, WarehouseId = warehouseId1, Name = "HOT", ZoneType = "HOT" });
            db.Bins.Add(new Bin
            {
                Id = binId2,
                LocationId = locationId2,
                WarehouseId = warehouseId1,
                ZoneId = zoneId2,
                Code = "BIN2",
                CapacityQty = 100,
                MaxQty = 20
            });

            // Low-priority rule (zone 1)
            db.PutawayRules.Add(new PutawayRule
            {
                Id = Guid.NewGuid(),
                WarehouseId = warehouseId1,
                RuleName = "LOW_PRIORITY",
                SuggestedZoneId = zoneId1,
                Priority = 5,
                IsActive = true
            });
            db.PutawayZoneAssignments.Add(new PutawayZoneAssignment
            {
                Id = Guid.NewGuid(),
                ZoneId = zoneId1,
                Priority = 5,
                IsActive = true
            });

            // High-priority rule (zone 2)
            db.PutawayRules.Add(new PutawayRule
            {
                Id = Guid.NewGuid(),
                WarehouseId = warehouseId1,
                RuleName = "HIGH_PRIORITY",
                SuggestedZoneId = zoneId2,
                Priority = 10,
                IsActive = true
            });
            db.PutawayZoneAssignments.Add(new PutawayZoneAssignment
            {
                Id = Guid.NewGuid(),
                ZoneId = zoneId2,
                Priority = 5,
                IsActive = true
            });

            await db.SaveChangesAsync();
            var service = GetService(db);

            // Act
            var result = await service.SuggestBinAsync(Guid.NewGuid(), warehouseId1, 10);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(binId2, result.SuggestedBinId);
            Assert.Equal("HIGH_PRIORITY", result.RuleApplied);
        }

        [Fact]
        public async Task SuggestBin_RuleHasNoZoneAssignment_SkipsToCapacityFallback()
        {
            // Arrange
            var db = GetDb();
            var (warehouseId, zoneId, binId) = await SeedWarehouseZoneBin(db);

            // Rule exists but NO zone assignment for it
            db.PutawayRules.Add(new PutawayRule
            {
                Id = Guid.NewGuid(),
                WarehouseId = warehouseId,
                RuleName = "ORPHAN_RULE",
                SuggestedZoneId = zoneId,
                Priority = 10,
                IsActive = true
            });
            await db.SaveChangesAsync();

            var service = GetService(db);

            // Act
            var result = await service.SuggestBinAsync(Guid.NewGuid(), warehouseId, 10);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(binId, result.SuggestedBinId);
            Assert.Null(result.RuleApplied); // Fell back to capacity logic
        }

        [Fact]
        public async Task SuggestBin_AllRuleBinsFull_FallsBackToCapacityBin()
        {
            // Arrange
            var db = GetDb();
            var (warehouseId, zoneId, ruleBindId) = await SeedWarehouseZoneBin(db, capacity: 50, maxQty: 50); // Full

            // Add a separate bin with capacity (not in the rule zone)
            var locationId2 = Guid.NewGuid();
            var zoneId2 = Guid.NewGuid();
            var binId2 = Guid.NewGuid();

            db.Locations.Add(new Location { Id = locationId2, WarehouseId = warehouseId, Name = "L2" });
            db.Zones.Add(new Zone { Id = zoneId2, WarehouseId = warehouseId, Name = "FALLBACK", ZoneType = "GENERAL" });
            db.Bins.Add(new Bin
            {
                Id = binId2,
                LocationId = locationId2,
                WarehouseId = warehouseId,
                ZoneId = zoneId2,
                Code = "BIN2",
                CapacityQty = 100,
                MaxQty = 20
            });

            db.PutawayRules.Add(new PutawayRule
            {
                Id = Guid.NewGuid(),
                WarehouseId = warehouseId,
                RuleName = "FULL_ZONE_RULE",
                SuggestedZoneId = zoneId,
                Priority = 10,
                IsActive = true
            });
            db.PutawayZoneAssignments.Add(new PutawayZoneAssignment
            {
                Id = Guid.NewGuid(),
                ZoneId = zoneId,
                Priority = 5,
                IsActive = true
            });

            await db.SaveChangesAsync();
            var service = GetService(db);

            // Act
            var result = await service.SuggestBinAsync(Guid.NewGuid(), warehouseId, 10);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(binId2, result.SuggestedBinId);
            Assert.Null(result.RuleApplied); // Fallback bin, not rule
        }

        [Fact]
        public async Task SuggestBin_NoRulesAtAll_FallsBackToCapacityBin()
        {
            // Arrange
            var db = GetDb();
            var (warehouseId, zoneId, binId) = await SeedWarehouseZoneBin(db);
            // No rules seeded

            var service = GetService(db);

            // Act
            var result = await service.SuggestBinAsync(Guid.NewGuid(), warehouseId, 10);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(binId, result.SuggestedBinId);
            Assert.Null(result.RuleApplied);
            Assert.Contains("bin capacity", result.Reason);
        }

        [Fact]
        public async Task SuggestBin_AllBinsFrozen_ReturnsFallbackToManual()
        {
            // Arrange
            var db = GetDb();
            var (warehouseId, zoneId, binId) = await SeedWarehouseZoneBin(db, isFrozen: true);
            // No other bins, only frozen ones

            var service = GetService(db);

            // Act
            var result = await service.SuggestBinAsync(Guid.NewGuid(), warehouseId, 10);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.True(result.FallbackToManual);
            Assert.Equal("No available bins with capacity", result.Message);
        }

        [Fact]
        public async Task SuggestBin_InsufficientCapacity_BinIsSkipped()
        {
            // Arrange
            var db = GetDb();
            var (warehouseId, zoneId, binId) = await SeedWarehouseZoneBin(db, capacity: 100, maxQty: 95);
            // Only 5 units remaining, but requesting 10

            var service = GetService(db);

            // Act
            var result = await service.SuggestBinAsync(Guid.NewGuid(), warehouseId, 10);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.True(result.FallbackToManual);
        }

        [Fact]
        public async Task FindAvailableBins_BinInZone_PopulatesRealZoneName()
        {
            // Arrange
            var db = GetDb();
            var (warehouseId, zoneId, binId) = await SeedWarehouseZoneBin(db);

            // Update zone name
            var zone = await db.Zones.FindAsync(zoneId);
            zone.Name = "COLD_STORAGE";
            await db.SaveChangesAsync();

            var service = GetService(db);

            // Act
            var result = await service.FindAvailableBinsAsync(warehouseId);

            // Assert
            Assert.Single(result);
            Assert.Equal("COLD_STORAGE", result[0].ZoneName);
        }

        [Fact]
        public async Task FindAvailableBins_BinWithNoZone_ReturnsUnassigned()
        {
            // Arrange
            var db = GetDb();
            var warehouseId = Guid.NewGuid();
            var locationId = Guid.NewGuid();
            var binId = Guid.NewGuid();

            db.Locations.Add(new Location { Id = locationId, WarehouseId = warehouseId, Name = "L1" });
            db.Bins.Add(new Bin
            {
                Id = binId,
                LocationId = locationId,
                WarehouseId = warehouseId,
                ZoneId = null, // No zone
                Code = "UNZONED_BIN",
                CapacityQty = 100,
                MaxQty = 20
            });
            await db.SaveChangesAsync();

            var service = GetService(db);

            // Act
            var result = await service.FindAvailableBinsAsync(warehouseId);

            // Assert
            Assert.Single(result);
            Assert.Equal("Unassigned", result[0].ZoneName);
        }

        [Fact]
        public async Task LogPutawaySuggestion_WritesBothAuditLogAndTaskLog()
        {
            // Arrange
            var db = GetDb();
            var putawayTaskId = Guid.NewGuid();
            var suggestedBinId = Guid.NewGuid();
            var actualBinId = Guid.NewGuid();

            var service = GetService(db);

            // Act
            await service.LogPutawaySuggestionAsync(
                putawayTaskId,
                suggestedBinId,
                actualBinId,
                accepted: false,
                userId: "test_user",
                notes: "Test override");

            // Assert
            var auditLog = await db.AuditLogs
                .Where(a => a.EntityType == "PUTAWAY_SUGGESTION" && a.EntityId == putawayTaskId)
                .FirstOrDefaultAsync();
            Assert.NotNull(auditLog);
            Assert.Equal("OVERRIDDEN", auditLog.Action);
            Assert.Equal("test_user", auditLog.PerformedBy);

            var taskLog = await db.PutawayTaskLogs
                .Where(t => t.PutawayTaskId == putawayTaskId)
                .FirstOrDefaultAsync();
            Assert.NotNull(taskLog);
            Assert.Equal("OVERRIDDEN", taskLog.Status);
            Assert.Equal(suggestedBinId, taskLog.SuggestedBinId);
            Assert.Equal(actualBinId, taskLog.ActualBinId);
        }
    }
}
