using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ITEQ.Client.Common;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class BankingView : UserControl
    {
        private readonly ApiClient _api;
        private List<TransactionRow> _rows = new();

        public BankingView()
        {
            InitializeComponent();
            _api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (token != null) _api.SetToken(token);
            Loaded += async (_, _) => await LoadAsync();
        }

        private async Task LoadAsync()
        {
            StatusText.Text = "Loading...";
            try
            {
                var resp = await _api.GetAsync("/api/erp/payments");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var payments = JsonSerializer.Deserialize<List<PaymentDto>>(json, opts) ?? new();
                    _rows = payments.Select(p => new TransactionRow
                    {
                        Date = p.PaymentDate,
                        Reference = p.SaleNo,
                        Type = "Payment",
                        Description = $"Payment - {p.Method}",
                        Debit = 0m,
                        Credit = p.Amount,
                        Account = "Accounts Receivable",
                        Method = p.Method,
                        RunningBalance = p.RunningBalance
                    }).ToList();
                    TransactionsGrid.ItemsSource = _rows;
                    FooterText.Text = $"{_rows.Count} transaction(s) loaded.";
                }
                else
                {
                    FooterText.Text = $"Server returned {(int)resp.StatusCode}.";
                }
            }
            catch (Exception ex)
            {
                FooterText.Text = $"Load error: {ex.Message}";
            }
            StatusText.Text = string.Empty;
        }

        private void ManualEntry_Click(object s, RoutedEventArgs e)
            => MessageBox.Show("Manual entry — coming soon.", "Banking", MessageBoxButton.OK, MessageBoxImage.Information);

        private void Reconcile_Click(object s, RoutedEventArgs e)
            => MessageBox.Show("Reconciliation — coming soon.", "Banking", MessageBoxButton.OK, MessageBoxImage.Information);

        private void Export_Click(object s, RoutedEventArgs e)
            => MessageBox.Show("Export — coming soon.", "Banking", MessageBoxButton.OK, MessageBoxImage.Information);

        private void Refresh_Click(object s, RoutedEventArgs e) => _ = LoadAsync();

        // Navigation handlers
        private void Navigate_Banking(object s, RoutedEventArgs e) => MessageBox.Show("Banking view selected", "Banking", MessageBoxButton.OK);
        private void Navigate_BankRegister(object s, RoutedEventArgs e) => MessageBox.Show("Bank Register feature", "Banking", MessageBoxButton.OK);
        private void Navigate_Reconcile(object s, RoutedEventArgs e) => MessageBox.Show("Reconciliation feature", "Banking", MessageBoxButton.OK);

        private class TransactionRow
        {
            public DateTime Date { get; set; }
            public string Reference { get; set; } = string.Empty;
            public string Type { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public decimal Debit { get; set; }
            public decimal Credit { get; set; }
            public string Account { get; set; } = string.Empty;
            public string Method { get; set; } = string.Empty;
            public decimal RunningBalance { get; set; }
        }

        private class PaymentDto
        {
            public string Id { get; set; } = string.Empty;
            public string SaleNo { get; set; } = string.Empty;
            public decimal Amount { get; set; }
            public string Method { get; set; } = string.Empty;
            public string? Reference { get; set; }
            public DateTime PaymentDate { get; set; }
            public decimal RunningBalance { get; set; }
        }
    }
}
