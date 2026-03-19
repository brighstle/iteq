using System;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class ReconcileViewModel
    {
        public ObservableCollection<BankAccountDto> BankAccounts { get; set; } = new();
        public BankAccountDto? SelectedBankAccount { get; set; }
        public decimal StatementEndingBalance { get; set; }
        public DateTime StatementEndingDate { get; set; } = DateTime.Today;
        public ObservableCollection<UnclearedTransactionDto> UnclearedTransactions { get; set; } = new();
        public ICommand AutoMatchCommand { get; set; }
        public ICommand CloseReconciliationCommand { get; set; }
        public ICommand ViewReportCommand { get; set; }

        public ReconcileViewModel()
        {
            // TODO: Initialize commands and load accounts/transactions
        }
    }

    public class UnclearedTransactionDto
    {
        public bool IsMatched { get; set; }
        public DateTime Date { get; set; }
        public string Type { get; set; } = "";
        public decimal Amount { get; set; }
    }
}