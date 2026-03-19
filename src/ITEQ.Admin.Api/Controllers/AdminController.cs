using Microsoft.AspNetCore.Mvc;
using ITEQ.Admin.Infrastructure;
using ITEQ.Admin.Domain.Entities;

namespace ITEQ.Admin.Api.Controllers {
    [ApiController]
    [Route("api/admin")]
    public class AdminController : ControllerBase {
        private readonly AdminDbContext _db;
        public AdminController(AdminDbContext db) { _db = db; }

        [HttpGet("users")] public IActionResult GetUsers() => Ok(_db.Users.ToList());
        [HttpGet("roles")] public IActionResult GetRoles() => Ok(_db.Roles.ToList());
        [HttpGet("permissions")] public IActionResult GetPermissions() => Ok(_db.Permissions.ToList());
        [HttpGet("settings")] public IActionResult GetSettings() => Ok(_db.Settings.ToList());
        [HttpGet("custom-fields")] public IActionResult GetCustomFields() => Ok(_db.CustomFields.ToList());
        [HttpGet("custom-field-values")] public IActionResult GetCustomFieldValues() => Ok(_db.CustomFieldValues.ToList());
    }
}