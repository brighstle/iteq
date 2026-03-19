using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using ITEQ.Wms.Infrastructure;
using ITEQ.Wms.Infrastructure.Services;

namespace ITEQ.Wms.Api
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddControllers();

            // WMS DbContext — PostgreSQL
            var wmsConn = Configuration.GetConnectionString("WmsDb")
                ?? "Host=localhost;Database=iteq_wms;Username=iteq;Password=iteq";
            services.AddDbContext<WmsDbContext>(options =>
                options.UseNpgsql(wmsConn));

            // Server DbContext — PostgreSQL (required for stock ledger posting from WMS services)
            var serverConn = Configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Database=iteqdb;Username=postgres;Password=@Paulmaina1;Pooling=true;";
            services.AddDbContext<ITEQ.Server.Infrastructure.Persistence.ITEQDbContext>(options =>
                options.UseNpgsql(serverConn));

            // Admin DbContext — PostgreSQL (was incorrectly using SqlServer)
            var adminConn = Configuration.GetConnectionString("AdminDb")
                ?? "Host=localhost;Database=iteq_admin;Username=iteq;Password=iteq";
            services.AddDbContext<ITEQ.Admin.Infrastructure.AdminDbContext>(options =>
                options.UseNpgsql(adminConn));

            // Accounting DbContext — PostgreSQL (required by LoadingSheetsController)
            var accountingConn = Configuration.GetConnectionString("AccountingDb")
                ?? "Host=localhost;Database=iteq_accounting;Username=iteq;Password=iteq";
            services.AddDbContext<ITEQ.Accounting.Infrastructure.AccountingDbContext>(options =>
                options.UseNpgsql(accountingConn));

            // WMS services — injected via DI instead of manually new'd in controllers
            services.AddScoped<WavePlannerService>();
            services.AddScoped<WavePickingService>();
            services.AddScoped<PackingService>();
            services.AddScoped<LoadingSheetService>();
            services.AddScoped<DocumentSequenceService>();
            services.AddScoped<InventoryService>();
            services.AddScoped<PutawayService>();
            services.AddScoped<ReservationService>();
            services.AddScoped<StockCountService>();
            services.AddScoped<ReplenishmentService>();
            services.AddScoped<BarcodeService>();
            services.AddScoped<PutawayRuleService>();

            // Order fulfillment services (Delivery Confirmation + GL Posting + Invoice Creation)
            services.AddScoped<DeliveryConfirmationService>();
            services.AddScoped<OrderFulfillmentOrchestrator>();

            services.AddScoped<ITEQ.Wms.Api.Reporting.LoadingSheetPrintDataLoader>();
            services.AddSingleton<ITEQ.Wms.Api.Reporting.LoadingSheetPdfGenerator>();

            // JWT authentication
            var jwtKey = Configuration["Jwt:Key"] ?? "ITEQ-WMS-JWT-Secret-Key-2024-Change-In-Prod";
            var jwtIssuer = Configuration["Jwt:Issuer"] ?? "ITEQ.Wms.Api";
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = false,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtIssuer,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
                    };
                });

            services.AddAuthorization();
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }

            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });
        }
    }
}
