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
    public class AfterSalesViewModel : BaseViewModel
    {
        private readonly ApiClient _api;

        private List<ServiceTicketDto> _allItems = new();
        public ObservableCollection<ServiceTicketDto> FilteredItems { get; } = new();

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

        private int _openCount = 0;
        public int OpenCount
        {
            get => _openCount;
            set { _openCount = value; OnPropertyChanged(); }
        }

        private int _inProgressCount = 0;
        public int InProgressCount
        {
            get => _inProgressCount;
            set { _inProgressCount = value; OnPropertyChanged(); }
        }

        private int _closedCount = 0;
        public int ClosedCount
        {
            get => _closedCount;
            set { _closedCount = value; OnPropertyChanged(); }
        }

        public ICommand RefreshCommand { get; }
        public ICommand ClearSearchCommand { get; }

        public AfterSalesViewModel(ApiClient api)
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
                var resp = await _api.GetAsync("/api/service/tickets");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var list = JsonSerializer.Deserialize<List<ServiceTicketDto>>(json, opts) ?? new();
                    _allItems = list;
                    ApplyFilter();

                    // Calculate KPIs
                    OpenCount = _allItems.Count(x => x.Status == "Open");
                    InProgressCount = _allItems.Count(x => x.Status == "In Progress");
                    ClosedCount = _allItems.Count(x => x.Status == "Closed");

                    StatusMessage = $"{FilteredItems.Count} service ticket(s) loaded.";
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
                : _allItems.Where(x => x.TicketNo.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.CustomerName.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.ProductSku.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.AssignedTo.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.Status.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
            foreach (var item in filtered)
                FilteredItems.Add(item);
        }
    }

    public class ServiceTicketDto
    {
        public string TicketNo { get; set; } = "";
        public DateTime Date { get; set; }
        public string CustomerName { get; set; } = "";
        public string ProductSku { get; set; } = "";
        public string Issue { get; set; } = "";
        public string Status { get; set; } = "";
        public string Priority { get; set; } = "";
        public string AssignedTo { get; set; } = "";
        public DateTime? ResolvedAt { get; set; }
    }
}
