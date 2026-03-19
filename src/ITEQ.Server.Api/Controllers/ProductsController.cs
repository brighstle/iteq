using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ITEQ.Server.Infrastructure.Persistence;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Api.Models.DTOs;

namespace ITEQ.Server.Api.Controllers
{
    /// <summary>
    /// Products API Controller
    /// Manages CRUD operations for products in the iteq.products table
    /// </summary>
    [ApiController]
    [Route("api/products")]
    public class ProductsController : ControllerBase
    {
        private readonly ITEQDbContext _db;
        private readonly ILogger<ProductsController> _logger;

        public ProductsController(ITEQDbContext db, ILogger<ProductsController> logger)
        {
            _db = db;
            _logger = logger;
        }

        /// <summary>
        /// Get all products with optional search by sku, barcode, or name
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<List<ProductResponse>>> GetProducts(
            [FromQuery] string? sku,
            [FromQuery] string? barcode,
            [FromQuery] string? name,
            [FromQuery] bool? isActive)
        {
            try
            {
                var query = _db.POSProducts.AsQueryable();

                // Apply filters
                if (!string.IsNullOrWhiteSpace(sku))
                    query = query.Where(p => p.Sku.Contains(sku));

                if (!string.IsNullOrWhiteSpace(barcode))
                    query = query.Where(p => p.Barcode.Contains(barcode));

                if (!string.IsNullOrWhiteSpace(name))
                    query = query.Where(p => p.Name.Contains(name));

                if (isActive.HasValue)
                    query = query.Where(p => p.IsActive == isActive.Value);

                var products = await query
                    .OrderBy(p => p.Name)
                    .ToListAsync();

                var response = products.Select(MapToProductResponse).ToList();
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching products");
                return StatusCode(500, new { error = "Failed to fetch products", details = ex.Message });
            }
        }

        /// <summary>
        /// Fast barcode lookup — exact match, returns single active product.
        /// Designed for keyboard-wedge scanner: GET /api/products/barcode/{code}
        /// </summary>
        [HttpGet("barcode/{code}")]
        public async Task<ActionResult<ProductResponse>> GetByBarcode(string code)
        {
            try
            {
                var product = await _db.POSProducts
                    .FirstOrDefaultAsync(p => p.Barcode == code && p.IsActive);

                if (product == null)
                    return NotFound(new { error = $"No active product found for barcode '{code}'" });

                return Ok(MapToProductResponse(product));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Barcode lookup failed for {Barcode}", code);
                return StatusCode(500, new { error = "Barcode lookup failed" });
            }
        }

        /// <summary>
        /// Get a product by ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<ProductResponse>> GetProduct(long id)
        {
            try
            {
                var product = await _db.POSProducts.FindAsync(id);

                if (product == null)
                    return NotFound(new { error = $"Product with ID {id} not found" });

                return Ok(MapToProductResponse(product));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching product {ProductId}", id);
                return StatusCode(500, new { error = "Failed to fetch product", details = ex.Message });
            }
        }

        /// <summary>
        /// Get price levels for a product (Phase 1e: POS price level dropdown)
        /// Returns 3 price tiers: Regular, Wholesale, Retail
        /// </summary>
        [HttpGet("{id}/price-levels")]
        public async Task<ActionResult<List<PriceLevelDto>>> GetPriceLevels(long id)
        {
            try
            {
                var product = await _db.POSProducts.FindAsync(id);

                if (product == null)
                    return NotFound(new { error = $"Product with ID {id} not found" });

                var priceLevels = new List<PriceLevelDto>
                {
                    new PriceLevelDto
                    {
                        Level = "Regular Price",
                        Price = product.SellPrice
                    },
                    new PriceLevelDto
                    {
                        Level = "Wholesale",
                        Price = Math.Round(product.SellPrice * 0.85m, 2)  // 15% discount
                    },
                    new PriceLevelDto
                    {
                        Level = "Retail",
                        Price = Math.Round(product.SellPrice * 1.10m, 2)   // 10% markup
                    }
                };

                return Ok(priceLevels);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching price levels for product {ProductId}", id);
                return StatusCode(500, new { error = "Failed to fetch price levels", details = ex.Message });
            }
        }

        /// <summary>
        /// Create a new product
        /// </summary>
        [HttpPost]
        [Authorize]
        public async Task<ActionResult<ProductResponse>> CreateProduct([FromBody] CreateProductRequest request)
        {
            try
            {
                // Validate required fields
                if (string.IsNullOrWhiteSpace(request.Sku))
                    return BadRequest(new { error = "SKU is required" });

                if (string.IsNullOrWhiteSpace(request.Name))
                    return BadRequest(new { error = "Product name is required" });

                // Check for duplicate SKU
                var existingSku = await _db.POSProducts
                    .AnyAsync(p => p.Sku.ToLower() == request.Sku.ToLower());
                if (existingSku)
                    return BadRequest(new { error = "Product with this SKU already exists" });

                // Check for duplicate barcode if provided
                if (!string.IsNullOrWhiteSpace(request.Barcode))
                {
                    var existingBarcode = await _db.POSProducts
                        .AnyAsync(p => p.Barcode.ToLower() == request.Barcode.ToLower());
                    if (existingBarcode)
                        return BadRequest(new { error = "Product with this barcode already exists" });
                }
                else
                {
                    // Auto-generate a 13-digit EAN-style barcode from timestamp + random
                    var ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    request.Barcode = $"200{ts % 10_000_000_000:D10}";
                }

                var product = new POSProduct
                {
                    Sku = request.Sku,
                    Barcode = request.Barcode,
                    Name = request.Name,
                    Description = request.Description,
                    CostPrice = request.CostPrice,
                    SellPrice = request.SellPrice,
                    TaxRate = request.TaxRate,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                _db.POSProducts.Add(product);
                await _db.SaveChangesAsync();

                _logger.LogInformation("Product created: {ProductId} - {ProductName}", product.Id, product.Name);

                return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, MapToProductResponse(product));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating product");
                return StatusCode(500, new { error = "Failed to create product", details = ex.Message });
            }
        }

        /// <summary>
        /// Update an existing product
        /// </summary>
        [HttpPut("{id}")]
        [Authorize]
        public async Task<ActionResult<ProductResponse>> UpdateProduct(long id, [FromBody] UpdateProductRequest request)
        {
            try
            {
                var product = await _db.POSProducts.FindAsync(id);

                if (product == null)
                    return NotFound(new { error = $"Product with ID {id} not found" });

                // Check for duplicate SKU if changed
                if (!string.IsNullOrWhiteSpace(request.Sku) && request.Sku != product.Sku)
                {
                    var existingSku = await _db.POSProducts
                        .AnyAsync(p => p.Id != id && p.Sku.ToLower() == request.Sku.ToLower());
                    if (existingSku)
                        return BadRequest(new { error = "Another product with this SKU already exists" });
                    product.Sku = request.Sku;
                }

                // Check for duplicate barcode if changed
                if (!string.IsNullOrWhiteSpace(request.Barcode) && request.Barcode != product.Barcode)
                {
                    var existingBarcode = await _db.POSProducts
                        .AnyAsync(p => p.Id != id && p.Barcode.ToLower() == request.Barcode.ToLower());
                    if (existingBarcode)
                        return BadRequest(new { error = "Another product with this barcode already exists" });
                    product.Barcode = request.Barcode;
                }

                // Update fields
                if (!string.IsNullOrWhiteSpace(request.Name))
                    product.Name = request.Name;

                if (!string.IsNullOrWhiteSpace(request.Description))
                    product.Description = request.Description;

                if (request.CostPrice.HasValue)
                    product.CostPrice = request.CostPrice.Value;

                if (request.SellPrice.HasValue)
                    product.SellPrice = request.SellPrice.Value;

                if (request.TaxRate.HasValue)
                    product.TaxRate = request.TaxRate.Value;

                if (request.IsActive.HasValue)
                    product.IsActive = request.IsActive.Value;

                product.UpdatedAt = DateTime.UtcNow;

                _db.POSProducts.Update(product);
                await _db.SaveChangesAsync();

                _logger.LogInformation("Product updated: {ProductId}", id);

                return Ok(MapToProductResponse(product));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating product {ProductId}", id);
                return StatusCode(500, new { error = "Failed to update product", details = ex.Message });
            }
        }

        /// <summary>
        /// Delete a product (soft delete: set is_active=false)
        /// </summary>
        [HttpDelete("{id}")]
        [Authorize]
        public async Task<IActionResult> DeleteProduct(long id)
        {
            try
            {
                var product = await _db.POSProducts.FindAsync(id);

                if (product == null)
                    return NotFound(new { error = $"Product with ID {id} not found" });

                // Soft delete
                product.IsActive = false;
                product.UpdatedAt = DateTime.UtcNow;

                _db.POSProducts.Update(product);
                await _db.SaveChangesAsync();

                _logger.LogInformation("Product soft deleted: {ProductId}", id);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting product {ProductId}", id);
                return StatusCode(500, new { error = "Failed to delete product", details = ex.Message });
            }
        }

        private ProductResponse MapToProductResponse(POSProduct product)
        {
            return new ProductResponse
            {
                Id = product.Id,
                Sku = product.Sku,
                Barcode = product.Barcode,
                Name = product.Name,
                Description = product.Description,
                UnitOfMeasure = "PCS",
                CostPrice = product.CostPrice,
                SellPrice = product.SellPrice,
                TaxRate = product.TaxRate,
                IsActive = product.IsActive,
                CreatedAt = product.CreatedAt,
                UpdatedAt = product.UpdatedAt
            };
        }
    }

    public class PriceLevelDto
    {
        public string Level { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }
}
