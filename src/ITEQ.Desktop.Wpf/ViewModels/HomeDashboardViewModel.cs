using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.Commands;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class HomeDashboardViewModel : BaseViewModel
    {
        private readonly ApiClient _api;

        /// <summary>
        /// Bound to every ActionTileControl.TileCommand in HomeDashboardView.
        /// The CommandParameter is the TileParam string (e.g. "pos", "items", …).
        /// </summary>
        public ICommand TileCommand { get; }

        private string _todayRevenue = "KES 0";
        public string TodayRevenue
        {
            get => _todayRevenue;
            set { _todayRevenue = value; OnPropertyChanged(); }
        }

        private int _pendingOrders = 0;
        public int PendingOrders
        {
            get => _pendingOrders;
            set { _pendingOrders = value; OnPropertyChanged(); }
        }

        private int _lowStockItems = 0;
        public int LowStockItems
        {
            get => _lowStockItems;
            set { _lowStockItems = value; OnPropertyChanged(); }
        }

        private int _enRouteDeliveries = 0;
        public int EnRouteDeliveries
        {
            get => _enRouteDeliveries;
            set { _enRouteDeliveries = value; OnPropertyChanged(); }
        }

        private int _openTickets = 0;
        public int OpenTickets
        {
            get => _openTickets;
            set { _openTickets = value; OnPropertyChanged(); }
        }

        public HomeDashboardViewModel(Action<string> navigate, ApiClient? api = null)
        {
            _api = api ?? new ApiClient();
            TileCommand = new RelayCommand(
                p => navigate(p as string ?? "home"));

            // Load KPIs after a small delay
            _ = Task.Delay(200).ContinueWith(_ => LoadKpisAsync());
        }

        private async Task LoadKpisAsync()
        {
            try
            {
                // Load revenue (from POS daily summary)
                await LoadTodayRevenue();

                // Load pending orders (from dispatch)
                await LoadPendingOrders();

                // Load low stock items
                await LoadLowStockItems();

                // Load en-route deliveries
                await LoadEnRouteDeliveries();

                // Load open tickets
                await LoadOpenTickets();
            }
            catch
            {
                // Silently fail with default values already set
            }
        }

        private async Task LoadTodayRevenue()
        {
            try
            {
                var resp = await _api.GetAsync("/api/pos/daily-summary");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var summary = JsonSerializer.Deserialize<DailySummaryDto>(json, opts);
                    if (summary?.TotalRevenue > 0)
                        TodayRevenue = $"KES {summary.TotalRevenue:N0}";
                }
            }
            catch { }
        }

        private async Task LoadPendingOrders()
        {
            try
            {
                var resp = await _api.GetAsync("/api/wms/loading-sheets?status=pending");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var list = JsonSerializer.Deserialize<List<object>>(json, opts);
                    PendingOrders = list?.Count ?? 0;
                }
            }
            catch { }
        }

        private async Task LoadLowStockItems()
        {
            try
            {
                var resp = await _api.GetAsync("/api/inventory/reorder-levels");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var list = JsonSerializer.Deserialize<List<ReorderLevelDto>>(json, opts);
                    LowStockItems = list?.Count(x => x.CurrentStock <= x.ReorderLevel) ?? 0;
                }
            }
            catch { }
        }

        private async Task LoadEnRouteDeliveries()
        {
            try
            {
                var resp = await _api.GetAsync("/api/wms/loading-sheets?status=IN_TRANSIT");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var list = JsonSerializer.Deserialize<List<object>>(json, opts);
                    EnRouteDeliveries = list?.Count ?? 0;
                }
            }
            catch { }
        }

        private async Task LoadOpenTickets()
        {
            try
            {
                var resp = await _api.GetAsync("/api/service/tickets?status=Open");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var list = JsonSerializer.Deserialize<List<object>>(json, opts);
                    OpenTickets = list?.Count ?? 0;
                }
            }
            catch { }
        }
    }

    public class DailySummaryDto
    {
        public decimal TotalRevenue { get; set; }
    }
}
