using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Tasks;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.Commands;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class CustomersListViewModel : INotifyPropertyChanged
    {
        private readonly ApiClient _api;
        private ObservableCollection<CustomerDto> _customers = new();
        private string _search = "";
        private string _statusMessage = "Ready";

        public ObservableCollection<CustomerDto> Customers
        {
            get => _customers;
            set { _customers = value; OnChanged(); }
        }

        public string Search
        {
            get => _search;
            set { _search = value; OnChanged(); }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnChanged(); }
        }

        public RelayCommand SearchCommand { get; }

        public CustomersListViewModel(ApiClient api)
        {
            _api = api;
            SearchCommand = new RelayCommand(_ => SearchCustomers(), _ => true);
            Task.Run(async () =>
            {
                try { await LoadCustomersAsync(); }
                catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
            });
        }

        private async Task LoadCustomersAsync()
        {
            StatusMessage = "Loading customers...";
            try
            {
                var q = string.IsNullOrWhiteSpace(Search) ? "" : $"&search={Uri.EscapeDataString(Search)}";
                var res = await _api.GetAsync($"/api/customers?isActive=true{q}&pageSize=500");
                if (res.IsSuccessStatusCode)
                {
                    var json = await res.Content.ReadAsStringAsync();
                    var customers = JsonSerializer.Deserialize<CustomerDto[]>(json,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                        ?? Array.Empty<CustomerDto>();
                    Customers = new ObservableCollection<CustomerDto>(customers);
                    StatusMessage = $"Loaded {Customers.Count} customers";
                }
                else
                {
                    StatusMessage = $"Error: {res.StatusCode}";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Failed to load customers: {ex.Message}";
            }
        }

        private void SearchCustomers()
        {
            Task.Run(async () =>
            {
                try { await LoadCustomersAsync(); }
                catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
            });
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}