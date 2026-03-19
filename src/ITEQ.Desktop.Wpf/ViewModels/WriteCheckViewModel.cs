using ITEQ.Desktop.Wpf.Commands;
using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Threading.Tasks;
using ITEQ.Client.Common;
using ITEQ.Client.Common.Models;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class WriteCheckViewModel : BaseViewModel
    {
        public ObservableCollection<ITEQ.Client.Common.Models.BankAccountDto> BankAccounts { get; set; }
        public ITEQ.Client.Common.Models.BankAccountDto SelectedBankAccount { get; set; }
        public string Payee { get; set; }
        public string ExpenseAccount { get; set; }
        public decimal Amount { get; set; }
        public string Memo { get; set; }
        public ICommand WriteCheckCommand { get; }

        private readonly BankingClient _bankingClient;

        public WriteCheckViewModel(BankingClient bankingClient)
        {
            _bankingClient = bankingClient;
            WriteCheckCommand = new AsyncRelayCommand(WriteCheckAsync);
            BankAccounts = new ObservableCollection<ITEQ.Client.Common.Models.BankAccountDto>();
            LoadBankAccounts();
        }

        private async void LoadBankAccounts()
        {
            var accounts = await _bankingClient.GetBankAccountsAsync();
            BankAccounts.Clear();
            foreach (var acc in accounts)
                BankAccounts.Add(acc);
        }

        private async Task WriteCheckAsync()
        {
            var check = new WriteCheckDto
            {
                BankAccountId = SelectedBankAccount?.Id,
                Payee = Payee,
                ExpenseAccount = ExpenseAccount,
                Amount = Amount,
                Memo = Memo
            };
            await _bankingClient.WriteCheckAsync(check);
            // Optionally: Notify user, clear fields, etc.
        }
    }
}
