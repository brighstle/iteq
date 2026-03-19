using System;
using System.Collections.Generic;

namespace ITEQ.Server.Domain.Entities
{
    /// <summary>
    /// Quality Control Inspection for goods receipt.
    /// Tracks QC inspection results, defects, and approval status.
    /// </summary>
    public class QcInspection
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid ReceiptId { get; set; }  // Reference to goods receipt
        public Guid ProductId { get; set; }
        public int QuantityReceived { get; set; }
        public int QuantityAccepted { get; set; }
        public int QuantityRejected { get; set; }
        public string Status { get; set; } = "PENDING";  // PENDING, PASSED, FAILED, PARTIAL
        public DateTime InspectionDate { get; set; }
        public string InspectedBy { get; set; } = string.Empty;
        public string? Comments { get; set; }
        public Guid BranchId { get; set; }

        public ICollection<QcDefect> Defects { get; set; } = new List<QcDefect>();
        public ICollection<QcDocumentation> Documentation { get; set; } = new List<QcDocumentation>();
    }

    /// <summary>
    /// QC Defect Log - records specific defects found during inspection.
    /// </summary>
    public class QcDefect
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid QcInspectionId { get; set; }
        public string DefectType { get; set; } = string.Empty;  // e.g., "DAMAGED", "MISSING_SERIAL", "EXPIRED_DATE"
        public string Severity { get; set; } = "MINOR";  // MINOR, MAJOR, CRITICAL
        public int AffectedQty { get; set; }
        public string? Description { get; set; }
        public DateTime RecordedAt { get; set; }

        public QcInspection? QcInspection { get; set; }
    }

    /// <summary>
    /// QC Documentation - attachments for inspection records (photos, test results, etc).
    /// </summary>
    public class QcDocumentation
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid QcInspectionId { get; set; }
        public string DocumentType { get; set; } = string.Empty;  // e.g., "PHOTO", "TEST_RESULT", "CERTIFICATE"
        public string FileUrl { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public DateTime UploadedAt { get; set; }

        public QcInspection? QcInspection { get; set; }
    }

    /// <summary>
    /// QC Approval Log - records approvals/rejections by supervisors.
    /// </summary>
    public class QcApproval
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid QcInspectionId { get; set; }
        public string ApprovedBy { get; set; } = string.Empty;
        public DateTime ApprovedAt { get; set; }
        public string Decision { get; set; } = string.Empty;  // APPROVED, REJECTED, HOLD_FOR_VENDOR_CREDIT
        public string? Remarks { get; set; }
    }
}
