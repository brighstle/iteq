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
    [Route("api/qc")]
    [Authorize]
    public class QcController : ControllerBase
    {
        private readonly QcService _qcService;

        public QcController(QcService qcService)
        {
            _qcService = qcService;
        }

        /// <summary>
        /// Create a QC inspection for incoming goods
        /// </summary>
        [HttpPost("inspections")]
        public async Task<ActionResult<QcInspection>> CreateInspection([FromBody] CreateInspectionRequest request)
        {
            try
            {
                var inspection = await _qcService.CreateInspectionAsync(
                    request.ReceiptId,
                    request.ProductId,
                    request.QuantityReceived,
                    request.BranchId,
                    request.InspectedBy);
                return CreatedAtAction(nameof(GetInspection), new { id = inspection.Id }, inspection);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Record QC inspection results (pass/fail with defects)
        /// </summary>
        [HttpPost("inspections/{inspectionId}/record-result")]
        public async Task<ActionResult<QcInspection>> RecordInspectionResult(
            Guid inspectionId,
            [FromBody] RecordResultRequest request)
        {
            try
            {
                var inspection = await _qcService.RecordInspectionResultAsync(
                    inspectionId,
                    request.QuantityAccepted,
                    request.Defects ?? new List<QcDefect>(),
                    request.Comments);
                return Ok(inspection);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Add defect record to an inspection
        /// </summary>
        [HttpPost("inspections/{inspectionId}/add-defect")]
        public async Task<ActionResult<QcDefect>> AddDefect(
            Guid inspectionId,
            [FromBody] AddDefectRequest request)
        {
            try
            {
                var defect = await _qcService.AddDefectAsync(
                    inspectionId,
                    request.DefectType,
                    request.Severity,
                    request.AffectedQty,
                    request.Description);
                return CreatedAtAction(nameof(GetInspection), new { id = inspectionId }, defect);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Approve QC inspection and accept goods to inventory
        /// </summary>
        [HttpPost("inspections/{inspectionId}/approve")]
        public async Task<ActionResult<QcApproval>> ApproveInspection(
            Guid inspectionId,
            [FromBody] ApproveInspectionRequest request)
        {
            try
            {
                var approval = await _qcService.ApproveInspectionAsync(
                    inspectionId,
                    request.ApprovedBy,
                    request.WarehouseId,
                    request.BinId);
                return Ok(approval);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Reject QC inspection
        /// </summary>
        [HttpPost("inspections/{inspectionId}/reject")]
        public async Task<ActionResult<QcApproval>> RejectInspection(
            Guid inspectionId,
            [FromBody] RejectInspectionRequest request)
        {
            try
            {
                var approval = await _qcService.RejectInspectionAsync(
                    inspectionId,
                    request.RejectedBy,
                    request.Remarks ?? string.Empty);
                return Ok(approval);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Upload QC documentation
        /// </summary>
        [HttpPost("inspections/{inspectionId}/upload-doc")]
        public async Task<ActionResult<QcDocumentation>> UploadDocumentation(
            Guid inspectionId,
            [FromBody] UploadDocumentationRequest request)
        {
            try
            {
                var doc = await _qcService.UploadDocumentationAsync(
                    inspectionId,
                    request.DocumentType,
                    request.FileUrl,
                    request.Notes);
                return CreatedAtAction(nameof(GetInspection), new { id = inspectionId }, doc);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get QC inspection with all details
        /// </summary>
        [HttpGet("inspections/{id}")]
        public async Task<ActionResult<QcInspection>> GetInspection(Guid id)
        {
            try
            {
                var inspection = await _qcService.GetInspectionAsync(id);
                if (inspection == null)
                    return NotFound(new { error = $"QC Inspection {id} not found" });
                return Ok(inspection);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get all pending QC inspections
        /// </summary>
        [HttpGet("pending")]
        public async Task<ActionResult<List<QcInspection>>> GetPendingInspections()
        {
            try
            {
                var inspections = await _qcService.GetPendingInspectionsAsync();
                return Ok(inspections);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }
    }

    // Request DTOs
    public class CreateInspectionRequest
    {
        public Guid ReceiptId { get; set; }
        public Guid ProductId { get; set; }
        public int QuantityReceived { get; set; }
        public Guid BranchId { get; set; }
        public string InspectedBy { get; set; } = string.Empty;
    }

    public class RecordResultRequest
    {
        public int QuantityAccepted { get; set; }
        public List<QcDefect>? Defects { get; set; }
        public string? Comments { get; set; }
    }

    public class AddDefectRequest
    {
        public string DefectType { get; set; } = string.Empty;
        public string Severity { get; set; } = "MINOR";
        public int AffectedQty { get; set; }
        public string? Description { get; set; }
    }

    public class ApproveInspectionRequest
    {
        public string ApprovedBy { get; set; } = string.Empty;
        public Guid WarehouseId { get; set; }
        public Guid BinId { get; set; }
    }

    public class RejectInspectionRequest
    {
        public string RejectedBy { get; set; } = string.Empty;
        public string? Remarks { get; set; }
    }

    public class UploadDocumentationRequest
    {
        public string DocumentType { get; set; } = string.Empty;
        public string FileUrl { get; set; } = string.Empty;
        public string? Notes { get; set; }
    }
}
