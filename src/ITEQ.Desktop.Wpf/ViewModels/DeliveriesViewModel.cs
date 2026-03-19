using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.Commands;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class DeliveriesViewModel : BaseViewModel
    {
        private readonly ApiClient _api;

        private List<DeliveryDto> _allItems = new();
        public ObservableCollection<DeliveryDto> FilteredItems { get; } = new();

        private string _searchText = "";
        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; OnPropertyChanged(); ApplyFilter(); }
        }

        private string _selectedStatus = "All";               // Filter by loading sheet status
        public string SelectedStatus
        {
            get => _selectedStatus;
            set { _selectedStatus = value; OnPropertyChanged(); ApplyFilter(); }
        }

        public List<string> StatusOptions { get; } = new()
        {
            "All", "PENDING", "ASSIGNED", "IN_TRANSIT", "DELIVERED", "CANCELLED"
        };

        // ─ View Mode Properties ─────────────────────
        private ObservableCollection<string> _viewModes = new();
        public ObservableCollection<string> ViewModes
        {
            get => _viewModes;
            set { _viewModes = value; OnPropertyChanged(); }
        }

        private string _selectedViewMode = "By Loading Sheet";
        public string SelectedViewMode
        {
            get => _selectedViewMode;
            set { _selectedViewMode = value; OnPropertyChanged(); }
        }

        private ObservableCollection<string> _routes = new();
        public ObservableCollection<string> Routes
        {
            get => _routes;
            set { _routes = value; OnPropertyChanged(); }
        }

        private string _selectedRoute = "";
        public string SelectedRoute
        {
            get => _selectedRoute;
            set { _selectedRoute = value; OnPropertyChanged(); }
        }

        private ObservableCollection<DriverDto> _drivers = new();
        public ObservableCollection<DriverDto> Drivers
        {
            get => _drivers;
            set { _drivers = value; OnPropertyChanged(); }
        }

        private DriverDto? _selectedDriver = null;
        public DriverDto? SelectedDriver
        {
            get => _selectedDriver;
            set { _selectedDriver = value; OnPropertyChanged(); }
        }

        private DateTime? _fromDate = DateTime.Now.AddDays(-30);
        public DateTime? FromDate
        {
            get => _fromDate;
            set { _fromDate = value; OnPropertyChanged(); }
        }

        private DateTime? _toDate = DateTime.Now;
        public DateTime? ToDate
        {
            get => _toDate;
            set { _toDate = value; OnPropertyChanged(); }
        }

        private string _statusMessage = "Ready";
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        private DeliveryDto? _selectedItem = null;

        public ICommand RefreshCommand { get; }
        public ICommand ClearSearchCommand { get; }
        public ICommand UpdateStatusCommand { get; }

        public DeliveriesViewModel(ApiClient api)
        {
            _api = api;
            RefreshCommand = new AsyncRelayCommand(LoadAsync);
            ClearSearchCommand = new RelayCommand(_ => SearchText = "");
            UpdateStatusCommand = new RelayCommand(_ => _ = UpdateLoadingSheetStatusAsync(_selectedItem));
            _ = LoadAsync();
        }

        public void SetSelectedItem(DeliveryDto? item)
        {
            _selectedItem = item;
        }

        private async Task LoadAsync()
        {
            StatusMessage = "Loading...";
            try
            {
                FilteredItems.Clear();
                _allItems.Clear();
                var resp = await _api.GetAsync("/api/wms/loading-sheets");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var list = JsonSerializer.Deserialize<List<DeliveryDto>>(json, opts) ?? new();
                    _allItems = list;
                    ApplyFilter();
                    StatusMessage = $"{FilteredItems.Count} delivery sheet(s) loaded.";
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
            var filtered = _allItems;

            // Status filter
            if (SelectedStatus != "All")
                filtered = filtered.Where(x => x.Status == SelectedStatus).ToList();

            // Search text filter
            if (!string.IsNullOrWhiteSpace(SearchText))
                filtered = filtered.Where(x =>
                    x.DeliveryNo.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.Customer.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || (x.Driver?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false)
                    || x.Status.Contains(SearchText, StringComparison.OrdinalIgnoreCase))
                    .ToList();

            foreach (var item in filtered)
                FilteredItems.Add(item);
        }

        private async Task UpdateLoadingSheetStatusAsync(DeliveryDto? item)
        {
            if (item == null) return;
            try
            {
                // Show status change dialog (placeholder for now - could show dropdown)
                // For now, transition to next status
                var nextStatus = item.Status switch
                {
                    "PENDING" => "ASSIGNED",
                    "ASSIGNED" => "IN_TRANSIT",
                    "IN_TRANSIT" => "DELIVERED",
                    _ => item.Status
                };

                if (nextStatus == item.Status) return;

                var updateReq = new { status = nextStatus, driver = item.Driver, vehicle = item.Vehicle };
                var json = JsonSerializer.Serialize(updateReq);
                var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                var resp = await _api.PutAsync($"/api/wms/loading-sheets/{item.Id}", content);

                if (resp.IsSuccessStatusCode)
                {
                    StatusMessage = $"Loading sheet {item.DeliveryNo} updated to {nextStatus}";
                    await LoadAsync();  // Refresh data
                }
                else
                    StatusMessage = $"Error updating status: {resp.StatusCode}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
            }
        }

        public async Task LoadRoutesAsync()
        {
            try
            {
                Routes.Clear();
                var resp = await _api.GetAsync("/api/wms/deliveries/with-assignment");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

                    // Parse the response to get unique routes
                    using (JsonDocument doc = JsonDocument.Parse(json))
                    {
                        var data = doc.RootElement.GetProperty("data");
                        var uniqueRoutes = new HashSet<string>();

                        foreach (var item in data.EnumerateArray())
                        {
                            if (item.TryGetProperty("routeCode", out var route) && route.ValueKind != JsonValueKind.Null)
                            {
                                uniqueRoutes.Add(route.GetString() ?? "");
                            }
                        }

                        foreach (var route in uniqueRoutes.OrderBy(r => r))
                        {
                            Routes.Add(route);
                        }
                    }
                    StatusMessage = $"{Routes.Count} route(s) loaded.";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error loading routes: {ex.Message}";
            }
        }

        public async Task LoadDriversAsync()
        {
            try
            {
                Drivers.Clear();
                var resp = await _api.GetAsync("/api/wms/deliveries/drivers/active");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

                    using (JsonDocument doc = JsonDocument.Parse(json))
                    {
                        var data = doc.RootElement.GetProperty("data");
                        foreach (var item in data.EnumerateArray())
                        {
                            var driver = JsonSerializer.Deserialize<DriverDto>(item.GetRawText(), opts);
                            if (driver != null)
                            {
                                Drivers.Add(driver);
                            }
                        }
                    }
                    StatusMessage = $"{Drivers.Count} driver(s) loaded.";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error loading drivers: {ex.Message}";
            }
        }
    }

    public class DeliveryDto
    {
        public string Id { get; set; } = "";
        public string Reference { get; set; } = "";           // Loading sheet number (LS-YYYYMMDD-XXXX)
        public string OrderRef { get; set; } = "";            // POS sale number
        public string Status { get; set; } = "";              // PENDING/ASSIGNED/IN_TRANSIT/DELIVERED/CANCELLED
        public string? Driver { get; set; }                   // Assigned driver name
        public string? Vehicle { get; set; }                  // Vehicle/truck registration
        public DateTime PlannedDate { get; set; }             // Planned delivery date
        public DateTime? ActualDate { get; set; }             // Actual delivery date
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }               // When loading sheet was created

        // UI display properties (for search/display)
        public string DeliveryNo => Reference;                // Alias for grid display
        public string Customer => OrderRef;                   // Display as customer/order reference
        public string Address => Notes ?? "";                 // Use notes as address placeholder
        public DateTime? DispatchedAt => PlannedDate;         // Alias for dispatch time
        public DateTime? DeliveredAt => ActualDate;           // Alias for delivery time
    }

    public class DriverDto
    {
        public string Id { get; set; } = "";
        public string Code { get; set; } = "";
        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? LicenseNumber { get; set; }
        public DateTime? LicenseExpiryDate { get; set; }
        public string Status { get; set; } = "ACTIVE";
        public bool IsActive { get; set; }

        public string FullName => $"{FirstName} {LastName}";
    }
}
