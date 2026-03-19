using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using ITEQ.Server.Infrastructure.Persistence;
using ITEQ.Server.Domain.Entities;

namespace ITEQ.Server.Api.Middleware
{
    public class AuditLogMiddleware
    {
        private readonly RequestDelegate _next;
        public AuditLogMiddleware(RequestDelegate next) => _next = next;

        public async Task InvokeAsync(HttpContext context, ITEQDbContext db)
        {
            var path = context.Request.Path.Value ?? "";
            var method = context.Request.Method;
            var userId = context.User.Identity?.IsAuthenticated == true
                ? context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                : null;
            var start = DateTime.UtcNow;

            await _next(context);

            var status = context.Response.StatusCode;

            // Only log for key operations (POST, PUT, DELETE).
            // IMPORTANT: This runs AFTER the response has already been sent to the client.
            // Any exception here would corrupt an in-flight response, so we catch all errors silently.
            if (method == "POST" || method == "PUT" || method == "DELETE")
            {
                try
                {
                    // Use a fresh DbContext entry so a previously-errored tracked entity doesn't
                    // cause the audit save to fail and tear down the HTTP connection.
                    db.ChangeTracker.Clear();
                    db.AuditLogs.Add(new AuditLog
                    {
                        Id = Guid.NewGuid(),
                        Timestamp = DateTime.UtcNow,
                        UserId = userId != null && Guid.TryParse(userId, out var uid) ? uid : null,
                        Action = method,
                        Entity = path.Length > 500 ? path[..500] : path,
                        EntityId = string.Empty,
                        Details = $"Status: {status}"
                    });
                    await db.SaveChangesAsync();
                }
                catch
                {
                    // Swallow — audit log failure must never crash an HTTP response.
                }
            }
        }
    }
}
