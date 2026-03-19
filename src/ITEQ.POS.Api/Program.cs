using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using ITEQ.POS.Infrastructure;
using ITEQ.POS.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

var posDbConn = builder.Configuration.GetSection("ConnectionStrings")["PosDb"] ?? "Host=localhost;Database=iteq;Username=iteq;Password=iteq";
builder.Services.AddDbContext<PosDbContext>(options =>
    options.UseNpgsql(posDbConn));

// POS services
builder.Services.AddScoped<PosSaleOrchestrator>();

// JWT authentication — uses same key as Server API so tokens are interoperable
var jwtKey = builder.Configuration["Jwt:Key"] ?? "ITEQ-POS-JWT-Secret-Key-2024-Change-In-Prod";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "ITEQ.Server.Api";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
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
builder.Services.AddAuthorization();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "ITEQ POS API", Version = "v1" });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
