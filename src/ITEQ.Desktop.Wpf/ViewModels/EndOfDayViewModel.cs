using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.Commands;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class EndOfDayViewModel : INotifyPropertyChanged
    {
        private readonly ApiClient _api;
        private decimal _totalSales;
        private int _transactionCount;
        private decimal _totalTax;
        private string _currentShiftId = "";
        private DateTime _openedTime = DateTime.Now;
        private string _cashierName = "";
        private string _terminalId = "";
        private ObservableCollection<PaymentMethod> _paymentMethods = new();
        private string _statusMessage = "Ready";

        public decimal TotalSales
        {
            get => _totalSales;
            set { _totalSales = value; OnChanged(); }
        }

        public int TransactionCount
        {
            get => _transactionCount;
            set { _transactionCount = value; OnChanged(); }
        }

        public decimal TotalTax
        {
            get => _totalTax;
            set { _totalTax = value; OnChanged(); }
        }

        public string CurrentShiftId
        {
            get => _currentShiftId;
            set { _currentShiftId = value; OnChanged(); }
        }

        public DateTime OpenedTime
        {
            get => _openedTime;
            set { _openedTime = value; OnChanged(); }
        }

        public string CashierName
        {
            get => _cashierName;
            set { _cashierName = value; OnChanged(); }
        }

        public string TerminalId
        {
            get => _terminalId;
            set { _terminalId = value; OnChanged(); }
        }

        public ObservableCollection<PaymentMethod> PaymentMethods
        {
            get => _paymentMethods;
            set { _paymentMethods = value; OnChanged(); }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnChanged(); }
        }

        public AsyncRelayCommand PrintZReportCommand { get; }
        public AsyncRelayCommand ExportSummaryCommand { get; }
        public AsyncRelayCommand CloseShiftCommand { get; }

        public EndOfDayViewModel(ApiClient api)
        {
            _api = api;

            PrintZReportCommand = new AsyncRelayCommand(() => PrintZReportAsync());
            ExportSummaryCommand = new AsyncRelayCommand(() => ExportSummaryAsync());
            CloseShiftCommand = new AsyncRelayCommand(() => CloseShiftAsync());

            // Load daily summary on init
            Task.Run(async () => {
                try { await LoadDailySummaryAsync(); }
                catch (Exception ex) { StatusMessage = $"Error loading summary: {ex.Message}"; }
            });
        }

        public async Task LoadDailySummaryAsync()
        {
            StatusMessage = "Loading daily summary...";
            try
            {
                var res = await _api.GetAsync("/api/pos/daily-summary");
                if (res.IsSuccessStatusCode)
                {
                    var json = await res.Content.ReadAsStringAsync();
                    var summary = System.Text.Json.JsonSerializer.Deserialize<DailySummary>(json);
                    if (summary != null)
                    {
                        TotalSales = summary.TotalRevenue;
                        TransactionCount = summary.TransactionCount;
                        TotalTax = summary.TotalTax;
                        CurrentShiftId = summary.ShiftId;
                        OpenedTime = summary.ShiftOpenedAt;
                        CashierName = summary.CashierName;
                        TerminalId = summary.TerminalId;

                        // Parse payment methods
                        if (summary.PaymentMethods != null)
                        {
                            PaymentMethods = new ObservableCollection<PaymentMethod>(summary.PaymentMethods);
                        }

                        StatusMessage = "Daily summary loaded successfully";
                    }
                }
                else
                {
                    StatusMessage = $"Error: {res.StatusCode}";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Failed to load summary: {ex.Message}";
            }
        }

        public async Task PrintZReportAsync()
        {
            StatusMessage = "Printing Z-Report...";
            try
            {
                // In a real app, this would send to printer
                await Task.Delay(1000);
                StatusMessage = "Z-Report printed successfully";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error printing: {ex.Message}";
            }
        }

        public async Task ExportSummaryAsync()
        {
            StatusMessage = "Exporting daily summary...";
            try
            {
                // In a real app, this would export to CSV/PDF
                await Task.Delay(1000);
                StatusMessage = "Daily summary exported successfully";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error exporting: {ex.Message}";
            }
        }

        public async Task CloseShiftAsync()
        {
            StatusMessage = "Closing shift...";
            try
            {
                var req = new { ShiftId = CurrentShiftId, Totals = TotalSales };
                var json = System.Text.Json.JsonSerializer.Serialize(req);
                var res = await _api.PostAsync("/api/pos/shifts/close", json);
                if (res.IsSuccessStatusCode)
                {
                    StatusMessage = "Shift closed successfully";
                }
                else
                {
                    StatusMessage = $"Error: {res.StatusCode}";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Failed to close shift: {ex.Message}";
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class DailySummary
    {
        public decimal TotalRevenue { get; set; }
        public int TransactionCount { get; set; }
        public decimal TotalTax { get; set; }
        public string ShiftId { get; set; } = "";
        public DateTime ShiftOpenedAt { get; set; }
        public string CashierName { get; set; } = "";
        public string TerminalId { get; set; } = "";
        public PaymentMethod[] PaymentMethods { get; set; } = Array.Empty<PaymentMethod>();
    }

    public class PaymentMethod
    {
        public string Method { get; set; } = "";
        public decimal Amount { get; set; }
        public int Count { get; set; }
    }
}
