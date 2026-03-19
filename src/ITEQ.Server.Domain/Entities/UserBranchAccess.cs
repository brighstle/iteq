using System;

namespace ITEQ.Server.Domain.Entities
{
    public class UserBranchAccess
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public Guid BranchId { get; set; }
        public User? User { get; set; }
        public Branch? Branch { get; set; }
    }
}