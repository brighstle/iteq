using System;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class TransferFundsViewModel
    {
        public ObservableCollection<BankAccountDto> BankAccounts { get; set; } = new();
        public BankAccountDto? FromAccount { get; set; }
        public BankAccountDto? ToAccount { get; set; }
        public decimal Amount { get; set; }
        public DateTime TransferDate { get; set; } = DateTime.Today;
        public string Memo { get; set; } = "";
        public ICommand TransferCommand { get; set; }

        public TransferFundsViewModel()
        {
            // TODO: Initialize command and load accounts
        }
    }
}