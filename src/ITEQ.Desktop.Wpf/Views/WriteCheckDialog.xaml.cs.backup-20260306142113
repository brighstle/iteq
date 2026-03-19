using System;
using System.Windows;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class WriteCheckDialog : Window
    {
        public decimal Amount { get; private set; }
        public string PayTo { get; private set; } = string.Empty;
        public string Account { get; private set; } = string.Empty;
        public string Memo { get; private set; } = string.Empty;
        public DateTime Date { get; private set; }

        public WriteCheckDialog()
        {
            InitializeComponent();
            DatePicker.SelectedDate = DateTime.Today;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = string.Empty;
            if (!decimal.TryParse(AmountBox.Text, out var amt) || amt <= 0)
            {
                ErrorText.Text = "Enter a valid amount.";
                return;
            }
            Amount = amt;
            PayTo = PayToBox.Text.Trim();
            Account = (AccountBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString() ?? "Cash in Hand";
            Memo = MemoBox.Text.Trim();
            Date = DatePicker.SelectedDate ?? DateTime.Today;
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
