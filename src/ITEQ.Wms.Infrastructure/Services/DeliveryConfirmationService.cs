using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Wms.Infrastructure.Services
{
    public class DeliveryConfirmationService
    {
        private readonly WmsDbContext _db;

        public DeliveryConfirmationService(WmsDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Create delivery confirmation for a loading sheet
        /// </summary>
        public async Task<DeliveryConfirmation> CreateDeliveryConfirmationAsync(
            Guid loadingSheetId,
            string createdBy)
        {
            var sheet = await _db.LoadingSheets
                .Include(s => s.Packages)
                .FirstOrDefaultAsync(s => s.Id == loadingSheetId);

            if (sheet == null)
                throw new Exception("Loading sheet not found");

            if (sheet.Status != "Dispatched")
                throw new Exception("Only dispatched loading sheets can have delivery confirmations");

            // Get package IDs and load their lines
            var packageIds = sheet.Packages.Select(p => p.PackageId).ToList();
            var packageLines = await _db.PackageLines
                .Where(l => packageIds.Contains(l.PackageId))
                .ToListAsync();

            var confirmation = new DeliveryConfirmation
            {
                Id = Guid.NewGuid(),
                LoadingSheetId = loadingSheetId,
                ConfirmationNo = await GenerateConfirmationNumberAsync(),
                Status = "PENDING",
                QtyExpected = packageLines.Sum(l => l.Qty),
                CreatedAt = DateTime.UtcNow,
                CreatedBy = createdBy
            };

            await _db.DeliveryConfirmations.AddAsync(confirmation);
            await _db.SaveChangesAsync();
            return confirmation;
        }

        /// <summary>
        /// Confirm delivery with signature and line items
        /// </summary>
        public async Task<DeliveryConfirmation> ConfirmDeliveryAsync(
            Guid confirmationId,
            string confirmedBy,
            string? signatureData = null,
            string? photoUrl = null,
            string? deliveryNotes = null,
            List<DeliveryLineConfirmation>? lineConfirmations = null)
        {
            var confirmation = await _db.DeliveryConfirmations
                .Include(d => d.LineConfirmations)
                .FirstOrDefaultAsync(d => d.Id == confirmationId);

            if (confirmation == null)
                throw new Exception("Delivery confirmation not found");

            // Add line confirmations
            if (lineConfirmations?.Any() == true)
            {
                foreach (var lineConf in lineConfirmations)
                {
                    lineConf.Id = Guid.NewGuid();
                    lineConf.DeliveryConfirmationId = confirmationId;
                    await _db.DeliveryLineConfirmations.AddAsync(lineConf);
                }

                var totalQtyDelivered = lineConfirmations.Sum(l => l.QtyDelivered);
                confirmation.QtyDelivered = totalQtyDelivered;

                // Check if partial delivery
                if (totalQtyDelivered < confirmation.QtyExpected)
                {
                    confirmation.Status = "PARTIAL";
                    await CreateDeliveryExceptionAsync(
                        confirmationId,
                        "PARTIAL_DELIVERY",
                        $"Delivered {totalQtyDelivered} of {confirmation.QtyExpected} units",
                        confirmation.QtyExpected - totalQtyDelivered);
                }
                else
                {
                    confirmation.Status = "CONFIRMED";
                }
            }
            else
            {
                confirmation.Status = "CONFIRMED";
                confirmation.QtyDelivered = confirmation.QtyExpected;
            }

            confirmation.ConfirmedAt = DateTime.UtcNow;
            confirmation.ConfirmedBy = confirmedBy;
            confirmation.SignatureData = signatureData;
            confirmation.PhotoUrl = photoUrl;
            confirmation.DeliveryNotes = deliveryNotes;
            confirmation.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return confirmation;
        }

        /// <summary>
        /// Record delivery exception (partial, refused, rescheduled, etc.)
        /// </summary>
        public async Task<DeliveryConfirmation> RecordDeliveryExceptionAsync(
            Guid confirmationId,
            string exceptionCode,
            string reason,
            string handledBy,
            decimal? qtyAffected = null)
        {
            var confirmation = await _db.DeliveryConfirmations
                .FirstOrDefaultAsync(d => d.Id == confirmationId);

            if (confirmation == null)
                throw new Exception("Delivery confirmation not found");

            // Map exception codes to status
            var statusMap = new Dictionary<string, string>
            {
                { "PARTIAL_DELIVERY", "PARTIAL" },
                { "REFUSED", "REFUSED" },
                { "RESCHEDULED", "RESCHEDULED" },
                { "DAMAGED_IN_TRANSIT", "EXCEPTION" }
            };

            confirmation.Status = statusMap.TryGetValue(exceptionCode, out var status) ? status : "EXCEPTION";
            confirmation.ExceptionCode = exceptionCode;
            confirmation.ExceptionReason = reason;
            confirmation.ExceptionAt = DateTime.UtcNow;
            confirmation.ExceptionHandledBy = handledBy;
            confirmation.UpdatedAt = DateTime.UtcNow;

            await CreateDeliveryExceptionAsync(confirmationId, exceptionCode, reason, qtyAffected);

            await _db.SaveChangesAsync();
            return confirmation;
        }

        /// <summary>
        /// Get delivery confirmation with all details
        /// </summary>
        public async Task<DeliveryConfirmation?> GetDeliveryConfirmationAsync(Guid confirmationId)
        {
            return await _db.DeliveryConfirmations
                .Include(d => d.LoadingSheet)
                .Include(d => d.LineConfirmations)
                .Include(d => d.Exceptions)
                .FirstOrDefaultAsync(d => d.Id == confirmationId);
        }

        /// <summary>
        /// Get delivery confirmations by loading sheet
        /// </summary>
        public async Task<List<DeliveryConfirmation>> GetByLoadingSheetAsync(Guid loadingSheetId)
        {
            return await _db.DeliveryConfirmations
                .Where(d => d.LoadingSheetId == loadingSheetId)
                .Include(d => d.LineConfirmations)
                .Include(d => d.Exceptions)
                .OrderByDescending(d => d.CreatedAt)
                .ToListAsync();
        }

        /// <summary>
        /// List delivery confirmations with filters
        /// </summary>
        public async Task<List<DeliveryConfirmation>> ListDeliveryConfirmationsAsync(
            string? status = null,
            DateTime? dateFrom = null,
            DateTime? dateTo = null,
            int limit = 100)
        {
            var query = _db.DeliveryConfirmations
                .Include(d => d.LoadingSheet)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(d => d.Status == status);

            if (dateFrom.HasValue)
                query = query.Where(d => d.CreatedAt >= dateFrom);

            if (dateTo.HasValue)
                query = query.Where(d => d.CreatedAt <= dateTo);

            return await query
                .OrderByDescending(d => d.CreatedAt)
                .Take(limit)
                .ToListAsync();
        }

        /// <summary>
        /// Get open delivery exceptions
        /// </summary>
        public async Task<List<DeliveryException>> GetOpenExceptionsAsync()
        {
            return await _db.DeliveryExceptions
                .Where(d => d.Status == "OPEN")
                .Include(d => d.DeliveryConfirmation)
                .OrderByDescending(d => d.ReportedAt)
                .ToListAsync();
        }

        /// <summary>
        /// Resolve delivery exception
        /// </summary>
        public async Task<DeliveryException> ResolveExceptionAsync(
            Guid exceptionId,
            string resolutionRequired,
            string? notes = null)
        {
            var exception = await _db.DeliveryExceptions.FindAsync(exceptionId);
            if (exception == null)
                throw new Exception("Exception not found");

            exception.Status = "RESOLVED";
            exception.ResolutionRequired = resolutionRequired;
            exception.Notes = notes ?? exception.Notes;
            exception.ResolvedAt = DateTime.UtcNow.ToString("O");

            await _db.SaveChangesAsync();
            return exception;
        }

        /// <summary>
        /// Get deliveries grouped by route code
        /// </summary>
        public async Task<List<DeliveryConfirmation>> GetDeliveriesByRouteAsync(
            string routeCode,
            DateTime? deliveryDate = null)
        {
            var query = _db.DeliveryConfirmations
                .Where(d => d.RouteCode == routeCode);

            if (deliveryDate.HasValue)
                query = query.Where(d => d.ScheduledDeliveryDate.HasValue &&
                    d.ScheduledDeliveryDate.Value.Date == deliveryDate.Value.Date);

            return await query
                .Include(d => d.Driver)
                .Include(d => d.Vehicle)
                .Include(d => d.LineConfirmations)
                .OrderBy(d => d.CreatedAt)
                .ToListAsync();
        }

        /// <summary>
        /// Get deliveries grouped by driver
        /// </summary>
        public async Task<List<DeliveryConfirmation>> GetDeliveriesByDriverAsync(
            Guid driverId,
            DateTime? deliveryDate = null)
        {
            var query = _db.DeliveryConfirmations
                .Where(d => d.DriverId == driverId);

            if (deliveryDate.HasValue)
                query = query.Where(d => d.ScheduledDeliveryDate.HasValue &&
                    d.ScheduledDeliveryDate.Value.Date == deliveryDate.Value.Date);

            return await query
                .Include(d => d.LoadingSheet)
                .Include(d => d.Vehicle)
                .Include(d => d.LineConfirmations)
                .OrderBy(d => d.ScheduledDeliveryDate ?? d.CreatedAt)
                .ToListAsync();
        }

        /// <summary>
        /// Get deliveries with driver and vehicle assignment
        /// </summary>
        public async Task<List<DeliveryConfirmation>> GetDeliveriesWithAssignmentAsync(
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? status = null)
        {
            var query = _db.DeliveryConfirmations.AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(d => d.CreatedAt.Date >= fromDate.Value.Date);

            if (toDate.HasValue)
                query = query.Where(d => d.CreatedAt.Date <= toDate.Value.Date);

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(d => d.Status == status);

            return await query
                .Include(d => d.Driver)
                .Include(d => d.Vehicle)
                .Include(d => d.LoadingSheet)
                .OrderByDescending(d => d.CreatedAt)
                .ToListAsync();
        }

        /// <summary>
        /// Assign driver and vehicle to delivery confirmation
        /// </summary>
        public async Task<DeliveryConfirmation> AssignDeliveryAsync(
            Guid confirmationId,
            Guid? driverId,
            Guid? vehicleId,
            DateTime? scheduledDeliveryDate)
        {
            var confirmation = await _db.DeliveryConfirmations.FindAsync(confirmationId);
            if (confirmation == null)
                throw new Exception("Delivery confirmation not found");

            if (driverId.HasValue)
            {
                var driver = await _db.Drivers.FindAsync(driverId);
                if (driver == null)
                    throw new Exception("Driver not found");
                confirmation.DriverId = driverId;
            }

            if (vehicleId.HasValue)
            {
                var vehicle = await _db.Vehicles.FindAsync(vehicleId);
                if (vehicle == null)
                    throw new Exception("Vehicle not found");
                confirmation.VehicleId = vehicleId;
            }

            confirmation.ScheduledDeliveryDate = scheduledDeliveryDate;
            confirmation.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return confirmation;
        }

        /// <summary>
        /// Get all active drivers
        /// </summary>
        public async Task<List<Driver>> GetActiveDriversAsync()
        {
            return await _db.Drivers
                .Where(d => d.IsActive)
                .OrderBy(d => d.FirstName)
                .ThenBy(d => d.LastName)
                .ToListAsync();
        }

        /// <summary>
        /// Get all active vehicles
        /// </summary>
        public async Task<List<Vehicle>> GetActiveVehiclesAsync()
        {
            return await _db.Vehicles
                .Where(v => v.IsActive)
                .OrderBy(v => v.RegistrationNumber)
                .ToListAsync();
        }

        // ============ PRIVATE HELPERS ============

        private async Task CreateDeliveryExceptionAsync(
            Guid confirmationId,
            string exceptionCode,
            string description,
            decimal? qtyAffected = null)
        {
            var exception = new DeliveryException
            {
                Id = Guid.NewGuid(),
                DeliveryConfirmationId = confirmationId,
                ExceptionCode = exceptionCode,
                Description = description,
                QtyAffected = qtyAffected,
                Status = "OPEN",
                ReportedAt = DateTime.UtcNow
            };

            await _db.DeliveryExceptions.AddAsync(exception);
        }

        private async Task<string> GenerateConfirmationNumberAsync()
        {
            var today = DateTime.UtcNow.ToString("yyyyMMdd");
            var count = await _db.DeliveryConfirmations
                .Where(d => d.ConfirmationNo.StartsWith("DC-" + today))
                .CountAsync();

            return $"DC-{today}-{count + 1:D4}";
        }
    }
}
