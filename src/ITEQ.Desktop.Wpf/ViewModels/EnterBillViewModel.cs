using System.Collections.ObjectModel;
using System.Windows.Input;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class EnterBillViewModel
    {
        public ObservableCollection<VendorDto> Vendors { get; set; } = new();
        public VendorDto? SelectedVendor { get; set; }
        public ObservableCollection<BillLineDto> BillLines { get; set; } = new();
        public decimal Subtotal { get; set; }
        public decimal TaxTotal { get; set; }
        public decimal Total { get; set; }
        public ICommand SaveDraftCommand { get; set; }
        public ICommand PostCommand { get; set; }
        public ICommand VoidCommand { get; set; }

        public EnterBillViewModel()
        {
            // TODO: Initialize commands and load vendors
        }
    }

    public class BillLineDto
    {
        public string ExpenseAccount { get; set; } = "";
        public string Memo { get; set; } = "";
        public decimal Amount { get; set; }
        public string TaxCode { get; set; } = "";
    }
}