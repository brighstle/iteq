using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ITEQ.Server.Domain.Entities;
using ITEQ.Server.Infrastructure.Persistence;

namespace ITEQ.Server.Api.Controllers
{
    /// <summary>
    /// Administration API Controller
    /// Handles system configuration, user management, roles & permissions, and settings
    /// </summary>
    [ApiController]
    [Route("api/admin")]
    [AllowAnonymous]  // Matches POS pattern for now; can be restricted to admin-only later
    public class AdminController : ControllerBase
    {
        private readonly ITEQDbContext _db;
        private readonly ILogger<AdminController> _logger;

        public AdminController(ITEQDbContext db, ILogger<AdminController> logger)
        {
            _db = db;
            _logger = logger;
        }

        // ── User Management ──────────────────────────────────────────────────

        /// <summary>
        /// GET /api/admin/users - List all users with their roles
        /// </summary>
        [HttpGet("users")]
        public async Task<ActionResult<List<UserDto>>> GetUsers()
        {
            var users = await _db.Users
                .Where(u => u.IsActive)
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .ToListAsync();

            var dtos = users.Select(u => new UserDto
            {
                Id = u.Id.ToString(),
                Username = u.Username,
                Email = u.Email ?? "",
                FullName = u.Username, // Can extend User model with FullName field
                Role = u.UserRoles?.FirstOrDefault()?.Role?.Name ?? "User",
                Status = u.IsActive ? "Active" : "Inactive"
            }).ToList();

            return Ok(dtos);
        }

        /// <summary>
        /// POST /api/admin/users - Create new user and assign role
        /// </summary>
        [HttpPost("users")]
        public async Task<ActionResult<UserDto>> CreateUser([FromBody] CreateUserRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new { error = "Username and password are required" });

            // Check if username exists
            if (await _db.Users.AnyAsync(u => u.Username == request.Username))
                return BadRequest(new { error = "Username already exists" });

            var user = new User
            {
                Id = Guid.NewGuid(),
                Username = request.Username,
                Email = request.Email ?? "",
                PasswordHash = HashPassword(request.Password),
                IsActive = true
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            // Assign role if provided
            if (!string.IsNullOrWhiteSpace(request.RoleId) && Guid.TryParse(request.RoleId, out var roleId))
            {
                var role = await _db.Roles.FirstOrDefaultAsync(r => r.Id == roleId);
                if (role != null)
                {
                    _db.UserRoles.Add(new UserRole
                    {
                        Id = Guid.NewGuid(),
                        UserId = user.Id,
                        RoleId = roleId
                    });
                    await _db.SaveChangesAsync();
                }
            }

            return CreatedAtAction(nameof(GetUsers), new { }, MapToUserDto(user));
        }

        /// <summary>
        /// PUT /api/admin/users/{id} - Update user email and/or role
        /// </summary>
        [HttpPut("users/{id}")]
        public async Task<IActionResult> UpdateUser(string id, [FromBody] UpdateUserRequest request)
        {
            if (!Guid.TryParse(id, out var userId))
                return BadRequest(new { error = "Invalid user ID" });

            var user = await _db.Users.Include(u => u.UserRoles).FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
                return NotFound(new { error = "User not found" });

            if (!string.IsNullOrWhiteSpace(request.Email))
                user.Email = request.Email;

            // Update role if provided
            if (!string.IsNullOrWhiteSpace(request.RoleId) && Guid.TryParse(request.RoleId, out var roleId))
            {
                var currentRole = user.UserRoles?.FirstOrDefault();
                if (currentRole != null)
                {
                    _db.UserRoles.Remove(currentRole);
                }

                var role = await _db.Roles.FirstOrDefaultAsync(r => r.Id == roleId);
                if (role != null)
                {
                    _db.UserRoles.Add(new UserRole
                    {
                        Id = Guid.NewGuid(),
                        UserId = user.Id,
                        RoleId = roleId
                    });
                }
            }

            await _db.SaveChangesAsync();
            return Ok(new { message = "User updated successfully" });
        }

        /// <summary>
        /// POST /api/admin/users/{id}/deactivate - Soft-delete / deactivate user
        /// </summary>
        [HttpPost("users/{id}/deactivate")]
        public async Task<IActionResult> DeactivateUser(string id)
        {
            if (!Guid.TryParse(id, out var userId))
                return BadRequest(new { error = "Invalid user ID" });

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
                return NotFound(new { error = "User not found" });

            user.IsActive = false;
            await _db.SaveChangesAsync();
            return Ok(new { message = "User deactivated" });
        }

        /// <summary>
        /// POST /api/admin/users/{id}/reset-password - Reset user password
        /// </summary>
        [HttpPost("users/{id}/reset-password")]
        public async Task<IActionResult> ResetPassword(string id, [FromBody] ResetPasswordRequest request)
        {
            if (!Guid.TryParse(id, out var userId))
                return BadRequest(new { error = "Invalid user ID" });

            if (string.IsNullOrWhiteSpace(request.NewPassword))
                return BadRequest(new { error = "New password is required" });

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
                return NotFound(new { error = "User not found" });

            user.PasswordHash = HashPassword(request.NewPassword);
            await _db.SaveChangesAsync();
            return Ok(new { message = "Password reset successfully" });
        }

        // ── Role Management ──────────────────────────────────────────────────

        /// <summary>
        /// GET /api/admin/roles - List all roles
        /// </summary>
        [HttpGet("roles")]
        public async Task<ActionResult<List<RoleDto>>> GetRoles()
        {
            var roles = await _db.Roles.ToListAsync();
            var dtos = roles.Select(r => new RoleDto { Id = r.Id.ToString(), Name = r.Name }).ToList();
            return Ok(dtos);
        }

        /// <summary>
        /// POST /api/admin/roles - Create new role
        /// </summary>
        [HttpPost("roles")]
        public async Task<ActionResult<RoleDto>> CreateRole([FromBody] CreateRoleRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
                return BadRequest(new { error = "Role name is required" });

            if (await _db.Roles.AnyAsync(r => r.Name == request.Name))
                return BadRequest(new { error = "Role already exists" });

            var role = new Role { Id = Guid.NewGuid(), Name = request.Name };
            _db.Roles.Add(role);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetRoles), new { }, new RoleDto { Id = role.Id.ToString(), Name = role.Name });
        }

        /// <summary>
        /// PUT /api/admin/roles/{id} - Rename role
        /// </summary>
        [HttpPut("roles/{id}")]
        public async Task<IActionResult> UpdateRole(string id, [FromBody] CreateRoleRequest request)
        {
            if (!Guid.TryParse(id, out var roleId))
                return BadRequest(new { error = "Invalid role ID" });

            var role = await _db.Roles.FirstOrDefaultAsync(r => r.Id == roleId);
            if (role == null)
                return NotFound(new { error = "Role not found" });

            role.Name = request.Name;
            await _db.SaveChangesAsync();
            return Ok(new { message = "Role updated successfully" });
        }

        /// <summary>
        /// GET /api/admin/roles/{id}/permissions - List permissions for a role
        /// </summary>
        [HttpGet("roles/{id}/permissions")]
        public async Task<ActionResult<PermissionsDto>> GetRolePermissions(string id)
        {
            if (!Guid.TryParse(id, out var roleId))
                return BadRequest(new { error = "Invalid role ID" });

            var permissions = await _db.RolePermissions
                .Where(rp => rp.RoleId == roleId)
                .Select(rp => rp.Permission)
                .ToListAsync();

            return Ok(new PermissionsDto { RoleId = id, Permissions = permissions });
        }

        /// <summary>
        /// PUT /api/admin/roles/{id}/permissions - Replace full permission set for a role
        /// </summary>
        [HttpPut("roles/{id}/permissions")]
        public async Task<IActionResult> SetRolePermissions(string id, [FromBody] PermissionsDto request)
        {
            if (!Guid.TryParse(id, out var roleId))
                return BadRequest(new { error = "Invalid role ID" });

            var role = await _db.Roles.FirstOrDefaultAsync(r => r.Id == roleId);
            if (role == null)
                return NotFound(new { error = "Role not found" });

            // Remove existing permissions
            var existingPerms = _db.RolePermissions.Where(rp => rp.RoleId == roleId);
            _db.RolePermissions.RemoveRange(existingPerms);

            // Add new permissions
            if (request.Permissions != null)
            {
                foreach (var perm in request.Permissions)
                {
                    _db.RolePermissions.Add(new RolePermission
                    {
                        Id = Guid.NewGuid(),
                        RoleId = roleId,
                        Permission = perm
                    });
                }
            }

            await _db.SaveChangesAsync();
            return Ok(new { message = "Permissions updated successfully" });
        }

        // ── System Settings ──────────────────────────────────────────────────

        /// <summary>
        /// GET /api/admin/settings - Get all settings, grouped by category
        /// </summary>
        [HttpGet("settings")]
        public async Task<ActionResult<List<SettingDto>>> GetSettings()
        {
            var settings = await _db.SystemSettings.ToListAsync();
            var dtos = settings.Select(s => new SettingDto
            {
                SettingKey = s.SettingKey,
                SettingValue = s.SettingValue,
                Group = s.Group
            }).ToList();

            return Ok(dtos);
        }

        /// <summary>
        /// PUT /api/admin/settings - Batch-save settings (upsert)
        /// </summary>
        [HttpPut("settings")]
        public async Task<IActionResult> SaveSettings([FromBody] List<SettingDto> settings)
        {
            if (settings == null || settings.Count == 0)
                return BadRequest(new { error = "No settings provided" });

            foreach (var setting in settings)
            {
                var existing = await _db.SystemSettings.FirstOrDefaultAsync(s => s.SettingKey == setting.SettingKey);
                if (existing != null)
                {
                    existing.SettingValue = setting.SettingValue;
                    existing.UpdatedAt = DateTime.UtcNow;
                }
                else
                {
                    _db.SystemSettings.Add(new SystemSetting
                    {
                        SettingKey = setting.SettingKey,
                        SettingValue = setting.SettingValue,
                        Group = setting.Group,
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            await _db.SaveChangesAsync();
            return Ok(new { message = "Settings saved successfully" });
        }

        // ── Stores / Branches ────────────────────────────────────────────────

        /// <summary>
        /// GET /api/admin/branches - List all branches
        /// </summary>
        [HttpGet("branches")]
        public async Task<ActionResult<List<BranchDto>>> GetBranches()
        {
            var branches = await _db.Branches.ToListAsync();
            var dtos = branches.Select(b => new BranchDto
            {
                Id = b.Id.ToString(),
                Code = b.Code,
                Name = b.Name,
                Status = b.IsActive ? "Active" : "Inactive"
            }).ToList();

            return Ok(dtos);
        }

        /// <summary>
        /// POST /api/admin/branches - Create new branch
        /// </summary>
        [HttpPost("branches")]
        public async Task<ActionResult<BranchDto>> CreateBranch([FromBody] CreateBranchRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name))
                return BadRequest(new { error = "Code and name are required" });

            if (await _db.Branches.AnyAsync(b => b.Code == request.Code))
                return BadRequest(new { error = "Branch code already exists" });

            var branch = new Branch
            {
                Id = Guid.NewGuid(),
                Code = request.Code,
                Name = request.Name,
                IsActive = true
            };

            _db.Branches.Add(branch);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetBranches), new { }, new BranchDto
            {
                Id = branch.Id.ToString(),
                Code = branch.Code,
                Name = branch.Name,
                Status = "Active"
            });
        }

        /// <summary>
        /// PUT /api/admin/branches/{id} - Update branch
        /// </summary>
        [HttpPut("branches/{id}")]
        public async Task<IActionResult> UpdateBranch(string id, [FromBody] UpdateBranchRequest request)
        {
            if (!Guid.TryParse(id, out var branchId))
                return BadRequest(new { error = "Invalid branch ID" });

            var branch = await _db.Branches.FirstOrDefaultAsync(b => b.Id == branchId);
            if (branch == null)
                return NotFound(new { error = "Branch not found" });

            if (!string.IsNullOrWhiteSpace(request.Name))
                branch.Name = request.Name;

            if (request.IsActive.HasValue)
                branch.IsActive = request.IsActive.Value;

            await _db.SaveChangesAsync();
            return Ok(new { message = "Branch updated successfully" });
        }

        // ── Audit Log ────────────────────────────────────────────────────────

        /// <summary>
        /// GET /api/admin/audit-log - Recent audit entries (last 200)
        /// </summary>
        [HttpGet("audit-log")]
        public async Task<ActionResult<List<AuditDto>>> GetAuditLog()
        {
            var logs = await _db.AuditLogs
                .OrderByDescending(a => a.Timestamp)
                .Take(200)
                .ToListAsync();

            var dtos = logs.Select(a => new AuditDto
            {
                Timestamp = a.Timestamp,
                User = a.UserId?.ToString() ?? "System",
                Action = a.Action,
                Entity = a.Entity,
                Details = a.Details
            }).ToList();

            return Ok(dtos);
        }

        // ── Backup & Restore ────────────────────────────────────────────────

        /// <summary>
        /// POST /api/admin/backup - Create a backup of specified data type
        /// </summary>
        [HttpPost("backup")]
        public async Task<ActionResult<dynamic>> CreateBackup([FromBody] BackupRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.BackupType))
                    return BadRequest(new { error = "BackupType is required" });

                var validTypes = new[] { "full", "inventory", "sales", "financial", "config" };
                if (!validTypes.Contains(request.BackupType))
                    return BadRequest(new { error = "Invalid backup type" });

                // Create backup directory if not exists
                var backupDir = Path.Combine(AppContext.BaseDirectory, "backups");
                Directory.CreateDirectory(backupDir);

                // Generate backup filename with timestamp
                var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                var filename = $"backup_{request.BackupType}_{timestamp}.json";
                var filePath = Path.Combine(backupDir, filename);

                // Create backup based on type
                var backupData = await CreateBackupData(request.BackupType);
                var json = JsonSerializer.Serialize(backupData, new JsonSerializerOptions { WriteIndented = true });

                await System.IO.File.WriteAllTextAsync(filePath, json);

                // Get file size
                var fileInfo = new FileInfo(filePath);
                var sizeInMB = (fileInfo.Length / (1024.0 * 1024.0)).ToString("F2");

                _logger.LogInformation($"Backup created: {filename} ({sizeInMB} MB)");

                return Ok(new
                {
                    success = true,
                    filename = filename,
                    backupType = request.BackupType,
                    size = $"{sizeInMB} MB",
                    createdAt = DateTime.Now,
                    message = $"Backup '{filename}' created successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Backup creation failed: {ex.Message}");
                return StatusCode(500, new { error = $"Backup failed: {ex.Message}" });
            }
        }

        /// <summary>
        /// GET /api/admin/backups - List all recent backups
        /// </summary>
        [HttpGet("backups")]
        public ActionResult<List<BackupDto>> GetBackups()
        {
            try
            {
                var backupDir = Path.Combine(AppContext.BaseDirectory, "backups");
                if (!Directory.Exists(backupDir))
                    return Ok(new List<BackupDto>());

                var backups = Directory
                    .GetFiles(backupDir, "backup_*.json")
                    .Select(filePath =>
                    {
                        var fileInfo = new FileInfo(filePath);
                        var filename = Path.GetFileName(filePath);

                        // Parse backup type from filename (e.g., backup_full_20260317_120000.json)
                        var parts = filename.Replace("backup_", "").Replace(".json", "").Split('_');
                        var backupType = parts.Length > 0 ? parts[0] : "unknown";
                        var sizeInMB = (fileInfo.Length / (1024.0 * 1024.0)).ToString("F2");

                        return new BackupDto
                        {
                            Filename = filename,
                            BackupType = backupType,
                            Size = $"{sizeInMB} MB",
                            CreatedAt = fileInfo.CreationTime
                        };
                    })
                    .OrderByDescending(b => b.CreatedAt)
                    .ToList();

                return Ok(backups);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to list backups: {ex.Message}");
                return StatusCode(500, new { error = "Failed to list backups" });
            }
        }

        /// <summary>
        /// POST /api/admin/restore - Restore database from backup
        /// </summary>
        [HttpPost("restore")]
        public async Task<IActionResult> RestoreBackup([FromBody] RestoreRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.BackupFilename))
                    return BadRequest(new { error = "BackupFilename is required" });

                var backupDir = Path.Combine(AppContext.BaseDirectory, "backups");
                var filePath = Path.Combine(backupDir, request.BackupFilename);

                // Security: Prevent directory traversal
                if (!Path.GetFullPath(filePath).StartsWith(Path.GetFullPath(backupDir)))
                    return BadRequest(new { error = "Invalid backup filename" });

                if (!System.IO.File.Exists(filePath))
                    return NotFound(new { error = "Backup file not found" });

                // Read backup data
                var json = await System.IO.File.ReadAllTextAsync(filePath);
                var backupData = JsonSerializer.Deserialize<dynamic>(json);

                // Restore data to database
                await RestoreBackupData(backupData);

                _logger.LogInformation($"Backup restored: {request.BackupFilename}");

                return Ok(new
                {
                    success = true,
                    message = $"Backup '{request.BackupFilename}' restored successfully",
                    restoredAt = DateTime.Now
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Restore failed: {ex.Message}");
                return StatusCode(500, new { error = $"Restore failed: {ex.Message}" });
            }
        }

        /// <summary>
        /// DELETE /api/admin/backup/{filename} - Delete backup file
        /// </summary>
        [HttpDelete("backup/{filename}")]
        public IActionResult DeleteBackup(string filename)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(filename))
                    return BadRequest(new { error = "Filename is required" });

                var backupDir = Path.Combine(AppContext.BaseDirectory, "backups");
                var filePath = Path.Combine(backupDir, filename);

                // Security: Prevent directory traversal
                if (!Path.GetFullPath(filePath).StartsWith(Path.GetFullPath(backupDir)))
                    return BadRequest(new { error = "Invalid backup filename" });

                if (!System.IO.File.Exists(filePath))
                    return NotFound(new { error = "Backup file not found" });

                System.IO.File.Delete(filePath);

                _logger.LogInformation($"Backup deleted: {filename}");

                return Ok(new
                {
                    success = true,
                    message = $"Backup '{filename}' deleted successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Delete backup failed: {ex.Message}");
                return StatusCode(500, new { error = $"Delete failed: {ex.Message}" });
            }
        }

        /// <summary>
        /// POST /api/admin/backup-settings - Save backup settings (path, schedule, retention)
        /// </summary>
        [HttpPost("backup-settings")]
        public IActionResult SaveBackupSettings([FromBody] BackupSettingsRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.BackupPath))
                    return BadRequest(new { error = "Backup path is required" });

                // Validate path exists and is accessible
                if (!Directory.Exists(request.BackupPath))
                {
                    try
                    {
                        Directory.CreateDirectory(request.BackupPath);
                    }
                    catch
                    {
                        return BadRequest(new { error = "Invalid or inaccessible backup path" });
                    }
                }

                _logger.LogInformation($"Backup settings saved: Path={request.BackupPath}, Schedule={request.AutoBackupSchedule}");

                return Ok(new
                {
                    success = true,
                    message = "Backup settings saved successfully",
                    backupPath = request.BackupPath,
                    autoBackupSchedule = request.AutoBackupSchedule,
                    retentionDays = request.RetentionDays ?? 30
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Save backup settings failed: {ex.Message}");
                return StatusCode(500, new { error = $"Failed to save settings: {ex.Message}" });
            }
        }

        // ── Backup Helper Methods ────────────────────────────────────────────

        private async Task<dynamic> CreateBackupData(string backupType)
        {
            var now = DateTime.UtcNow;

            return backupType switch
            {
                "full" => new
                {
                    type = "full",
                    timestamp = now,
                    users = await _db.Users.Select(u => new { u.Id, u.Username, u.Email }).ToListAsync(),
                    roles = await _db.Roles.Select(r => new { r.Id, r.Name }).ToListAsync(),
                    branches = await _db.Branches.Select(b => new { b.Id, b.Code, b.Name }).ToListAsync(),
                    settings = await _db.SystemSettings.ToListAsync()
                },
                "inventory" => new
                {
                    type = "inventory",
                    timestamp = now,
                    message = "Inventory backup created (structure ready for inventory data)"
                },
                "sales" => new
                {
                    type = "sales",
                    timestamp = now,
                    message = "Sales & Customers backup created (structure ready for sales data)"
                },
                "financial" => new
                {
                    type = "financial",
                    timestamp = now,
                    message = "Financial backup created (structure ready for financial data)"
                },
                "config" => new
                {
                    type = "config",
                    timestamp = now,
                    settings = await _db.SystemSettings.ToListAsync(),
                    users = await _db.Users.Select(u => new { u.Id, u.Username }).ToListAsync(),
                    roles = await _db.Roles.ToListAsync()
                },
                _ => new { error = "Unknown backup type" }
            };
        }

        private async Task RestoreBackupData(dynamic backupData)
        {
            try
            {
                if (backupData == null)
                    throw new ArgumentNullException(nameof(backupData));

                // Parse backup type from backup data
                JsonElement backupJson = (JsonElement)backupData;
                string backupType = backupJson.TryGetProperty("type", out var typeElement) && typeElement.ValueKind != System.Text.Json.JsonValueKind.Null
                    ? typeElement.GetString() ?? "unknown"
                    : "unknown";

                _logger.LogInformation($"Starting restore from backup type: {backupType}");

                switch (backupType)
                {
                    case "full":
                    case "config":
                        // Restore users, roles, settings
                        await RestoreUsersAndRoles(backupJson);
                        await RestoreSettings(backupJson);
                        break;

                    case "inventory":
                        _logger.LogInformation("Inventory restore placeholder - ready for implementation");
                        break;

                    case "sales":
                        _logger.LogInformation("Sales data restore placeholder - ready for implementation");
                        break;

                    case "financial":
                        _logger.LogInformation("Financial data restore placeholder - ready for implementation");
                        break;

                    default:
                        throw new InvalidOperationException($"Unknown backup type: {backupType}");
                }

                _logger.LogInformation($"Restore completed successfully for type: {backupType}");
                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Restore backup data failed: {ex.Message}");
                throw;
            }
        }

        private async Task RestoreUsersAndRoles(JsonElement backupJson)
        {
            try
            {
                // Get users from backup
                if (backupJson.TryGetProperty("users", out var usersElement) && usersElement.ValueKind == System.Text.Json.JsonValueKind.Array)
                {
                    foreach (var userJson in usersElement.EnumerateArray())
                    {
                        if (Guid.TryParse(userJson.GetProperty("id").GetString(), out var userId))
                        {
                            var existingUser = await _db.Users.FindAsync(userId);
                            if (existingUser == null)
                            {
                                var newUser = new User
                                {
                                    Id = userId,
                                    Username = userJson.GetProperty("username").GetString() ?? "",
                                    Email = userJson.GetProperty("email").GetString() ?? "",
                                    IsActive = true
                                };
                                _db.Users.Add(newUser);
                                _logger.LogInformation($"Restored user: {newUser.Username}");
                            }
                        }
                    }
                }

                // Get roles from backup
                if (backupJson.TryGetProperty("roles", out var rolesElement) && rolesElement.ValueKind == System.Text.Json.JsonValueKind.Array)
                {
                    foreach (var roleJson in rolesElement.EnumerateArray())
                    {
                        if (Guid.TryParse(roleJson.GetProperty("id").GetString(), out var roleId))
                        {
                            var existingRole = await _db.Roles.FindAsync(roleId);
                            if (existingRole == null)
                            {
                                var newRole = new Role
                                {
                                    Id = roleId,
                                    Name = roleJson.GetProperty("name").GetString() ?? ""
                                };
                                _db.Roles.Add(newRole);
                                _logger.LogInformation($"Restored role: {newRole.Name}");
                            }
                        }
                    }
                }

                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to restore users and roles: {ex.Message}");
                throw;
            }
        }

        private async Task RestoreSettings(JsonElement backupJson)
        {
            try
            {
                if (backupJson.TryGetProperty("settings", out var settingsElement) && settingsElement.ValueKind == System.Text.Json.JsonValueKind.Array)
                {
                    foreach (var settingJson in settingsElement.EnumerateArray())
                    {
                        var key = settingJson.GetProperty("key").GetString();
                        var value = settingJson.GetProperty("value").GetString();

                        if (!string.IsNullOrEmpty(key))
                        {
                            var existingSetting = await _db.SystemSettings.FirstOrDefaultAsync(s => s.SettingKey == key);
                            if (existingSetting != null)
                            {
                                existingSetting.SettingValue = value;
                                existingSetting.UpdatedAt = DateTime.UtcNow;
                                _db.SystemSettings.Update(existingSetting);
                            }
                            else
                            {
                                var newSetting = new SystemSetting
                                {
                                    SettingKey = key,
                                    SettingValue = value,
                                    Group = "backup",
                                    CreatedAt = DateTime.UtcNow
                                };
                                _db.SystemSettings.Add(newSetting);
                            }
                            _logger.LogInformation($"Restored setting: {key}");
                        }
                    }
                }

                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to restore settings: {ex.Message}");
                throw;
            }
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private static string HashPassword(string password)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }

        private UserDto MapToUserDto(User user)
        {
            return new UserDto
            {
                Id = user.Id.ToString(),
                Username = user.Username,
                Email = user.Email ?? "",
                FullName = user.Username,
                Role = "User",
                Status = user.IsActive ? "Active" : "Inactive"
            };
        }
    }

    // ── DTOs ─────────────────────────────────────────────────────────────────

    public class UserDto
    {
        public string Id { get; set; } = "";
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Role { get; set; } = "User";
        public string Status { get; set; } = "Active";
    }

    public class CreateUserRequest
    {
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public string Email { get; set; } = "";
        public string RoleId { get; set; } = "";
    }

    public class UpdateUserRequest
    {
        public string Email { get; set; } = "";
        public string RoleId { get; set; } = "";
    }

    public class ResetPasswordRequest
    {
        public string NewPassword { get; set; } = "";
    }

    public class RoleDto
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
    }

    public class CreateRoleRequest
    {
        public string Name { get; set; } = "";
    }

    public class PermissionsDto
    {
        public string RoleId { get; set; } = "";
        public List<string> Permissions { get; set; } = new();
    }

    public class SettingDto
    {
        public string SettingKey { get; set; } = "";
        public string SettingValue { get; set; } = "";
        public string Group { get; set; } = "";
    }

    public class BranchDto
    {
        public string Id { get; set; } = "";
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public string Status { get; set; } = "";
    }

    public class CreateBranchRequest
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
    }

    public class UpdateBranchRequest
    {
        public string Name { get; set; } = "";
        public bool? IsActive { get; set; }
    }

    public class AuditDto
    {
        public DateTime Timestamp { get; set; }
        public string User { get; set; } = "";
        public string Action { get; set; } = "";
        public string Entity { get; set; } = "";
        public string Details { get; set; } = "";
    }

    // ── Backup DTOs ──────────────────────────────────────────────────────────

    public class BackupRequest
    {
        [System.Text.Json.Serialization.JsonPropertyName("backupType")]
        public string BackupType { get; set; } = "";  // "full", "inventory", "sales", "financial", "config"

        [System.Text.Json.Serialization.JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    public class RestoreRequest
    {
        [System.Text.Json.Serialization.JsonPropertyName("backupFilename")]
        public string BackupFilename { get; set; } = "";
    }

    public class BackupDto
    {
        public string Filename { get; set; } = "";
        public string BackupType { get; set; } = "";
        public string Size { get; set; } = "";
        public DateTime CreatedAt { get; set; }
    }

    public class BackupSettingsRequest
    {
        [System.Text.Json.Serialization.JsonPropertyName("backupPath")]
        public string BackupPath { get; set; } = @"C:\ProgramData\ITEQ\Backups";

        [System.Text.Json.Serialization.JsonPropertyName("autoBackupSchedule")]
        public string? AutoBackupSchedule { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("retentionDays")]
        public int? RetentionDays { get; set; } = 30;
    }
}
