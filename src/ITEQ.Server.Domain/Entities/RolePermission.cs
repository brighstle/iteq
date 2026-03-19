using System;

namespace ITEQ.Server.Domain.Entities
{
    public class RolePermission
    {
        public Guid Id { get; set; }
        public Guid RoleId { get; set; }
        public string Permission { get; set; } = string.Empty;
        public Role? Role { get; set; }
    }
}