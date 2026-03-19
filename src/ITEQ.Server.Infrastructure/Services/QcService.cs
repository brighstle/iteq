using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.Infrastructure.Services
{
    public class QcService
    {
        private readonly ITEQDbContext _db;

        public QcService(ITEQDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Create a QC inspection for incoming goods.
        /// </summary>
        public async Task<QcInspection> CreateInspectionAsync(
            Guid receiptId,
            Guid productId,
            int quantityReceived,
            Guid branchId,
            string inspectedBy)
        {
            var inspection = new QcInspection
            {
                Id = Guid.NewGuid(),
                ReceiptId = receiptId,
                ProductId = productId,
                QuantityReceived = quantityReceived,
                QuantityAccepted = 0,
                QuantityRejected = 0,
                Status = "PENDING",
                InspectionDate = DateTime.UtcNow,
                InspectedBy = inspectedBy,
                BranchId = branchId
            };

            await _db.QcInspections.AddAsync(inspection);
            await _db.SaveChangesAsync();
            return inspection;
        }

        /// <summary>
        /// Record QC inspection results (pass/fail with defects).
        /// </summary>
        public async Task<QcInspection> RecordInspectionResultAsync(
            Guid inspectionId,
            int quantityAccepted,
            List<QcDefect> defects,
            string? comments)
        {
            var inspection = await _db.QcInspections
                .Include(q => q.Defects)
                .FirstOrDefaultAsync(q => q.Id == inspectionId);

            if (inspection == null)
                throw new Exception($"QC Inspection {inspectionId} not found");

            inspection.QuantityAccepted = quantityAccepted;
            inspection.QuantityRejected = inspection.QuantityReceived - quantityAccepted;
            inspection.Comments = comments;

            // Add defects
            foreach (var defect in defects)
            {
                defect.QcInspectionId = inspectionId;
                defect.RecordedAt = DateTime.UtcNow;
                inspection.Defects.Add(defect);
            }

            // Determine status based on results
            if (inspection.QuantityRejected == 0)
            {
                inspection.Status = "PASSED";
            }
            else if (inspection.QuantityAccepted == 0)
            {
                inspection.Status = "FAILED";
            }
            else
            {
                inspection.Status = "PARTIAL";
            }

            _db.QcInspections.Update(inspection);
            await _db.SaveChangesAsync();
            return inspection;
        }

        /// <summary>
        /// Add defect record to an inspection.
        /// </summary>
        public async Task<QcDefect> AddDefectAsync(
            Guid inspectionId,
            string defectType,
            string severity,
            int affectedQty,
            string? description)
        {
            var inspection = await _db.QcInspections.FindAsync(inspectionId);
            if (inspection == null)
                throw new Exception($"QC Inspection {inspectionId} not found");

            var defect = new QcDefect
            {
                Id = Guid.NewGuid(),
                QcInspectionId = inspectionId,
                DefectType = defectType,
                Severity = severity,
                AffectedQty = affectedQty,
                Description = description,
                RecordedAt = DateTime.UtcNow
            };

            await _db.QcDefects.AddAsync(defect);
            await _db.SaveChangesAsync();
            return defect;
        }

        /// <summary>
        /// Approve QC inspection and accept goods to inventory.
        /// </summary>
        public async Task<QcApproval> ApproveInspectionAsync(
            Guid inspectionId,
            string approvedBy,
            Guid warehouseId,
            Guid binId)
        {
            var inspection = await _db.QcInspections.FindAsync(inspectionId);
            if (inspection == null)
                throw new Exception($"QC Inspection {inspectionId} not found");

            if (inspection.Status == "FAILED")
                throw new Exception("Cannot approve failed inspection. Create vendor credit instead.");

            // Create inventory entry for accepted quantity
            // Post stock ledger entry (QtyIn) to record received goods into warehouse
            if (inspection.QuantityAccepted > 0)
            {
                var previousBalance = await _db.StockLedgers
                    .Where(l => l.ProductId == inspection.ProductId && l.WarehouseId == warehouseId)
                    .SumAsync(l => l.QtyIn - l.QtyOut);

                var ledgerEntry = new StockLedger
                {
                    Id = Guid.NewGuid(),
                    ProductId = inspection.ProductId,
                    WarehouseId = warehouseId,
                    BinId = binId,
                    Date = DateTime.UtcNow,
                    QtyIn = inspection.QuantityAccepted,
                    QtyOut = 0,
                    Balance = previousBalance + inspection.QuantityAccepted,
                    BranchId = inspection.BranchId
                };

                _db.StockLedgers.Add(ledgerEntry);
            }

            // Record approval
            var approval = new QcApproval
            {
                Id = Guid.NewGuid(),
                QcInspectionId = inspectionId,
                ApprovedBy = approvedBy,
                ApprovedAt = DateTime.UtcNow,
                Decision = "APPROVED"
            };

            await _db.QcApprovals.AddAsync(approval);
            inspection.Status = "APPROVED";
            _db.QcInspections.Update(inspection);

            await _db.SaveChangesAsync();
            return approval;
        }

        /// <summary>
        /// Reject inspection and create vendor credit for rejected quantity.
        /// </summary>
        public async Task<QcApproval> RejectInspectionAsync(
            Guid inspectionId,
            string rejectedBy,
            string remarks)
        {
            var inspection = await _db.QcInspections.FindAsync(inspectionId);
            if (inspection == null)
                throw new Exception($"QC Inspection {inspectionId} not found");

            var approval = new QcApproval
            {
                Id = Guid.NewGuid(),
                QcInspectionId = inspectionId,
                ApprovedBy = rejectedBy,
                ApprovedAt = DateTime.UtcNow,
                Decision = "REJECTED",
                Remarks = remarks
            };

            await _db.QcApprovals.AddAsync(approval);
            inspection.Status = "REJECTED";
            _db.QcInspections.Update(inspection);

            await _db.SaveChangesAsync();
            return approval;
        }

        /// <summary>
        /// Upload QC documentation (photos, certificates, etc).
        /// </summary>
        public async Task<QcDocumentation> UploadDocumentationAsync(
            Guid inspectionId,
            string documentType,
            string fileUrl,
            string? notes)
        {
            var inspection = await _db.QcInspections.FindAsync(inspectionId);
            if (inspection == null)
                throw new Exception($"QC Inspection {inspectionId} not found");

            var doc = new QcDocumentation
            {
                Id = Guid.NewGuid(),
                QcInspectionId = inspectionId,
                DocumentType = documentType,
                FileUrl = fileUrl,
                Notes = notes,
                UploadedAt = DateTime.UtcNow
            };

            await _db.QcDocumentation.AddAsync(doc);
            await _db.SaveChangesAsync();
            return doc;
        }

        /// <summary>
        /// Get QC inspection with all details.
        /// </summary>
        public async Task<QcInspection?> GetInspectionAsync(Guid inspectionId)
        {
            return await _db.QcInspections
                .Include(q => q.Defects)
                .Include(q => q.Documentation)
                .FirstOrDefaultAsync(q => q.Id == inspectionId);
        }

        /// <summary>
        /// Get all pending QC inspections.
        /// </summary>
        public async Task<List<QcInspection>> GetPendingInspectionsAsync()
        {
            return await _db.QcInspections
                .Where(q => q.Status == "PENDING")
                .OrderBy(q => q.InspectionDate)
                .ToListAsync();
        }
    }
}
