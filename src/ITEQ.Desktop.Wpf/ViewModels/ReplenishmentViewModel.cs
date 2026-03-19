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
    public class ReplenishmentViewModel : BaseViewModel
    {
        private readonly ApiClient _api;
        private readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

        // Default warehouse — in a full implementation this would be configurable
        private static readonly string DefaultWarehouseParam = "";

        public ObservableCollection<ReplenishmentTaskDto> Tasks { get; } = new();

        private ReplenishmentTaskDto? _selectedTask;
        public ReplenishmentTaskDto? SelectedTask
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

        public ReplenishmentViewModel(ApiClient api)
        {
            _api = api;
            RefreshCommand = new AsyncRelayCommand(LoadAsync);
            _ = LoadAsync();
        }

        private async Task LoadAsync()
        {
            StatusMessage = "Loading replenishment tasks...";
            try
            {
                var resp = await _api.GetAsync("/api/wms/replenishment/tasks?status=Pending");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var list = JsonSerializer.Deserialize<List<ReplenishmentTaskDto>>(json, _json) ?? new();
                    Tasks.Clear();
                    foreach (var t in list) Tasks.Add(t);
                    StatusMessage = $"{Tasks.Count} pending task(s).";
                }
                else
                    StatusMessage = $"Error: {resp.StatusCode}";
            }
            catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
        }

        public async Task AutoReplenishAsync()
        {
            StatusMessage = "Running auto-replenishment...";
            try
            {
                // Uses first warehouse from task list, or query param
                var resp = await _api.PostAsync("/api/wms/replenishment/auto", new { });
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var doc = JsonDocument.Parse(json);
                    var created = doc.RootElement.GetProperty("tasksCreated").GetInt32();
                    StatusMessage = $"Auto-replenishment complete: {created} task(s) created.";
                    await LoadAsync();
                }
                else
                    StatusMessage = $"Error: {resp.StatusCode}";
            }
            catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
        }

        public async Task ConfirmTaskAsync()
        {
            if (SelectedTask == null) return;
            StatusMessage = "Confirming task...";
            try
            {
                var resp = await _api.PostAsync(
                    $"/api/wms/replenishment/tasks/{SelectedTask.Id}/confirm",
                    new { qtyMoved = SelectedTask.QtyRequired });
                StatusMessage = resp.IsSuccessStatusCode ? "Task confirmed. Stock transferred." : $"Error: {resp.StatusCode}";
                if (resp.IsSuccessStatusCode) await LoadAsync();
            }
            catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
        }

        public async Task CancelTaskAsync()
        {
            if (SelectedTask == null) return;
            StatusMessage = "Cancelling task...";
            try
            {
                var resp = await _api.PostAsync($"/api/wms/replenishment/tasks/{SelectedTask.Id}/cancel", new { });
                StatusMessage = resp.IsSuccessStatusCode ? "Task cancelled." : $"Error: {resp.StatusCode}";
                if (resp.IsSuccessStatusCode) await LoadAsync();
            }
            catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
        }
    }

    public class ReplenishmentTaskDto
    {
        public Guid Id { get; set; }
        public Guid WarehouseId { get; set; }
        public Guid ProductId { get; set; }
        public Guid FromBinId { get; set; }
        public Guid ToBinId { get; set; }
        public decimal QtyRequired { get; set; }
        public decimal? QtyMoved { get; set; }
        public string Status { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public DateTime? ConfirmedAt { get; set; }
    }
}
