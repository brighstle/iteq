using ITEQ.Server.Api.Middleware;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using ITEQ.Server.Infrastructure.Persistence;
using Npgsql;
using Serilog;
using Serilog.Events;
using Microsoft.EntityFrameworkCore;

// Npgsql 6+ breaking change: DateTime with Kind=Local/Unspecified throws when saving to 'timestamp with time zone'.
// Enable legacy mode so any DateTime is accepted regardless of Kind (stored as-is, no timezone conversion).
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseWindowsService();

// Load config from ITEQ_CONFIG env var, then C:\ProgramData\ITEQ\server.json, then appsettings
var configPath = Environment.GetEnvironmentVariable("ITEQ_CONFIG")
    ?? "C:\\ProgramData\\ITEQ\\server.json";
ITEQServerConfig serverConfig;
if (File.Exists(configPath))
{
    var json = File.ReadAllText(configPath);
    serverConfig = System.Text.Json.JsonSerializer.Deserialize<ITEQServerConfig>(json) ?? new ITEQServerConfig();
}
else
{
    // Use connection string from appsettings.json
    var defaultConnection = builder.Configuration.GetConnectionString("DefaultConnection") 
        ?? "Host=localhost;Port=5432;Database=iteqdb;Username=postgres;Password=@Paulmaina1;Pooling=true;";
    serverConfig = new ITEQServerConfig { DbConnectionString = defaultConnection };
}
builder.Services.AddSingleton(serverConfig);


// Use Serilog for rolling file logging
var logPath = serverConfig.LogPath;
Directory.CreateDirectory(logPath);
var serilogLogger = new Serilog.LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File(Path.Combine(logPath, "iteq-api-.log"), rollingInterval: Serilog.RollingInterval.Day, retainedFileCountLimit: 10)
    .CreateLogger();
    // JWT config
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "iteq",
                ValidAudience = builder.Configuration["Jwt:Audience"] ?? "iteq-clients",
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"] ?? "ITEQ_PRODUCTION_SECRET_KEY_MUST_BE_32_CHARACTERS_OR_LONGER_2024_SECURITY!"))
            };
        });
    builder.Services.AddAuthorization();
builder.Logging.ClearProviders();
builder.Logging.AddSerilog(serilogLogger);



// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Database context
builder.Services.AddDbContext<ITEQDbContext>(options =>
    options.UseNpgsql(serverConfig.DbConnectionString));

// Inventory services
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.InventoryService>();
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.InventoryAdjustmentService>();

// WMS services
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.WmsService>();

// POS services
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.PosService>();

// HTTP Client for controllers
builder.Services.AddHttpClient();

// ERP services
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.ErpService>();

// Sync services (POS ↔ ERP bridge)
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.SyncService>();

// Inventory sync service (POS ↔ WMS coordination)
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.InventorySyncService>();

// Wave picking services
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.WaveService>();

// Bank recon services
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.BankReconService>();

// GL posting services
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.GLPostingService>();

// Pick/Pack/Dispatch services
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.PickPackDispatchService>();

// MPesa settlement services
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.MpesaSettlementService>();

// VAT services
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.VatService>();

// eTIMS outbox services
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.EtimsOutboxService>();

// Reservation and QC services
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.ReservationService>();
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.QcService>();

// QuickBooks import services
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.Imports.QuickBooksImportService>();

// Allow CSV uploads up to 100 MB (QuickBooks exports can be large)
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o =>
{
    o.MultipartBodyLengthLimit = 104_857_600; // 100 MB
});


var app = builder.Build();

// Structured error handling (must be early in pipeline)
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.ContentType = "application/json";
        var error = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
        var response = new { error = error?.Message ?? "An error occurred." };
        await context.Response.WriteAsJsonAsync(response);
    });
});

app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<PermissionMiddleware>();
app.UseMiddleware<AuditLogMiddleware>();

// Seed database on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ITEQDbContext>();
    db.Database.Migrate();  // Apply any pending migrations
    ITEQDbSeeder.Seed(db);
    ITEQ.Server.Infrastructure.Persistence.InventorySeeder.Seed(db);
    ITEQ.Server.Infrastructure.Persistence.PosProductSeeder.Seed(db);
    ITEQ.Server.Infrastructure.Persistence.RoleSeeder.Seed(db);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}



app.MapControllers();

// Health endpoint
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// Version endpoint
app.MapGet("/version", () =>
{
    var version = typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown";
    return Results.Ok(new { version });
});

// DB ping endpoint
app.MapGet("/db/ping", async () =>
{
    try
    {
        await using var conn = new Npgsql.NpgsqlConnection(serverConfig.DbConnectionString);
        await conn.OpenAsync();
        await using var cmd = new Npgsql.NpgsqlCommand("SELECT 1", conn);
        var result = await cmd.ExecuteScalarAsync();
        return Results.Ok(new { status = "ok", db = result });
    }
    catch (Exception ex)
    {
        return Results.Problem($"DB connection failed: {ex.Message}");
    }
});

app.Run($"http://localhost:{serverConfig.HttpPort}");

// Config class must be after all top-level statements
public class ITEQServerConfig
{
    public string DbConnectionString { get; set; } = "Host=localhost;Port=5432;Database=iteqdb;Username=postgres;Password=@Paulmaina1;Pooling=true;";
    public int HttpPort { get; set; } = 5401;
    public string LogPath { get; set; } = "C:\\ProgramData\\ITEQ\\Logs\\";
    // Add more config as needed
}
