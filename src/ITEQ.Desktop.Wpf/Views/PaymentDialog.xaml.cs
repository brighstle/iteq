using System;
using System.Windows;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class PaymentDialog : Window
    {
        private readonly decimal _total;

        public string PaymentMethod { get; private set; } = "CASH";
        public decimal AmountPaid { get; private set; }
        public decimal ChangeDue { get; private set; }
        public string Reference { get; private set; } = "";

        public PaymentDialog(decimal total)
        {
            InitializeComponent();
            _total = total;
            TotalText.Text = $"KES {total:N2}";
            AmountPaidBox.Text = total.ToString("N2");
            AmountPaid = total;
            ChangeDue = 0m;
        }

        private void PayMethod_Checked(object sender, RoutedEventArgs e)
        {
            if (ReferencePanel == null || ChangeDuePanel == null) return;
            bool needsRef = CardRadio.IsChecked == true || MpesaRadio.IsChecked == true;
            bool isCash = CashRadio.IsChecked == true;
            ReferencePanel.Visibility = needsRef ? Visibility.Visible : Visibility.Collapsed;
            ChangeDuePanel.Visibility = isCash ? Visibility.Visible : Visibility.Collapsed;
            UpdateChangeDue();
        }

        private void Amount_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (decimal.TryParse(AmountPaidBox.Text, out var amt))
                AmountPaid = amt;
            UpdateChangeDue();
        }

        private void UpdateChangeDue()
        {
            if (ChangeDueText == null) return;
            if (decimal.TryParse(AmountPaidBox.Text, out var amt))
            {
                ChangeDue = CashRadio.IsChecked == true ? Math.Max(0, amt - _total) : 0m;
                ChangeDueText.Text = $"KES {ChangeDue:N2}";
            }
        }

        private void Pay_Click(object sender, RoutedEventArgs e)
        {
            if (!decimal.TryParse(AmountPaidBox.Text, out var amt) || amt <= 0)
            {
                MessageBox.Show("Please enter a valid amount.", "Invalid Amount",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // For cash, warn if underpayment but allow it
            if (CashRadio.IsChecked == true && amt < _total)
            {
                var result = MessageBox.Show(
                    $"Amount paid (KES {amt:N2}) is less than total (KES {_total:N2}).\n\nProceed anyway?",
                    "Insufficient Payment", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result != MessageBoxResult.Yes)
                    return;
            }

            AmountPaid = amt;
            PaymentMethod = CashRadio.IsChecked == true ? "CASH"
                          : CardRadio.IsChecked == true ? "CARD"
                          : "MPESA";

            // Calculate change due for cash payments
            ChangeDue = PaymentMethod == "CASH" ? Math.Max(0, amt - _total) : 0m;

            Reference = ReferenceBox?.Text ?? "";
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
