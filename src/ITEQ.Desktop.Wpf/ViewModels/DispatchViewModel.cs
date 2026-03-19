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
    public class DispatchViewModel : BaseViewModel
    {
        private readonly ApiClient _api;

        private List<DispatchDto> _allItems = new();
        public ObservableCollection<DispatchDto> FilteredItems { get; } = new();

        private string _searchText = "";
        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; OnPropertyChanged(); ApplyFilter(); }
        }

        private int _todayDispatches = 0;
        public int TodayDispatches
        {
            get => _todayDispatches;
            set { _todayDispatches = value; OnPropertyChanged(); }
        }

        private int _enRoute = 0;
        public int EnRoute
        {
            get => _enRoute;
            set { _enRoute = value; OnPropertyChanged(); }
        }

        private int _delivered = 0;
        public int Delivered
        {
            get => _delivered;
            set { _delivered = value; OnPropertyChanged(); }
        }

        private string _statusMessage = "Ready";
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        private string _statusFilter = "All";
        public string StatusFilter
        {
            get => _statusFilter;
            set { _statusFilter = value; OnPropertyChanged(); _ = LoadAsync(); }
        }

        public List<string> StatusOptions { get; } = new() { "All", "PENDING", "ASSIGNED", "IN_TRANSIT", "DELIVERED", "CANCELLED" };

        public ICommand RefreshCommand { get; }
        public ICommand ClearSearchCommand { get; }

        public DispatchViewModel(ApiClient api)
        {
            _api = api;
            RefreshCommand = new AsyncRelayCommand(LoadAsync);
            ClearSearchCommand = new RelayCommand(_ => SearchText = "");
            _ = LoadAsync();
        }

        private string GetStatusFilter()
        {
            return StatusFilter.Equals("All", StringComparison.OrdinalIgnoreCase) ? "" : StatusFilter;
        }

        private async Task LoadAsync()
        {
            StatusMessage = "Loading...";
            try
            {
                FilteredItems.Clear();
                _allItems.Clear();
                var statusFilter = GetStatusFilter();
                var endpoint = string.IsNullOrEmpty(statusFilter)
                    ? "/api/wms/loading-sheets"
                    : $"/api/wms/loading-sheets?status={statusFilter}";
                var resp = await _api.GetAsync(endpoint);
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var list = JsonSerializer.Deserialize<List<DispatchDto>>(json, opts) ?? new();
                    _allItems = list;
                    ApplyFilter();

                    // Calculate KPIs (based on all loaded items, not just filtered)
                    TodayDispatches = _allItems.Count(d => d.CreatedAt.Date == DateTime.Today);
                    EnRoute = _allItems.Count(d => d.Status == "IN_TRANSIT");
                    Delivered = _allItems.Count(d => d.Status == "DELIVERED");

                    StatusMessage = $"{FilteredItems.Count} dispatch(es) loaded.";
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
                : _allItems.Where(x => x.DispatchNo.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.Route.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.Driver.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.Status.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
            foreach (var item in filtered)
                FilteredItems.Add(item);
        }
    }

    public class DispatchDto
    {
        public string Id { get; set; } = "";
        public string Reference { get; set; } = "";          // Loading sheet number (LS-YYYYMMDD-XXXX)
        public string OrderRef { get; set; } = "";           // POS sale number / order reference
        public string Status { get; set; } = "";             // PENDING/ASSIGNED/IN_TRANSIT/DELIVERED/CANCELLED
        public string? Driver { get; set; }
        public string? Vehicle { get; set; }
        public DateTime PlannedDate { get; set; }
        public DateTime? ActualDate { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }

        // UI display properties for compatibility
        public string DispatchNo => Reference;               // Alias for grid
        public DateTime? Date => PlannedDate;                // Alias for date display
        public string Route => Notes ?? "";                  // Use notes as route
        public int OrderCount => 1;                          // Single order per loading sheet
    }
}
