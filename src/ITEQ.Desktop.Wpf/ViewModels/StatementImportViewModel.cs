using System.Collections.ObjectModel;
using System.Windows.Input;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class StatementImportViewModel
    {
        public ObservableCollection<BankAccountDto> BankAccounts { get; set; } = new();
        public BankAccountDto? SelectedBankAccount { get; set; }
        public ObservableCollection<StatementLineDto> ImportedLines { get; set; } = new();
        public ICommand ChooseFileCommand { get; set; }
        public ICommand ImportCommand { get; set; }

        public StatementImportViewModel()
        {
            // TODO: Initialize commands and load accounts
        }
    }

    public class StatementLineDto
    {
        public string Date { get; set; } = "";
        public decimal Amount { get; set; }
        public string Reference { get; set; } = "";
        public string Status { get; set; } = "";
    }
}