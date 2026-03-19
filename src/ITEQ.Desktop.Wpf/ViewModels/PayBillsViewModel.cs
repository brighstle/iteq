using System.Collections.ObjectModel;
using System.Windows.Input;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class PayBillsViewModel
    {
        public ObservableCollection<VendorDto> Vendors { get; set; } = new();
        public VendorDto? SelectedVendor { get; set; }
        public ObservableCollection<UnpaidBillDto> UnpaidBills { get; set; } = new();
        public ObservableCollection<BankAccountDto> BankAccounts { get; set; } = new();
        public BankAccountDto? SelectedBankAccount { get; set; }
        public ICommand PostPaymentCommand { get; set; }

        public PayBillsViewModel()
        {
            // TODO: Initialize commands and load vendors/bills/accounts
        }
    }

    public class UnpaidBillDto
    {
        public bool IsSelected { get; set; }
        public string BillNo { get; set; } = "";
        public decimal AmountDue { get; set; }
        public decimal PaymentAmount { get; set; }
    }

    public class BankAccountDto
    {
        public string Name { get; set; } = "";
    }
}