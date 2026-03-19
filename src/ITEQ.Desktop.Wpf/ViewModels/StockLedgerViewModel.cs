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
    public class StockLedgerViewModel : BaseViewModel
    {
        private readonly ApiClient _api;

        private List<StockLedgerDto> _allItems = new();
        public ObservableCollection<StockLedgerDto> FilteredItems { get; } = new();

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

        private DateTime _dateFrom = DateTime.Today.AddDays(-30);
        public DateTime DateFrom
        {
            get => _dateFrom;
            set { _dateFrom = value; OnPropertyChanged(); }
        }

        private DateTime _dateTo = DateTime.Today;
        public DateTime DateTo
        {
            get => _dateTo;
            set { _dateTo = value; OnPropertyChanged(); }
        }

        private string _itemSkuFilter = "";
        public string ItemSkuFilter
        {
            get => _itemSkuFilter;
            set { _itemSkuFilter = value; OnPropertyChanged(); }
        }

        public ICommand RefreshCommand { get; }
        public ICommand ClearSearchCommand { get; }
        public ICommand ApplyDateFilterCommand { get; }
        public ICommand ExportCsvCommand { get; }

        public StockLedgerViewModel(ApiClient api)
        {
            _api = api;
            RefreshCommand = new AsyncRelayCommand(LoadAsync);
            ClearSearchCommand = new RelayCommand(_ => SearchText = "");
            ApplyDateFilterCommand = new AsyncRelayCommand(LoadAsync);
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
                var endpoint = $"/api/inventory/ledger?from={DateFrom:yyyy-MM-dd}&to={DateTo:yyyy-MM-dd}";
                if (!string.IsNullOrWhiteSpace(ItemSkuFilter))
                    endpoint += $"&sku={Uri.EscapeDataString(ItemSkuFilter)}";
                var resp = await _api.GetAsync(endpoint);
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var list = JsonSerializer.Deserialize<List<StockLedgerDto>>(json, opts) ?? new();
                    _allItems = list;
                    ApplyFilter();
                    StatusMessage = $"{FilteredItems.Count} ledger entry/entries loaded.";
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
                : _allItems.Where(x => x.Reference.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.ItemSku.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.ItemName.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.Warehouse.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
            foreach (var item in filtered)
                FilteredItems.Add(item);
        }

        private void ExportToCsv()
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv",
                FileName = "stock_ledger.csv"
            };
            if (dlg.ShowDialog() != true) return;

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Date,Reference,Type,Item SKU,Item Name,Warehouse,Qty In,Qty Out,Balance,Created By");
            foreach (var item in FilteredItems)
                sb.AppendLine($"{item.Date:yyyy-MM-dd},\"{item.Reference}\",\"{item.TransactionType}\",\"{item.ItemSku}\",\"{item.ItemName}\",\"{item.Warehouse}\",{item.QtyIn:F2},{item.QtyOut:F2},{item.Balance:F2},\"{item.CreatedBy}\"");

            System.IO.File.WriteAllText(dlg.FileName, sb.ToString());
            StatusMessage = $"Exported {FilteredItems.Count} ledger entry/entries to {System.IO.Path.GetFileName(dlg.FileName)}";
        }
    }

    public class StockLedgerDto
    {
        public DateTime Date { get; set; }
        public string Reference { get; set; } = "";
        public string TransactionType { get; set; } = "";
        public string ItemSku { get; set; } = "";
        public string ItemName { get; set; } = "";
        public string Warehouse { get; set; } = "";
        public decimal QtyIn { get; set; }
        public decimal QtyOut { get; set; }
        public decimal Balance { get; set; }
        public string CreatedBy { get; set; } = "";
    }
}
