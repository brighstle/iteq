using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Linq;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.Commands;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Net.Http;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class OrderListViewModel : INotifyPropertyChanged
    {
        private readonly ApiClient _api;
        private ObservableCollection<Order> _orders = new();
        private ObservableCollection<string> _statusFilters = new();
        private string _selectedStatus = "All";
        private string _customerSearch = "";
        private string _orderSearch = "";
        private string _statusMessage = "Ready";

        public ObservableCollection<Order> Orders
        {
            get => _orders;
            set { _orders = value; OnChanged(); }
        }

        public ObservableCollection<string> StatusFilters
        {
            get => _statusFilters;
            set { _statusFilters = value; OnChanged(); }
        }

        public string SelectedStatus
        {
            get => _selectedStatus;
            set { _selectedStatus = value; OnChanged(); }
        }

        public string CustomerSearch
        {
            get => _customerSearch;
            set { _customerSearch = value; OnChanged(); }
        }

        public string OrderSearch
        {
            get => _orderSearch;
            set { _orderSearch = value; OnChanged(); }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnChanged(); }
        }

        public RelayCommand SearchCommand { get; }

        public OrderListViewModel(ApiClient api)
        {
            _api = api;

            // Initialize status filters
            StatusFilters.Add("All");
            StatusFilters.Add("Pending");
            StatusFilters.Add("Completed");
            StatusFilters.Add("Cancelled");

            SearchCommand = new RelayCommand(_ => SearchOrders(), _ => true);

            // Load orders on init
            Task.Run(async () => {
                try { await LoadOrdersAsync(); }
                catch (Exception ex) { StatusMessage = $"Error loading orders: {ex.Message}"; }
            });
        }

        public async Task LoadOrdersAsync()
        {
            StatusMessage = "Loading orders...";
            try
            {
                var res = await _api.GetAsync("/api/pos/orders");
                if (res.IsSuccessStatusCode)
                {
                    var json = await res.Content.ReadAsStringAsync();
                    var orders = System.Text.Json.JsonSerializer.Deserialize<Order[]>(json) ?? Array.Empty<Order>();
                    Orders = new ObservableCollection<Order>(orders);
                    StatusMessage = $"Loaded {Orders.Count} orders";
                }
                else
                {
                    StatusMessage = $"Error: {res.StatusCode}";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Failed to load orders: {ex.Message}";
            }
        }

        public void SearchOrders()
        {
            var filtered = Orders.AsEnumerable();

            // Filter by status
            if (SelectedStatus != "All")
            {
                filtered = filtered.Where(o => o.Status == SelectedStatus);
            }

            // Filter by customer name
            if (!string.IsNullOrWhiteSpace(CustomerSearch))
            {
                filtered = filtered.Where(o =>
                    o.CustomerName.Contains(CustomerSearch, StringComparison.OrdinalIgnoreCase));
            }

            // Filter by order ID
            if (!string.IsNullOrWhiteSpace(OrderSearch))
            {
                filtered = filtered.Where(o =>
                    o.OrderId.Contains(OrderSearch, StringComparison.OrdinalIgnoreCase));
            }

            Orders = new ObservableCollection<Order>(filtered.ToList());
            StatusMessage = $"Found {Orders.Count} matching orders";
        }

        public async Task ViewOrderAsync(Order order)
        {
            if (order == null) return;
            StatusMessage = $"Viewing order {order.OrderId}...";
            // In a real app, open order detail dialog
            await Task.CompletedTask;
        }

        public async Task EditOrderAsync(Order order)
        {
            if (order == null) return;
            StatusMessage = $"Editing order {order.OrderId}...";
            // In a real app, open order edit dialog
            await Task.CompletedTask;
        }

        public async Task CompleteOrderAsync(Order order)
        {
            if (order == null) return;
            StatusMessage = $"Completing order {order.OrderId}...";
            try
            {
                // Make API call to update order status
                var content = new StringContent("\"Completed\"", System.Text.Encoding.UTF8, "application/json");
                var response = await _api.PutAsync($"/api/pos/sales/{order.OrderId}/status", content);
                if (response.IsSuccessStatusCode)
                {
                    order.Status = "Completed";
                    StatusMessage = $"Order {order.OrderId} completed successfully";
                    OnChanged(nameof(Orders));
                }
                else
                {
                    StatusMessage = $"Failed to complete order: {response.StatusCode}";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class Order
    {
        public string OrderId { get; set; } = "";
        public string CustomerName { get; set; } = "";
        public DateTime OrderDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = "Pending";
    }
}
