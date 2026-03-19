using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Accounting.Domain.Entities;

namespace ITEQ.Accounting.Domain.Services
{
    public class LoanManager
    {
        private readonly List<Loan> _loans;
        public LoanManager(List<Loan> loans)
        {
            _loans = loans;
        }

        public Loan ApplyLoan(string lender, string borrower, decimal principal, decimal interestRate, DateTime startDate, DateTime endDate, string paymentSchedule, Guid liabilityAccountId)
        {
            var loan = new Loan
            {
                Id = Guid.NewGuid(),
                Lender = lender,
                Borrower = borrower,
                Principal = principal,
                InterestRate = interestRate,
                StartDate = startDate,
                EndDate = endDate,
                PaymentSchedule = paymentSchedule,
                LiabilityAccountId = liabilityAccountId,
                Status = "Pending"
            };
            loan.AmortizationSchedule = GenerateAmortizationSchedule(loan);
            _loans.Add(loan);
            return loan;
        }

        public void ApproveLoan(Loan loan)
        {
            loan.Status = "Approved";
            loan.UpdatedAt = DateTime.UtcNow;
        }

        public void DisburseLoan(Loan loan)
        {
            loan.Status = "Disbursed";
            loan.UpdatedAt = DateTime.UtcNow;
            // TODO: Post to GL (debit cash/bank, credit liability)
        }

        public void RecordPayment(Loan loan, decimal amount, DateTime paymentDate, string paymentMethod)
        {
            var scheduleEntry = loan.AmortizationSchedule.FirstOrDefault(e => !e.Paid && e.DueDate <= paymentDate);
            if (scheduleEntry == null) return;
            var payment = new LoanPayment
            {
                Id = Guid.NewGuid(),
                LoanId = loan.Id,
                PaymentDate = paymentDate,
                PrincipalPaid = scheduleEntry.PrincipalDue,
                InterestPaid = scheduleEntry.InterestDue,
                TotalPaid = amount,
                RemainingBalance = loan.Principal - scheduleEntry.PrincipalDue,
                PaymentMethod = paymentMethod,
                Status = "Paid"
            };
            loan.Payments.Add(payment);
            scheduleEntry.Paid = true;
            scheduleEntry.PaymentId = payment.Id;
            loan.UpdatedAt = DateTime.UtcNow;
            // TODO: Post to GL (debit liability, debit interest, credit cash/bank)
        }

        public List<AmortizationScheduleEntry> GenerateAmortizationSchedule(Loan loan)
        {
            // Simple fixed-rate amortization for illustration
            var schedule = new List<AmortizationScheduleEntry>();
            int months = ((loan.EndDate.Year - loan.StartDate.Year) * 12) + loan.EndDate.Month - loan.StartDate.Month;
            decimal monthlyRate = loan.InterestRate / 12 / 100;
            decimal monthlyPayment = loan.Principal * monthlyRate / (1 - (decimal)Math.Pow(1 + (double)monthlyRate, -months));
            decimal balance = loan.Principal;
            DateTime dueDate = loan.StartDate.AddMonths(1);
            for (int i = 0; i < months; i++)
            {
                decimal interest = balance * monthlyRate;
                decimal principal = monthlyPayment - interest;
                balance -= principal;
                schedule.Add(new AmortizationScheduleEntry
                {
                    Id = Guid.NewGuid(),
                    LoanId = loan.Id,
                    DueDate = dueDate,
                    PrincipalDue = principal,
                    InterestDue = interest,
                    TotalDue = monthlyPayment,
                    Paid = false
                });
                dueDate = dueDate.AddMonths(1);
            }
            return schedule;
        }

        public void SimulateWhatIf(Loan loan, decimal? newRate = null, int? newTermMonths = null)
        {
            if (newRate.HasValue) loan.InterestRate = newRate.Value;
            if (newTermMonths.HasValue)
                loan.EndDate = loan.StartDate.AddMonths(newTermMonths.Value);
            loan.AmortizationSchedule = GenerateAmortizationSchedule(loan);
            loan.UpdatedAt = DateTime.UtcNow;
        }
    }
}
