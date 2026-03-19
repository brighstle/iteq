using ITEQ.Desktop.Wpf.Commands;
using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Threading.Tasks;
using ITEQ.Client.Common;
using ITEQ.Client.Common.Models;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class MakeDepositViewModel : BaseViewModel
    {
        public ObservableCollection<ITEQ.Client.Common.Models.BankAccountDto> BankAccounts { get; set; }
        public ITEQ.Client.Common.Models.BankAccountDto SelectedBankAccount { get; set; }
        public string ReceivedFrom { get; set; }
        public string DepositAccount { get; set; }
        public decimal Amount { get; set; }
        public string Memo { get; set; }
        public ICommand MakeDepositCommand { get; }

        private readonly BankingClient _bankingClient;

        public MakeDepositViewModel(BankingClient bankingClient)
        {
            _bankingClient = bankingClient;
            MakeDepositCommand = new AsyncRelayCommand(MakeDepositAsync);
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

        private async Task MakeDepositAsync()
        {
            var deposit = new MakeDepositDto
            {
                BankAccountId = SelectedBankAccount?.Id,
                ReceivedFrom = ReceivedFrom,
                DepositAccount = DepositAccount,
                Amount = Amount,
                Memo = Memo
            };
            await _bankingClient.MakeDepositAsync(deposit);
            // Optionally: Notify user, clear fields, etc.
        }
    }
}
