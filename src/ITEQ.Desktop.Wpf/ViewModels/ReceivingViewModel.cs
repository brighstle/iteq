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
    public class ReceivingViewModel : BaseViewModel
    {
        private readonly ApiClient _api;
        private readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

        public ObservableCollection<ReceiptDto> Receipts { get; } = new();

        private ReceiptDto? _selectedReceipt;
        public ReceiptDto? SelectedReceipt
        {
            get => _selectedReceipt;
            set
            {
                _selectedReceipt = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedLines));
            }
        }

        public ObservableCollection<ReceiptLineDto> SelectedLines =>
            new(_selectedReceipt?.Lines ?? new List<ReceiptLineDto>());

        private string _statusMessage = "Ready";
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        public ICommand RefreshCommand { get; }

        public ReceivingViewModel(ApiClient api)
        {
            _api = api;
            RefreshCommand = new AsyncRelayCommand(() => LoadAsync());
            _ = LoadAsync();
        }

        private async Task LoadAsync()
        {
            StatusMessage = "Loading receipts...";
            try
            {
                var resp = await _api.GetAsync("/api/wms/receiving");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var list = JsonSerializer.Deserialize<List<ReceiptDto>>(json, _json) ?? new();
                    Receipts.Clear();
                    foreach (var r in list) Receipts.Add(r);
                    StatusMessage = $"{Receipts.Count} receipt(s) loaded.";
                }
                else
                    StatusMessage = $"Error: {resp.StatusCode}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
            }
        }

        public async Task PostReceiptAsync()
        {
            if (SelectedReceipt == null) return;
            StatusMessage = "Posting receipt...";
            try
            {
                var resp = await _api.PostAsync($"/api/wms/receiving/{SelectedReceipt.Id}/post", new { });
                StatusMessage = resp.IsSuccessStatusCode ? "Receipt posted." : $"Error: {resp.StatusCode}";
                if (resp.IsSuccessStatusCode) await LoadAsync();
            }
            catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
        }

        public async Task GeneratePutawayAsync()
        {
            if (SelectedReceipt == null) return;
            StatusMessage = "Generating putaway tasks...";
            try
            {
                var resp = await _api.PostAsync($"/api/wms/receiving/{SelectedReceipt.Id}/putaway/generate", new { });
                StatusMessage = resp.IsSuccessStatusCode ? "Putaway tasks generated." : $"Error: {resp.StatusCode}";
            }
            catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
        }
    }

    public class ReceiptDto
    {
        public Guid Id { get; set; }
        public string ReceiptNo { get; set; } = "";
        public DateTime ReceiptDate { get; set; }
        public string Status { get; set; } = "";
        public string? SupplierRef { get; set; }
        public List<ReceiptLineDto> Lines { get; set; } = new();
    }

    public class ReceiptLineDto
    {
        public Guid Id { get; set; }
        public string? Sku { get; set; }
        public string Uom { get; set; } = "EACH";
        public decimal QtyExpected { get; set; }
        public decimal QtyReceived { get; set; }
        public decimal UnitCost { get; set; }
        public string? LotNo { get; set; }
    }
}
