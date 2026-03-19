using ITEQ.Desktop.Wpf.Commands;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class SalesReceiptViewModel
    {
        public ObservableCollection<CustomerDto> Customers { get; set; } = new();
        public CustomerDto? SelectedCustomer { get; set; }
        public ObservableCollection<SalesReceiptLineDto> ReceiptLines { get; set; } = new();
        public decimal Subtotal { get; set; }
        public decimal TaxTotal { get; set; }
        public decimal Total { get; set; }
        public ICommand PostSaleCommand { get; set; }
        public ICommand PrintReceiptCommand { get; set; }

        public SalesReceiptViewModel()
        {
            // TODO: Initialize command and load customers
            PrintReceiptCommand = new RelayCommand(_ => PrintReceipt());
        }

        private void PrintReceipt()
        {
            // Find the SalesReceiptView visual and print it
            var window = System.Windows.Application.Current.Windows[0];
            var receiptView = FindChild<System.Windows.FrameworkElement>(window, "SalesReceiptView");
            if (receiptView != null)
            {
                var printer = new Services.ReceiptPrinterService();
                printer.PrintReceipt80mm(receiptView);
            }
        }

        private static T? FindChild<T>(System.Windows.DependencyObject parent, string childName) where T : System.Windows.FrameworkElement
        {
            if (parent == null) return null;
            int childrenCount = System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < childrenCount; i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
                if (child is T tChild && tChild.Name == childName)
                    return tChild;
                var result = FindChild<T>(child, childName);
                if (result != null) return result;
            }
            return null;
        }
    }

    public class SalesReceiptLineDto
    {
        public string Item { get; set; } = "";
        public string Description { get; set; } = "";
        public decimal Quantity { get; set; }
        public decimal Rate { get; set; }
        public string TaxCode { get; set; } = "";
    }
}