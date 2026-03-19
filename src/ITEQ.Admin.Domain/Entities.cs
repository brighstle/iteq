using System;
using System.Collections.Generic;

namespace ITEQ.Admin.Domain.Entities {
    public class User {
        public Guid Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public ICollection<UserRole> Roles { get; set; } = new List<UserRole>();
    }
    public class Role {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public ICollection<RolePermission> Permissions { get; set; } = new List<RolePermission>();
    }
    public class Permission {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }
    public class UserRole {
        public Guid UserId { get; set; }
        public Guid RoleId { get; set; }
    }
    public class RolePermission {
        public Guid RoleId { get; set; }
        public Guid PermissionId { get; set; }
    }
    public class Setting {
        public Guid Id { get; set; }
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }
    public class CustomField {
        public Guid Id { get; set; }
        public string EntityType { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string FieldType { get; set; } = string.Empty;
        public bool IsRequired { get; set; }
        public string DefaultValue { get; set; } = string.Empty;
    }
    public class CustomFieldValue {
        public Guid Id { get; set; }
        public Guid CustomFieldId { get; set; }
        public Guid EntityId { get; set; }
        public string Value { get; set; } = string.Empty;
    }
}