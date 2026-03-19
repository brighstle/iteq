using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Linq;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.Commands;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class SalesHistoryViewModel : INotifyPropertyChanged
    {
        private readonly ApiClient _api;
        private ObservableCollection<SalesRecord> _salesHistory = new();
        private DateTime _dateFrom = DateTime.Today.AddMonths(-1);
        private DateTime _dateTo = DateTime.Today;
        private string _searchReceipt = "";
        private string _statusMessage = "Ready";

        public ObservableCollection<SalesRecord> SalesHistory
        {
            get => _salesHistory;
            set { _salesHistory = value; OnChanged(); }
        }

        public DateTime DateFrom
        {
            get => _dateFrom;
            set { _dateFrom = value; OnChanged(); }
        }

        public DateTime DateTo
        {
            get => _dateTo;
            set { _dateTo = value; OnChanged(); }
        }

        public string SearchReceipt
        {
            get => _searchReceipt;
            set { _searchReceipt = value; OnChanged(); }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnChanged(); }
        }

        public RelayCommand SearchCommand { get; }

        public SalesHistoryViewModel(ApiClient api)
        {
            _api = api;

            SearchCommand = new RelayCommand(_ => SearchSales(), _ => true);

            // Load sales on init
            Task.Run(async () => {
                try { await LoadSalesAsync(); }
                catch (Exception ex) { StatusMessage = $"Error loading sales: {ex.Message}"; }
            });
        }

        public async Task LoadSalesAsync()
        {
            StatusMessage = "Loading sales history...";
            try
            {
                var dateFromStr = DateFrom.ToString("yyyy-MM-dd");
                var dateToStr = DateTo.ToString("yyyy-MM-dd");
                var res = await _api.GetAsync($"/api/pos/sales?dateFrom={dateFromStr}&dateTo={dateToStr}");
                if (res.IsSuccessStatusCode)
                {
                    var json = await res.Content.ReadAsStringAsync();
                    var sales = System.Text.Json.JsonSerializer.Deserialize<SalesRecord[]>(json) ?? Array.Empty<SalesRecord>();
                    SalesHistory = new ObservableCollection<SalesRecord>(sales);
                    StatusMessage = $"Loaded {SalesHistory.Count} sales records";
                }
                else
                {
                    StatusMessage = $"Error: {res.StatusCode}";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Failed to load sales: {ex.Message}";
            }
        }

        public void SearchSales()
        {
            if (string.IsNullOrWhiteSpace(SearchReceipt))
            {
                Task.Run(async () => await LoadSalesAsync());
                return;
            }

            var filtered = SalesHistory.Where(s =>
                s.ReceiptNo.Contains(SearchReceipt, StringComparison.OrdinalIgnoreCase)).ToList();
            SalesHistory = new ObservableCollection<SalesRecord>(filtered);
            StatusMessage = $"Found {SalesHistory.Count} matching receipts";
        }

        public async Task ViewReceiptAsync(SalesRecord sale)
        {
            if (sale == null) return;
            StatusMessage = $"Viewing receipt {sale.ReceiptNo}...";
            // In a real app, open a receipt detail dialog
            await Task.CompletedTask;
        }

        public async Task PrintReceiptAsync(SalesRecord sale)
        {
            if (sale == null) return;
            StatusMessage = $"Printing receipt {sale.ReceiptNo}...";
            // In a real app, send to printer
            await Task.CompletedTask;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class SalesRecord
    {
        public Guid Id { get; set; }
        public string ReceiptNo { get; set; } = "";
        public DateTime SoldAt { get; set; }
        public decimal GrandTotal { get; set; }
        public string Status { get; set; } = "";
    }
}
