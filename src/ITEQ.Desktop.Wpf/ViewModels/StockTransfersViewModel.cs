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
    public class StockTransfersViewModel : BaseViewModel
    {
        private readonly ApiClient _api;

        private List<StockTransferDto> _allItems = new();
        public ObservableCollection<StockTransferDto> FilteredItems { get; } = new();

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

        public ICommand RefreshCommand { get; }
        public ICommand ClearSearchCommand { get; }

        public StockTransfersViewModel(ApiClient api)
        {
            _api = api;
            RefreshCommand = new AsyncRelayCommand(LoadAsync);
            ClearSearchCommand = new RelayCommand(_ => SearchText = "");
            _ = LoadAsync();
        }

        private async Task LoadAsync()
        {
            StatusMessage = "Loading...";
            try
            {
                FilteredItems.Clear();
                _allItems.Clear();
                var resp = await _api.GetAsync("/api/inventory/transfers");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var list = JsonSerializer.Deserialize<List<StockTransferDto>>(json, opts) ?? new();
                    _allItems = list;
                    ApplyFilter();
                    StatusMessage = $"{FilteredItems.Count} transfer(s) loaded.";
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
                : _allItems.Where(x => x.TransferNo.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.FromWarehouse.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.ToWarehouse.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.ItemSku.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
            foreach (var item in filtered)
                FilteredItems.Add(item);
        }
    }

    public class StockTransferDto
    {
        public string TransferNo { get; set; } = "";
        public DateTime Date { get; set; }
        public string FromWarehouse { get; set; } = "";
        public string ToWarehouse { get; set; } = "";
        public string ItemSku { get; set; } = "";
        public string ItemName { get; set; } = "";
        public decimal Qty { get; set; }
        public string Status { get; set; } = "";
        public string RequestedBy { get; set; } = "";
    }
}
