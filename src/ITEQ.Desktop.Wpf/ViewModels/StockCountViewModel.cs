using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.Commands;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class StockCountViewModel : BaseViewModel
    {
        private readonly ApiClient _api;
        private readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

        public ObservableCollection<StockCountDto> Counts { get; } = new();

        private StockCountDto? _selectedCount;
        public StockCountDto? SelectedCount
        {
            get => _selectedCount;
            set
            {
                _selectedCount = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedLines));
            }
        }

        public ObservableCollection<StockCountLineDto> SelectedLines =>
            new(_selectedCount?.Lines ?? new List<StockCountLineDto>());

        private string _statusMessage = "Ready";
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        public ICommand RefreshCommand { get; }

        public StockCountViewModel(ApiClient api)
        {
            _api = api;
            RefreshCommand = new AsyncRelayCommand(LoadAsync);
            _ = LoadAsync();
        }

        private async Task LoadAsync()
        {
            StatusMessage = "Loading stock counts...";
            try
            {
                var resp = await _api.GetAsync("/api/wms/stock-counts");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var list = JsonSerializer.Deserialize<List<StockCountDto>>(json, _json) ?? new();
                    Counts.Clear();
                    foreach (var c in list) Counts.Add(c);
                    StatusMessage = $"{Counts.Count} count session(s) loaded.";
                }
                else
                    StatusMessage = $"Error: {resp.StatusCode}";
            }
            catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
        }

        public async Task ActivateAsync()
        {
            if (SelectedCount == null) return;
            StatusMessage = "Activating count...";
            try
            {
                var resp = await _api.PostAsync($"/api/wms/stock-counts/{SelectedCount.Id}/activate", new { });
                StatusMessage = resp.IsSuccessStatusCode ? "Count activated. Bins frozen." : $"Error: {resp.StatusCode}";
                if (resp.IsSuccessStatusCode) await LoadAsync();
            }
            catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
        }

        public async Task PostVariancesAsync()
        {
            if (SelectedCount == null) return;
            StatusMessage = "Posting variances...";
            try
            {
                var resp = await _api.PostAsync($"/api/wms/stock-counts/{SelectedCount.Id}/post", new { });
                StatusMessage = resp.IsSuccessStatusCode ? "Variances posted. Bins unfrozen." : $"Error: {resp.StatusCode}";
                if (resp.IsSuccessStatusCode) await LoadAsync();
            }
            catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
        }
    }

    public class StockCountDto
    {
        public Guid Id { get; set; }
        public string CountNo { get; set; } = "";
        public string CountType { get; set; } = "";
        public string Status { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; } = "";
        public List<StockCountLineDto> Lines { get; set; } = new();
    }

    public class StockCountLineDto
    {
        public Guid Id { get; set; }
        public Guid ProductId { get; set; }
        public Guid? BinId { get; set; }
        public decimal QtyExpected { get; set; }
        public decimal? QtyActual { get; set; }
        public decimal Variance => (QtyActual ?? 0) - QtyExpected;
        public bool IsPosted { get; set; }
    }
}
