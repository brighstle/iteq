namespace ITEQ.Client.Common.Models
{
    public class WriteCheckDto
    {
        public string? BankAccountId { get; set; }
        public string Payee { get; set; }
        public string ExpenseAccount { get; set; }
        public decimal Amount { get; set; }
        public string Memo { get; set; }
    }
}
