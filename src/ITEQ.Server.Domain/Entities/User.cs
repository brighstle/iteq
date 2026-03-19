using System;
using System.Collections.Generic;

namespace ITEQ.Server.Domain.Entities
{
    public class User
    {
        public Guid Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public ICollection<UserRole>? UserRoles { get; set; }
        public ICollection<UserBranchAccess>? BranchAccesses { get; set; }
    }
}