using System;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class BankRegisterViewModel
    {
        public ObservableCollection<BankAccountDto> BankAccounts { get; set; } = new();
        public BankAccountDto? SelectedBankAccount { get; set; }
        public ObservableCollection<BankTransactionDto> Transactions { get; set; } = new();
        public DateTime StartDate { get; set; } = DateTime.Today.AddDays(-30);
        public DateTime EndDate { get; set; } = DateTime.Today;
        public bool ShowClearedOnly { get; set; }

        public BankRegisterViewModel()
        {
            // TODO: Load accounts and transactions
        }
    }

    public class BankTransactionDto
    {
        public DateTime Date { get; set; }
        public string Type { get; set; } = "";
        public string Reference { get; set; } = "";
        public string Payee { get; set; } = "";
        public string Memo { get; set; } = "";
        public decimal Amount { get; set; }
        public bool Cleared { get; set; }
    }
}