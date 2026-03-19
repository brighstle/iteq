using System;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class ReceivePaymentViewModel
    {
        public ObservableCollection<CustomerDto> Customers { get; set; } = new();
        public CustomerDto? SelectedCustomer { get; set; }
        public ObservableCollection<OpenInvoiceDto> OpenInvoices { get; set; } = new();
        public ObservableCollection<string> PaymentMethods { get; set; } = new() { "Cash", "Cheque", "Bank Transfer" };
        public string? SelectedPaymentMethod { get; set; }
        public DateTime PaymentDate { get; set; } = DateTime.Today;
        public ICommand PostPaymentCommand { get; set; }

        public ReceivePaymentViewModel()
        {
            // TODO: Initialize commands and load customers/invoices
        }
    }

    public class OpenInvoiceDto
    {
        public bool IsSelected { get; set; }
        public string InvoiceNo { get; set; } = "";
        public decimal AmountDue { get; set; }
        public decimal PaymentAmount { get; set; }
    }
}