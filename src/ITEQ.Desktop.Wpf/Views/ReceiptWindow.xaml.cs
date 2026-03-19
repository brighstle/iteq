using System;
using System.Windows;
using System.Windows.Controls;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class ReceiptWindow : Window
    {
        private readonly ReceiptData _receipt;

        public ReceiptWindow(ReceiptData receipt)
        {
            InitializeComponent();
            _receipt = receipt;
            LoadReceiptData();
        }

        private void LoadReceiptData()
        {
            SaleNoText.Text = _receipt.SaleNo;
            SaleDateText.Text = _receipt.SaleDate.ToString("MMM dd, yyyy HH:mm");
            CashierText.Text = string.IsNullOrWhiteSpace(_receipt.Cashier) ? "UNNAMED" : _receipt.Cashier;
            CustomerText.Text = _receipt.CustomerName;

            // Items
            ItemsPanel.ItemsSource = _receipt.Items;

            // Totals
            SubtotalText.Text = $"${_receipt.Subtotal:N2}";
            DiscountText.Text = _receipt.DiscountAmount > 0 ? $"−${_receipt.DiscountAmount:N2}" : "$0.00";
            TaxText.Text = $"${_receipt.TaxAmount:N2}";
            TotalText.Text = $"${_receipt.Total:N2}";

            // Payment
            PaymentMethodText.Text = _receipt.PaymentMethod.ToUpperInvariant();
            AmountPaidText.Text = $"${_receipt.AmountPaid:N2}";

            // Change Due (cash only)
            if (_receipt.PaymentMethod.ToUpperInvariant() == "CASH" && _receipt.ChangeDue > 0)
            {
                ChangeDueRow.Visibility = Visibility.Visible;
                ChangeDueText.Text = $"${_receipt.ChangeDue:N2}";
            }

            // Reference (card/mpesa)
            if (!string.IsNullOrWhiteSpace(_receipt.Reference))
            {
                ReferenceText.Text = $"Ref: {_receipt.Reference}";
            }
        }

        public void PrintReceipt()
        {
            try
            {
                var printDialog = new PrintDialog();
                if (printDialog.ShowDialog() != true)
                    return;

                printDialog.PrintVisual(ReceiptPanel, "ITEQ Receipt");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Print failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Print_Click(object sender, RoutedEventArgs e)
        {
            PrintReceipt();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
