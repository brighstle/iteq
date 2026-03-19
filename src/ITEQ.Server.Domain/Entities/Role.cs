using System;
using System.Collections.Generic;

namespace ITEQ.Server.Domain.Entities
{
    public class Role
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public ICollection<RolePermission>? RolePermissions { get; set; }
    }
}