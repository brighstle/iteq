using System;
using System.Collections.Generic;

namespace ITEQ.Accounting.Domain.Entities
{
    public class Loan
    {
        public Guid Id { get; set; }
        public string Lender { get; set; } = string.Empty;
        public string Borrower { get; set; } = string.Empty;
        public decimal Principal { get; set; }
        public decimal InterestRate { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string PaymentSchedule { get; set; } = string.Empty; // e.g. Monthly, Quarterly
        public string Status { get; set; } = "Pending";
        public Guid LiabilityAccountId { get; set; }
        public List<AmortizationScheduleEntry> AmortizationSchedule { get; set; } = new();
        public List<LoanPayment> Payments { get; set; } = new();
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    public class LoanPayment
    {
        public Guid Id { get; set; }
        public Guid LoanId { get; set; }
        public DateTime PaymentDate { get; set; }
        public decimal PrincipalPaid { get; set; }
        public decimal InterestPaid { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal RemainingBalance { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";
    }

    public class AmortizationScheduleEntry
    {
        public Guid Id { get; set; }
        public Guid LoanId { get; set; }
        public DateTime DueDate { get; set; }
        public decimal PrincipalDue { get; set; }
        public decimal InterestDue { get; set; }
        public decimal TotalDue { get; set; }
        public bool Paid { get; set; } = false;
        public Guid? PaymentId { get; set; }
    }
}
