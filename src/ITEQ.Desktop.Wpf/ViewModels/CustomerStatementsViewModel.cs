using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.Commands;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class CustomerStatementsViewModel : BaseViewModel
    {
        private readonly ApiClient _api;

        private List<CustomerStatementDto> _allItems = new();
        public ObservableCollection<CustomerStatementDto> FilteredItems { get; } = new();

        private string _searchText = "";
        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; OnPropertyChanged(); ApplyFilter(); }
        }

        private string _statusMessage = "Ready";
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        private string _totalOutstanding = "KES 0";
        public string TotalOutstanding
        {
            get => _totalOutstanding;
            set { _totalOutstanding = value; OnPropertyChanged(); }
        }

        private string _totalOverdue = "KES 0";
        public string TotalOverdue
        {
            get => _totalOverdue;
            set { _totalOverdue = value; OnPropertyChanged(); }
        }

        private int _overdueCount = 0;
        public int OverdueCount
        {
            get => _overdueCount;
            set { _overdueCount = value; OnPropertyChanged(); }
        }

        public ICommand RefreshCommand { get; }
        public ICommand ClearSearchCommand { get; }
        public ICommand ExportCsvCommand { get; }

        public CustomerStatementsViewModel(ApiClient api)
        {
            _api = api;
            RefreshCommand = new AsyncRelayCommand(LoadAsync);
            ClearSearchCommand = new RelayCommand(_ => SearchText = "");
            ExportCsvCommand = new RelayCommand(_ => ExportToCsv());
            _ = LoadAsync();
        }

        private async Task LoadAsync()
        {
            StatusMessage = "Loading...";
            try
            {
                FilteredItems.Clear();
                _allItems.Clear();
                var resp = await _api.GetAsync("/api/accounting/ar/statements");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var list = JsonSerializer.Deserialize<List<CustomerStatementDto>>(json, opts) ?? new();
                    _allItems = list;
                    ApplyFilter();

                    // Calculate KPIs
                    TotalOutstanding = $"KES {_allItems.Sum(x => x.Balance):N0}";
                    TotalOverdue = $"KES {_allItems.Sum(x => Math.Max(0, x.Balance)):N0}";
                    OverdueCount = _allItems.Count(x => x.Balance > 0);

                    StatusMessage = $"{FilteredItems.Count} customer statement(s) loaded.";
                }
                else
                    StatusMessage = $"Error: {resp.StatusCode}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
            }
        }

        private void ApplyFilter()
        {
            FilteredItems.Clear();
            var filtered = string.IsNullOrWhiteSpace(SearchText)
                ? _allItems
                : _allItems.Where(x => x.CustomerName.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.CustomerCode.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
            foreach (var item in filtered)
                FilteredItems.Add(item);
        }

        private void ExportToCsv()
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv",
                FileName = "customer_statements.csv"
            };
            if (dlg.ShowDialog() != true) return;

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Customer Name,Customer Code,Total Sales,Total Paid,Balance,Transaction Count");
            foreach (var item in FilteredItems)
                sb.AppendLine($"\"{item.CustomerName}\",\"{item.CustomerCode}\",{item.TotalSales:F2},{item.TotalPaid:F2},{item.Balance:F2},{item.TransactionCount}");

            System.IO.File.WriteAllText(dlg.FileName, sb.ToString());
            StatusMessage = $"Exported {FilteredItems.Count} customer statement(s) to {System.IO.Path.GetFileName(dlg.FileName)}";
        }
    }

    public class CustomerStatementDto
    {
        public long CustomerId { get; set; }
        public string CustomerName { get; set; } = "";
        public string CustomerCode { get; set; } = "";
        public decimal TotalSales { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal Balance { get; set; }
        public int TransactionCount { get; set; }
        public DateTime? LastTransactionDate { get; set; }
    }
}
