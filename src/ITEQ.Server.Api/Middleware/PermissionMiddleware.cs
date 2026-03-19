using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using ITEQ.Server.Infrastructure.Persistence;

namespace ITEQ.Server.Api.Middleware
{
    public class PermissionMiddleware
    {
        private readonly RequestDelegate _next;
        public PermissionMiddleware(RequestDelegate next) => _next = next;

        public async Task InvokeAsync(HttpContext context, ITEQDbContext db)
        {
            // Only check for authenticated users
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (Guid.TryParse(userId, out var userGuid))
                {
                    // Example: check for branch_id in header (or query)
                    var branchIdStr = context.Request.Headers["branch_id"].FirstOrDefault() ?? context.Request.Query["branch_id"].FirstOrDefault();
                    if (!string.IsNullOrEmpty(branchIdStr) && Guid.TryParse(branchIdStr, out var branchId))
                    {
                        // Check user has access to branch
                        var hasAccess = await db.UserBranchAccesses.AnyAsync(x => x.UserId == userGuid && x.BranchId == branchId);
                        if (!hasAccess)
                        {
                            context.Response.StatusCode = 403;
                            await context.Response.WriteAsJsonAsync(new { error = "No access to branch" });
                            return;
                        }
                    }
                    // Example: check for required permission (from endpoint metadata)
                    var endpoint = context.GetEndpoint();
                    var requiredPerm = endpoint?.Metadata.GetMetadata<RequirePermissionAttribute>()?.Permission;
                    if (!string.IsNullOrEmpty(requiredPerm))
                    {
                        var userRoles = await db.UserRoles.Where(ur => ur.UserId == userGuid).Select(ur => ur.RoleId).ToListAsync();
                        var perms = await db.RolePermissions.Where(rp => userRoles.Contains(rp.RoleId)).Select(rp => rp.Permission).ToListAsync();
                        if (!perms.Contains(requiredPerm))
                        {
                            context.Response.StatusCode = 403;
                            await context.Response.WriteAsJsonAsync(new { error = "Permission denied" });
                            return;
                        }
                    }
                }
            }
            await _next(context);
        }
    }

    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
    public class RequirePermissionAttribute : Attribute
    {
        public string Permission { get; }
        public RequirePermissionAttribute(string permission) => Permission = permission;
    }
}
