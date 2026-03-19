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
    public class StockAdjustViewModel : BaseViewModel
    {
        private readonly ApiClient _api;

        private List<StockAdjustmentDto> _allItems = new();
        public ObservableCollection<StockAdjustmentDto> FilteredItems { get; } = new();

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

        public StockAdjustViewModel(ApiClient api)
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
                var resp = await _api.GetAsync("/api/inventory/adjustments");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var list = JsonSerializer.Deserialize<List<StockAdjustmentDto>>(json, opts) ?? new();
                    _allItems = list;
                    ApplyFilter();
                    StatusMessage = $"{FilteredItems.Count} adjustment(s) loaded.";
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
                : _allItems.Where(x => x.AdjNo.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.ItemSku.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.ItemName.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.Reason.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.AdjustedBy.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
            foreach (var item in filtered)
                FilteredItems.Add(item);
        }
    }

    public class StockAdjustmentDto
    {
        public string AdjNo { get; set; } = "";
        public DateTime Date { get; set; }
        public string ItemSku { get; set; } = "";
        public string ItemName { get; set; } = "";
        public string Warehouse { get; set; } = "";
        public string Reason { get; set; } = "";
        public decimal QtyAdjusted { get; set; }
        public string AdjustedBy { get; set; } = "";
        public string Status { get; set; } = "";
    }
}
