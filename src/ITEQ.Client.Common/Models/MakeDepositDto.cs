namespace ITEQ.Client.Common.Models
{
    public class MakeDepositDto
    {
        public string? BankAccountId { get; set; }
        public string ReceivedFrom { get; set; }
        public string DepositAccount { get; set; }
        public decimal Amount { get; set; }
        public string Memo { get; set; }
    }
}
