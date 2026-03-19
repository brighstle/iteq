using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ITEQ.Wms.Domain.Entities;
using ITEQ.Wms.Infrastructure.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ITEQ.Wms.Api.Controllers
{
    [ApiController]
    [Route("api/wms/deliveries")]
    [Authorize]
    public class DeliveriesController : ControllerBase
    {
        private readonly DeliveryConfirmationService _deliveryService;

        public DeliveriesController(DeliveryConfirmationService deliveryService)
        {
            _deliveryService = deliveryService;
        }

        /// <summary>
        /// Create delivery confirmation for a loading sheet
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateDeliveryConfirmation([FromBody] CreateDeliveryRequest req)
        {
            if (req.LoadingSheetId == Guid.Empty)
                return BadRequest(new { error = "LoadingSheetId is required" });

            try
            {
                var confirmation = await _deliveryService.CreateDeliveryConfirmationAsync(
                    req.LoadingSheetId,
                    User.FindFirst("sub")?.Value ?? "System");

                return CreatedAtAction(nameof(GetDeliveryConfirmation),
                    new { id = confirmation.Id }, confirmation);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get delivery confirmation by ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetDeliveryConfirmation(Guid id)
        {
            var confirmation = await _deliveryService.GetDeliveryConfirmationAsync(id);
            if (confirmation == null)
                return NotFound();

            return Ok(confirmation);
        }

        /// <summary>
        /// Get delivery confirmations by loading sheet
        /// </summary>
        [HttpGet("by-loading-sheet/{loadingSheetId}")]
        public async Task<IActionResult> GetByLoadingSheet(Guid loadingSheetId)
        {
            var confirmations = await _deliveryService.GetByLoadingSheetAsync(loadingSheetId);
            return Ok(confirmations);
        }

        /// <summary>
        /// List delivery confirmations with filters
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> ListDeliveries(
            [FromQuery] string? status = null,
            [FromQuery] DateTime? dateFrom = null,
            [FromQuery] DateTime? dateTo = null,
            [FromQuery] int limit = 100)
        {
            var confirmations = await _deliveryService.ListDeliveryConfirmationsAsync(
                status, dateFrom, dateTo, limit);

            return Ok(new { count = confirmations.Count, data = confirmations });
        }

        /// <summary>
        /// Confirm delivery with signature and line items
        /// </summary>
        [HttpPost("{id}/confirm")]
        public async Task<IActionResult> ConfirmDelivery(Guid id, [FromBody] ConfirmDeliveryRequest req)
        {
            if (req == null)
                return BadRequest(new { error = "Request body required" });

            try
            {
                var lineConfirmations = new List<DeliveryLineConfirmation>();
                if (req.LineConfirmations?.Count > 0)
                {
                    foreach (var line in req.LineConfirmations)
                    {
                        lineConfirmations.Add(new DeliveryLineConfirmation
                        {
                            PackageLineId = line.PackageLineId,
                            QtyExpected = line.QtyExpected,
                            QtyDelivered = line.QtyDelivered,
                            Condition = line.Condition,
                            Notes = line.Notes
                        });
                    }
                }

                var confirmation = await _deliveryService.ConfirmDeliveryAsync(
                    id,
                    User.FindFirst("sub")?.Value ?? "System",
                    req.SignatureData,
                    req.PhotoUrl,
                    req.DeliveryNotes,
                    lineConfirmations);

                return Ok(confirmation);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Record delivery exception (partial, refused, rescheduled, etc.)
        /// </summary>
        [HttpPost("{id}/exception")]
        public async Task<IActionResult> RecordException(Guid id, [FromBody] RecordExceptionRequest req)
        {
            if (string.IsNullOrWhiteSpace(req?.ExceptionCode))
                return BadRequest(new { error = "ExceptionCode is required" });

            try
            {
                var confirmation = await _deliveryService.RecordDeliveryExceptionAsync(
                    id,
                    req.ExceptionCode,
                    req.Reason ?? "No reason provided",
                    User.FindFirst("sub")?.Value ?? "System",
                    req.QtyAffected);

                return Ok(confirmation);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get open delivery exceptions
        /// </summary>
        [HttpGet("exceptions/open")]
        public async Task<IActionResult> GetOpenExceptions()
        {
            var exceptions = await _deliveryService.GetOpenExceptionsAsync();
            return Ok(new { count = exceptions.Count, data = exceptions });
        }

        /// <summary>
        /// Resolve delivery exception
        /// </summary>
        [HttpPost("exceptions/{exceptionId}/resolve")]
        public async Task<IActionResult> ResolveException(Guid exceptionId, [FromBody] ResolveExceptionRequest req)
        {
            if (string.IsNullOrWhiteSpace(req?.ResolutionRequired))
                return BadRequest(new { error = "ResolutionRequired is required" });

            try
            {
                var exception = await _deliveryService.ResolveExceptionAsync(
                    exceptionId,
                    req.ResolutionRequired,
                    req.Notes);

                return Ok(exception);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        // ============ ROUTE & DRIVER VIEWS ============

        /// <summary>
        /// Get deliveries by route code
        /// </summary>
        [HttpGet("by-route/{routeCode}")]
        public async Task<IActionResult> GetByRoute(string routeCode, [FromQuery] DateTime? deliveryDate = null)
        {
            var deliveries = await _deliveryService.GetDeliveriesByRouteAsync(routeCode, deliveryDate);
            return Ok(new { count = deliveries.Count, data = deliveries });
        }

        /// <summary>
        /// Get deliveries assigned to a driver
        /// </summary>
        [HttpGet("by-driver/{driverId}")]
        public async Task<IActionResult> GetByDriver(Guid driverId, [FromQuery] DateTime? deliveryDate = null)
        {
            var deliveries = await _deliveryService.GetDeliveriesByDriverAsync(driverId, deliveryDate);
            return Ok(new { count = deliveries.Count, data = deliveries });
        }

        /// <summary>
        /// Get all deliveries with driver and vehicle assignment
        /// </summary>
        [HttpGet("with-assignment")]
        public async Task<IActionResult> GetWithAssignment(
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null,
            [FromQuery] string? status = null)
        {
            var deliveries = await _deliveryService.GetDeliveriesWithAssignmentAsync(fromDate, toDate, status);
            return Ok(new { count = deliveries.Count, data = deliveries });
        }

        /// <summary>
        /// Assign driver and vehicle to delivery
        /// </summary>
        [HttpPost("{id}/assign")]
        public async Task<IActionResult> AssignDelivery(Guid id, [FromBody] AssignDeliveryRequest req)
        {
            try
            {
                var confirmation = await _deliveryService.AssignDeliveryAsync(
                    id,
                    req.DriverId,
                    req.VehicleId,
                    req.ScheduledDeliveryDate);

                return Ok(confirmation);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get all active drivers
        /// </summary>
        [HttpGet("drivers/active")]
        public async Task<IActionResult> GetActiveDrivers()
        {
            var drivers = await _deliveryService.GetActiveDriversAsync();
            return Ok(new { count = drivers.Count, data = drivers });
        }

        /// <summary>
        /// Get all active vehicles
        /// </summary>
        [HttpGet("vehicles/active")]
        public async Task<IActionResult> GetActiveVehicles()
        {
            var vehicles = await _deliveryService.GetActiveVehiclesAsync();
            return Ok(new { count = vehicles.Count, data = vehicles });
        }
    }

    // ============ DTOs ============

    public class CreateDeliveryRequest
    {
        public Guid LoadingSheetId { get; set; }
    }

    public class ConfirmDeliveryRequest
    {
        public string? SignatureData { get; set; } // Base64
        public string? PhotoUrl { get; set; }
        public string? DeliveryNotes { get; set; }
        public List<DeliveryLineRequest>? LineConfirmations { get; set; }
    }

    public class DeliveryLineRequest
    {
        public Guid PackageLineId { get; set; }
        public decimal QtyExpected { get; set; }
        public decimal QtyDelivered { get; set; }
        public string? Condition { get; set; } // Good, Damaged, Missing
        public string? Notes { get; set; }
    }

    public class RecordExceptionRequest
    {
        public string ExceptionCode { get; set; } = string.Empty;
        public string? Reason { get; set; }
        public decimal? QtyAffected { get; set; }
    }

    public class ResolveExceptionRequest
    {
        public string ResolutionRequired { get; set; } = string.Empty;
        public string? Notes { get; set; }
    }

    public class AssignDeliveryRequest
    {
        public Guid? DriverId { get; set; }
        public Guid? VehicleId { get; set; }
        public DateTime? ScheduledDeliveryDate { get; set; }
    }
}
