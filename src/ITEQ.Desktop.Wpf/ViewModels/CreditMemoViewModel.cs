using System.Collections.ObjectModel;
using System.Windows.Input;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class CreditMemoViewModel
    {
        public ObservableCollection<CustomerDto> Customers { get; set; } = new();
        public CustomerDto? SelectedCustomer { get; set; }
        public ObservableCollection<CreditMemoLineDto> CreditMemoLines { get; set; } = new();
        public decimal Subtotal { get; set; }
        public decimal TaxTotal { get; set; }
        public decimal Total { get; set; }
        public ICommand PostCommand { get; set; }
        public ICommand VoidCommand { get; set; }

        public CreditMemoViewModel()
        {
            // TODO: Initialize commands and load customers
        }
    }

    public class CreditMemoLineDto
    {
        public string Item { get; set; } = "";
        public string Description { get; set; } = "";
        public decimal Quantity { get; set; }
        public decimal Rate { get; set; }
        public string TaxCode { get; set; } = "";
    }
}