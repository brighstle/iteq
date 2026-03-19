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
    public class ReorderLevelsViewModel : BaseViewModel
    {
        private readonly ApiClient _api;

        private List<ReorderLevelDto> _allItems = new();
        public ObservableCollection<ReorderLevelDto> FilteredItems { get; } = new();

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

        public ICommand RefreshCommand { get; }
        public ICommand ClearSearchCommand { get; }
        public ICommand ExportCsvCommand { get; }

        public ReorderLevelsViewModel(ApiClient api)
        {
            _api = api;
            RefreshCommand = new AsyncRelayCommand(LoadAsync);
            ClearSearchCommand = new RelayCommand(_ => SearchText = "");
            ExportCsvCommand = new RelayCommand(_ => ExportToCsv());
            _ = LoadAsync();
        }

        private async Task LoadAsync()
        {
            StatusMessage = "Loading...";
            try
            {
                FilteredItems.Clear();
                _allItems.Clear();
                var resp = await _api.GetAsync("/api/inventory/reorder-levels");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var list = JsonSerializer.Deserialize<List<ReorderLevelDto>>(json, opts) ?? new();
                    _allItems = list;
                    ApplyFilter();
                    StatusMessage = $"{FilteredItems.Count} item(s) with reorder levels loaded.";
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
                : _allItems.Where(x => x.Sku.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.Category.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.PreferredSupplier.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
            foreach (var item in filtered)
                FilteredItems.Add(item);
        }

        private void ExportToCsv()
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv",
                FileName = "reorder_levels.csv"
            };
            if (dlg.ShowDialog() != true) return;

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("SKU,Name,Category,Current Stock,Reorder Level,Reorder Qty,Preferred Supplier,Alert Status");
            foreach (var item in FilteredItems)
                sb.AppendLine($"\"{item.Sku}\",\"{item.Name}\",\"{item.Category}\",{item.CurrentStock:F2},{item.ReorderLevel:F2},{item.ReorderQty:F2},\"{item.PreferredSupplier}\",\"{item.AlertStatus}\"");

            System.IO.File.WriteAllText(dlg.FileName, sb.ToString());
            StatusMessage = $"Exported {FilteredItems.Count} item(s) to {System.IO.Path.GetFileName(dlg.FileName)}";
        }
    }

    public class ReorderLevelDto
    {
        public string ItemId { get; set; } = "";
        public string Sku { get; set; } = "";
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";
        public decimal CurrentStock { get; set; }
        public decimal ReorderLevel { get; set; }
        public decimal ReorderQty { get; set; }
        public string PreferredSupplier { get; set; } = "";
        public string AlertStatus { get; set; } = "";
    }
}
