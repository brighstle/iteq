using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ITEQ.Server.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace ITEQ.Server.Api.Controllers
{
    [ApiController]
    [Route("auth")]
    [Authorize]
    public class AuthController : ControllerBase
    {
        private readonly ITEQDbContext _db;
        private readonly IConfiguration _config;

        public AuthController(ITEQDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        [HttpGet("users")]
        public async Task<IActionResult> GetUsers()
        {
            var users = await _db.Users
                .Where(u => u.IsActive)
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .ToListAsync();

            var result = users.Select(u => new
            {
                u.Id,
                u.Username,
                u.Email,
                Role = u.UserRoles?.FirstOrDefault()?.Role?.Name ?? "User",
                Status = "Active"
            }).ToList();

            return Ok(result);
        }

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.Username))
                return BadRequest(new { error = "Username is required" });
            if (string.IsNullOrWhiteSpace(req.Password))
                return BadRequest(new { error = "Password is required" });
            if (await _db.Users.AnyAsync(u => u.Username == req.Username))
                return Conflict(new { error = "Username already exists" });

            var user = new ITEQ.Server.Domain.Entities.User
            {
                Id = Guid.NewGuid(),
                Username = req.Username,
                PasswordHash = ITEQDbSeeder.HashPassword(req.Password),
                Email = req.Email ?? string.Empty,
                IsActive = true
            };
            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            return Ok(new { user.Id, user.Username });
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest req)
        {
            var user = await _db.Users.Include(u => u.UserRoles).FirstOrDefaultAsync(u => u.Username == req.Username! && u.IsActive);
            if (user == null || user.PasswordHash != ITEQDbSeeder.HashPassword(req.Password!))
                return Unauthorized(new { error = "Invalid credentials" });

            var roles = await _db.UserRoles.Where(ur => ur.UserId == user.Id).Select(ur => ur.Role.Name).ToListAsync();
#pragma warning disable CS8602
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email ?? "")
            };
#pragma warning restore CS8602
            claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"] ?? "ITEQ_PRODUCTION_SECRET_KEY_MUST_BE_32_CHARACTERS_OR_LONGER_2024_SECURITY!"));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"] ?? "iteq",
                audience: _config["Jwt:Audience"] ?? "iteq-clients",
                claims: claims,
                expires: DateTime.UtcNow.AddHours(8),
                signingCredentials: creds
            );
            return Ok(new { token = new JwtSecurityTokenHandler().WriteToken(token) });
        }

        public class LoginRequest
        {
            public string Username { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
        }

        public class RegisterRequest
        {
            public string Username { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
            public string? FullName { get; set; }
            public string? Email { get; set; }
            public string? Role { get; set; }
        }
    }
}