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
    public class PutawayViewModel : BaseViewModel
    {
        private readonly ApiClient _api;
        private readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

        public ObservableCollection<PutawayTaskDto> Tasks { get; } = new();

        private PutawayTaskDto? _selectedTask;
        public PutawayTaskDto? SelectedTask
        {
            get => _selectedTask;
            set { _selectedTask = value; OnPropertyChanged(); }
        }

        private string _statusMessage = "Ready";
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        public ICommand RefreshCommand { get; }

        public PutawayViewModel(ApiClient api)
        {
            _api = api;
            RefreshCommand = new AsyncRelayCommand(() => LoadAsync());
            _ = LoadAsync();
        }

        private async Task LoadAsync()
        {
            StatusMessage = "Loading putaway tasks...";
            try
            {
                // Load pending putaway tasks across all receipts
                var resp = await _api.GetAsync("/api/wms/receiving/putaway?status=Pending");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var list = JsonSerializer.Deserialize<List<PutawayTaskDto>>(json, _json) ?? new();
                    Tasks.Clear();
                    foreach (var t in list) Tasks.Add(t);
                    StatusMessage = $"{Tasks.Count} task(s) pending.";
                }
                else
                    StatusMessage = $"Error: {resp.StatusCode}";
            }
            catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
        }

        public async Task ConfirmPutawayAsync()
        {
            if (SelectedTask == null) return;
            StatusMessage = "Confirming putaway...";
            try
            {
                var resp = await _api.PostAsync($"/api/wms/receiving/putaway/{SelectedTask.Id}/confirm", new { });
                StatusMessage = resp.IsSuccessStatusCode ? "Putaway confirmed." : $"Error: {resp.StatusCode}";
                if (resp.IsSuccessStatusCode) await LoadAsync();
            }
            catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
        }
    }

    public class PutawayTaskDto
    {
        public Guid Id { get; set; }
        public Guid ReceiptId { get; set; }
        public string? Sku { get; set; }
        public decimal Qty { get; set; }
        public string? LotNo { get; set; }
        public Guid? SuggestedBinId { get; set; }
        public Guid? ActualBinId { get; set; }
        public string Status { get; set; } = "";
        public DateTime CreatedAt { get; set; }
    }
}
