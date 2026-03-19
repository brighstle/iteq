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
    public class WarehouseViewModel : BaseViewModel
    {
        private readonly ApiClient _api;

        private List<WarehouseDto> _allItems = new();
        public ObservableCollection<WarehouseDto> FilteredItems { get; } = new();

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

        public WarehouseViewModel(ApiClient api)
        {
            _api = api;
            RefreshCommand = new AsyncRelayCommand(() => LoadAsync());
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
                var resp = await _api.GetAsync("/api/wms/warehouses");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var list = JsonSerializer.Deserialize<List<WarehouseDto>>(json, opts) ?? new();
                    _allItems = list;
                    ApplyFilter();
                    StatusMessage = $"{FilteredItems.Count} warehouse(s) loaded.";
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
                : _allItems.Where(x => x.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.Code.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
            foreach (var item in filtered)
                FilteredItems.Add(item);
        }
    }

    public class WarehouseDto
    {
        public string Id { get; set; } = "";
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public int BinCount { get; set; }
        public bool IsActive { get; set; }
    }
}
