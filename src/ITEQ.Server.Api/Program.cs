using ITEQ.Server.Api.Middleware;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Serilog;
using System.Text;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

if (OperatingSystem.IsWindows())
{
    builder.Host.UseWindowsService();
}

var configPath = Environment.GetEnvironmentVariable("ITEQ_CONFIG")
    ?? (OperatingSystem.IsWindows()
        ? @"C:\ProgramData\ITEQ\server.json"
        : "/etc/iteq/server.json");

ITEQServerConfig serverConfig;
if (File.Exists(configPath))
{
    var json = File.ReadAllText(configPath);
    serverConfig = System.Text.Json.JsonSerializer.Deserialize<ITEQServerConfig>(json) ?? new ITEQServerConfig();
}
else
{
    var defaultConnection = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Host=localhost;Port=5432;Database=iteqdb;Username=postgres;Password=@Paulmaina1;Pooling=true;";

    serverConfig = new ITEQServerConfig
    {
        DbConnectionString = defaultConnection
    };
}

builder.Services.AddSingleton(serverConfig);

Directory.CreateDirectory(serverConfig.LogPath);

var serilogLogger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File(
        Path.Combine(serverConfig.LogPath, "iteq-api-.log"),
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 10)
    .CreateLogger();

builder.Logging.ClearProviders();
builder.Logging.AddSerilog(serilogLogger);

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
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(
                    builder.Configuration["Jwt:Key"]
                    ?? "ITEQ_PRODUCTION_SECRET_KEY_MUST_BE_32_CHARACTERS_OR_LONGER_2024_SECURITY!"))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<ITEQDbContext>(options =>
    options.UseNpgsql(serverConfig.DbConnectionString));

builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.InventoryService>();
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.InventoryAdjustmentService>();
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.WmsService>();
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.PosService>();
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.ErpService>();
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.SyncService>();
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.InventorySyncService>();
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.WaveService>();
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.BankReconService>();
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.GLPostingService>();
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.PickPackDispatchService>();
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.MpesaSettlementService>();
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.VatService>();
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.EtimsOutboxService>();
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.ReservationService>();
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.QcService>();
builder.Services.AddScoped<ITEQ.Server.Infrastructure.Services.Imports.QuickBooksImportService>();
builder.Services.AddHttpClient();

builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o =>
{
    o.MultipartBodyLengthLimit = 104_857_600;
});

var app = builder.Build();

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

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<PermissionMiddleware>();
app.UseMiddleware<AuditLogMiddleware>();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
    var db = services.GetRequiredService<ITEQDbContext>();

    try
    {
        db.Database.Migrate();
        await StartupDbRepair.RunAsync(db, logger);

        // SafeSeed(logger, "ITEQDbSeeder", () => ITEQDbSeeder.Seed(db));
        // SafeSeed(logger, "RoleSeeder", () => ITEQ.Server.Infrastructure.Persistence.RoleSeeder.Seed(db));

        // Intentionally disabled until product schema is aligned
        // SafeSeed(logger, "PosProductSeeder", () => ITEQ.Server.Infrastructure.Persistence.PosProductSeeder.Seed(db));
        // SafeSeed(logger, "InventorySeeder", () => ITEQ.Server.Infrastructure.Persistence.InventorySeeder.Seed(db));

        logger.LogInformation("Startup migration and minimal seeding completed.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Startup initialization failed.");
    }
}

app.MapControllers();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/version", () =>
{
    var version = typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown";
    return Results.Ok(new { version });
});

app.MapGet("/db/ping", async () =>
{
    try
    {
        await using var conn = new NpgsqlConnection(serverConfig.DbConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT 1", conn);
        var result = await cmd.ExecuteScalarAsync();
        return Results.Ok(new { status = "ok", db = result });
    }
    catch (Exception ex)
    {
        return Results.Problem($"DB connection failed: {ex.Message}");
    }
});

app.Run($"http://0.0.0.0:{serverConfig.HttpPort}");

static void SafeSeed(Microsoft.Extensions.Logging.ILogger logger, string name, Action action)
{
    try
    {
        action();
        logger.LogInformation("{Seeder} completed.", name);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "{Seeder} failed.", name);
    }
}

internal static class StartupDbRepair
{
    public static async Task RunAsync(ITEQDbContext db, Microsoft.Extensions.Logging.ILogger logger)
    {
        await db.Database.ExecuteSqlRawAsync(@"SET search_path TO public;");

        await db.Database.ExecuteSqlRawAsync(@"
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM information_schema.tables
        WHERE table_schema = 'public' AND table_name = 'SystemSettings'
    ) THEN
        CREATE TABLE public.""SystemSettings"" (
            ""Id"" integer GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
            ""SettingKey"" text NOT NULL,
            ""SettingValue"" text NOT NULL,
            ""Group"" text NOT NULL,
            ""CreatedAt"" timestamp without time zone NOT NULL,
            ""UpdatedAt"" timestamp without time zone NULL
        );
    END IF;
END $$;
");

        await db.Database.ExecuteSqlRawAsync(@"
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM information_schema.tables
        WHERE table_schema = 'public' AND table_name = 'Products'
    ) THEN
        CREATE TABLE public.""Products"" (
            ""Id"" uuid NOT NULL PRIMARY KEY,
            ""Sku"" text NOT NULL DEFAULT '',
            ""Name"" text NOT NULL DEFAULT '',
            ""IsActive"" boolean NOT NULL DEFAULT true
        );
    END IF;
END $$;
");

        await db.Database.ExecuteSqlRawAsync(@"
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public' AND table_name = 'Products' AND column_name = 'Barcode'
    ) THEN
        ALTER TABLE public.""Products"" ADD COLUMN ""Barcode"" text NOT NULL DEFAULT '';
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public' AND table_name = 'Products' AND column_name = 'Brand'
    ) THEN
        ALTER TABLE public.""Products"" ADD COLUMN ""Brand"" text NOT NULL DEFAULT '';
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public' AND table_name = 'Products' AND column_name = 'Category'
    ) THEN
        ALTER TABLE public.""Products"" ADD COLUMN ""Category"" text NOT NULL DEFAULT '';
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public' AND table_name = 'Products' AND column_name = 'CostPrice'
    ) THEN
        ALTER TABLE public.""Products"" ADD COLUMN ""CostPrice"" numeric NOT NULL DEFAULT 0;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public' AND table_name = 'Products' AND column_name = 'Description'
    ) THEN
        ALTER TABLE public.""Products"" ADD COLUMN ""Description"" text NOT NULL DEFAULT '';
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public' AND table_name = 'Products' AND column_name = 'SellPrice'
    ) THEN
        ALTER TABLE public.""Products"" ADD COLUMN ""SellPrice"" numeric NOT NULL DEFAULT 0;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public' AND table_name = 'Products' AND column_name = 'Unit'
    ) THEN
        ALTER TABLE public.""Products"" ADD COLUMN ""Unit"" text NOT NULL DEFAULT '';
    END IF;
END $$;
");

        logger.LogInformation("Startup DB repair completed.");
    }
}

public class ITEQServerConfig
{
    public string DbConnectionString { get; set; } =
        "Host=localhost;Port=5432;Database=iteqdb;Username=postgres;Password=@Paulmaina1;Pooling=true;";

    public int HttpPort { get; set; } = 5401;

    public string LogPath { get; set; } =
        OperatingSystem.IsWindows()
            ? @"C:\ProgramData\ITEQ\Logs\"
            : "/var/log/iteq/";
}
