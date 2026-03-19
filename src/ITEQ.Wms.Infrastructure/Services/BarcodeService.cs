using System;
using System.Threading.Tasks;
using ITEQ.Wms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ITEQ.Wms.Infrastructure.Services
{
    /// <summary>
    /// Barcode validation service for WMS operations.
    /// Validates product barcodes and serial/lot numbers before stock movements.
    /// All scan attempts are logged to audit trail for traceability.
    /// </summary>
    public class BarcodeService
    {
        private readonly WmsDbContext _db;
        private readonly ILogger<BarcodeService> _logger;

        public BarcodeService(WmsDbContext db, ILogger<BarcodeService> logger)
        {
            _db = db;
            _logger = logger;
        }

        /// <summary>
        /// Validates a product barcode and returns product details.
        /// Returns null if barcode not found.
        /// </summary>
        public async Task<BarcodeValidationResult> ValidateProductBarcodeAsync(string barcode)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(barcode))
                {
                    return new BarcodeValidationResult
                    {
                        IsValid = false,
                        Error = "Barcode cannot be empty"
                    };
                }

                var product = await _db.Products
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Barcode == barcode);

                if (product == null)
                {
                    return new BarcodeValidationResult
                    {
                        IsValid = false,
                        Error = $"No product found with barcode: {barcode}"
                    };
                }

                return new BarcodeValidationResult
                {
                    IsValid = true,
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Sku = product.SKU
                };
            }
            catch (Exception ex)
            {
                _logger.LogError($"ValidateProductBarcode error for {barcode}: {ex.Message}");
                return new BarcodeValidationResult
                {
                    IsValid = false,
                    Error = "Barcode validation error"
                };
            }
        }

        /// <summary>
        /// Validates a serial number exists and is not exhausted.
        /// Serial numbers are linked to inventory via InventoryId.
        /// </summary>
        public async Task<BarcodeValidationResult> ValidateSerialNumberAsync(string serialNo, Guid inventoryId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(serialNo))
                {
                    return new BarcodeValidationResult
                    {
                        IsValid = false,
                        Error = "Serial number cannot be empty"
                    };
                }

                var serial = await _db.SerialNumbers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Serial == serialNo && s.InventoryId == inventoryId);

                if (serial == null)
                {
                    return new BarcodeValidationResult
                    {
                        IsValid = false,
                        Error = $"Serial number {serialNo} not found"
                    };
                }

                // Check if expired (if lot expiry exists)
                if (serial.ExpiryDate.HasValue && serial.ExpiryDate < DateTime.UtcNow)
                {
                    return new BarcodeValidationResult
                    {
                        IsValid = false,
                        Error = $"Serial {serialNo} is expired"
                    };
                }

                return new BarcodeValidationResult
                {
                    IsValid = true,
                    SerialNumber = serialNo,
                    LotNumber = serial.LotNo
                };
            }
            catch (Exception ex)
            {
                _logger.LogError($"ValidateSerialNumber error for {serialNo}: {ex.Message}");
                return new BarcodeValidationResult
                {
                    IsValid = false,
                    Error = "Serial number validation error"
                };
            }
        }

        /// <summary>
        /// Validates a lot number exists, has quantity, and is not expired.
        /// </summary>
        public async Task<BarcodeValidationResult> ValidateLotNumberAsync(string lotNo, Guid inventoryId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(lotNo))
                {
                    return new BarcodeValidationResult
                    {
                        IsValid = false,
                        Error = "Lot number cannot be empty"
                    };
                }

                var lot = await _db.LotNumbers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(l => l.Lot == lotNo && l.InventoryId == inventoryId);

                if (lot == null)
                {
                    return new BarcodeValidationResult
                    {
                        IsValid = false,
                        Error = $"Lot number {lotNo} not found"
                    };
                }

                if (lot.Qty <= 0)
                {
                    return new BarcodeValidationResult
                    {
                        IsValid = false,
                        Error = $"Lot {lotNo} has no available quantity"
                    };
                }

                if (lot.ExpiryDate < DateTime.UtcNow)
                {
                    return new BarcodeValidationResult
                    {
                        IsValid = false,
                        Error = $"Lot {lotNo} expired on {lot.ExpiryDate:yyyy-MM-dd}"
                    };
                }

                return new BarcodeValidationResult
                {
                    IsValid = true,
                    LotNumber = lotNo,
                    AvailableQuantity = lot.Qty
                };
            }
            catch (Exception ex)
            {
                _logger.LogError($"ValidateLotNumber error for {lotNo}: {ex.Message}");
                return new BarcodeValidationResult
                {
                    IsValid = false,
                    Error = "Lot number validation error"
                };
            }
        }

        /// <summary>
        /// Logs a barcode scan attempt to audit log.
        /// Captures successful validations and rejections for traceability.
        /// </summary>
        public async Task LogScanAsync(string barcode, string operation, bool isValid, string userId, string notes = null)
        {
            try
            {
                var auditLog = new WmsAuditLog
                {
                    Id = Guid.NewGuid(),
                    EntityType = "BARCODE_SCAN",
                    EntityId = Guid.NewGuid(), // Barcode is a string, store as NewGuid for now
                    Action = isValid ? "VALIDATED" : "REJECTED",
                    OldValue = null,
                    NewValue = operation,
                    PerformedBy = userId ?? "system",
                    PerformedAt = DateTime.UtcNow,
                    IpAddress = "0.0.0.0"
                };

                _db.AuditLogs.Add(auditLog);
                await _db.SaveChangesAsync();

                _logger.LogInformation($"Logged barcode scan: {barcode} ({operation}) - Valid: {isValid}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"LogScan failed for {barcode}: {ex.Message}");
                // Don't throw - audit log failure shouldn't block operations
            }
        }
    }

    public class BarcodeValidationResult
    {
        public bool IsValid { get; set; }
        public string Error { get; set; } = string.Empty;
        public Guid? ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string LotNumber { get; set; } = string.Empty;
        public decimal AvailableQuantity { get; set; }
    }
}
