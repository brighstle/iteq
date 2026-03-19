using System;

namespace ITEQ.Server.Domain.Entities
{
    public class Payslip
    {
        public Guid Id { get; set; }
        public Guid EmployeeId { get; set; }
        public DateTime PayDate { get; set; }
        // Add more properties as needed
    }
}