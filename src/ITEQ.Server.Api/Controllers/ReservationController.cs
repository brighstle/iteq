using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ITEQ.Server.Infrastructure.Services;
using ITEQ.Server.Domain.Entities;

namespace ITEQ.Server.Api.Controllers
{
    [ApiController]
    [Route("api/reservations")]
    [Authorize]
    public class ReservationController : ControllerBase
    {
        private readonly ReservationService _reservationService;

        public ReservationController(ReservationService reservationService)
        {
            _reservationService = reservationService;
        }

        /// <summary>
        /// Reserve stock for a single product in a sales order
        /// </summary>
        [HttpPost("reserve")]
        public async Task<ActionResult<List<Reservation>>> ReserveStock([FromBody] ReserveStockRequest request)
        {
            try
            {
                var reservations = await _reservationService.ReserveStockAsync(
                    request.SalesOrderId,
                    request.ProductId,
                    request.Quantity);
                return Ok(reservations);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Reserve all items in a sales order
        /// </summary>
        [HttpPost("reserve-order/{salesOrderId}")]
        public async Task<ActionResult> ReserveOrder(Guid salesOrderId)
        {
            try
            {
                await _reservationService.ReserveOrderAsync(salesOrderId);
                return Ok(new { message = $"Reserved stock for order {salesOrderId}" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Mark reservations as picked when wave pick is confirmed
        /// </summary>
        [HttpPost("mark-picked")]
        public async Task<ActionResult> MarkAsPicked([FromBody] MarkPickedRequest request)
        {
            try
            {
                await _reservationService.MarkAsPickedAsync(request.ProductId, request.Quantity);
                return Ok(new { message = "Reservations marked as picked" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Release all reservations for a sales order (cancel/refund)
        /// </summary>
        [HttpPost("release-order/{salesOrderId}")]
        public async Task<ActionResult> ReleaseOrder(Guid salesOrderId)
        {
            try
            {
                await _reservationService.ReleaseOrderReservationsAsync(salesOrderId);
                return Ok(new { message = $"Released reservations for order {salesOrderId}" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get available stock (on-hand minus reserved)
        /// </summary>
        [HttpGet("available/{productId}")]
        public async Task<ActionResult<AvailableStockResponse>> GetAvailableStock(Guid productId)
        {
            try
            {
                var availableQty = await _reservationService.GetAvailableStockAsync(productId);
                return Ok(new AvailableStockResponse { ProductId = productId, AvailableQty = availableQty });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get all reservations for a sales order
        /// </summary>
        [HttpGet("order/{salesOrderId}")]
        public async Task<ActionResult<List<Reservation>>> GetOrderReservations(Guid salesOrderId)
        {
            try
            {
                var reservations = await _reservationService.GetOrderReservationsAsync(salesOrderId);
                return Ok(reservations);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }
    }

    public class ReserveStockRequest
    {
        public Guid SalesOrderId { get; set; }
        public Guid ProductId { get; set; }
        public int Quantity { get; set; }
    }

    public class MarkPickedRequest
    {
        public Guid ProductId { get; set; }
        public int Quantity { get; set; }
    }

    public class AvailableStockResponse
    {
        public Guid ProductId { get; set; }
        public int AvailableQty { get; set; }
    }
}
