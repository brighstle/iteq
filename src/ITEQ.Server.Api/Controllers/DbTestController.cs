using Microsoft.AspNetCore.Mvc;
using ITEQ.Server.Infrastructure.Persistence;
using Npgsql;
using Microsoft.EntityFrameworkCore;

namespace ITEQ.Server.Api.Controllers
{
    /// <summary>
    /// Database connectivity test endpoints.
    /// These endpoints verify that the API can successfully connect to and query the PostgreSQL database.
    /// 
    /// How to use:
    /// 1. Ensure PostgreSQL is running on localhost:5432
    /// 2. Update appsettings.json with correct database credentials
    /// 3. Run: dotnet run
    /// 4. Open Swagger: http://localhost:5401/swagger/index.html
    /// 5. Test the /api/dbtest/ping and /api/dbtest/stores endpoints
    /// 
    /// Optional: If using migrations:
    ///   dotnet ef migrations add InitPostgres
    ///   dotnet ef database update
    /// </summary>
    // [ApiController]
    // [Route("api/dbtest")]
    // Temporarily disabled - has compile-time errors
    /*
    [ApiController]
    [Route("api/dbtest")]
    public class DbTestController : ControllerBase
    {
        private readonly ITEQDbContext _db;
        private readonly ILogger<DbTestController> _logger;
        private readonly IConfiguration _config;

        public DbTestController(ITEQDbContext db, ILogger<DbTestController> logger, IConfiguration config)
        {
            _db = db;
            _logger = logger;
            _config = config;
        }

        /// <summary>
        /// Returns the current server time from the database.
        /// This endpoint tests basic database connectivity.
        /// </summary>
        /// <returns>
        /// A response object containing:
        /// - ok: true if connection succeeds
        /// - serverTime: Current database server time (UTC)
        /// </returns>
        [HttpGet("ping")]
        public async Task<IActionResult> Ping()
        {
            try
            {
                _logger.LogInformation("DbTestController: Testing database connectivity with PING endpoint");

                // Create a connection using the connection string from config
                var connectionString = _config.GetConnectionString("DefaultConnection") 
                    ?? throw new InvalidOperationException("DefaultConnection not found in configuration");

                await using var connection = new NpgsqlConnection(connectionString);
                await connection.OpenAsync();
                await using var cmd = new NpgsqlCommand("SELECT NOW()", connection);
                var serverTime = await cmd.ExecuteScalarAsync() as DateTime?;

                _logger.LogInformation("DbTestController: PING successful. Server time: {ServerTime}", serverTime);

                return Ok(new
                {
                    ok = true,
                    serverTime = serverTime
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DbTestController: PING failed with error: {ErrorMessage}", ex.Message);
                return StatusCode(500, new
                {
                    ok = false,
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Returns all stores from the iteq.stores table, ordered by ID.
        /// This endpoint tests the ability to query actual data from the database.
        /// </summary>
        /// <returns>
        /// A list of store records with id, code, and name fields.
        /// </returns>
        [HttpGet("stores")]
        public async Task<IActionResult> GetStores()
        {
            try
            {
                _logger.LogInformation("DbTestController: Fetching stores from database");

                var stores = await _db.Stores
                    .FromSql($"SELECT id, code, name FROM iteq.stores ORDER BY id")
                    .ToListAsync();

                _logger.LogInformation("DbTestController: Successfully retrieved {StoreCount} stores", stores.Count);

                return Ok(new
                {
                    ok = true,
                    count = stores.Count,
                    data = stores
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DbTestController: GetStores failed with error: {ErrorMessage}", ex.Message);
                return StatusCode(500, new
                {
                    ok = false,
                    error = ex.Message
                });
            }
        }
    }
    */
}
