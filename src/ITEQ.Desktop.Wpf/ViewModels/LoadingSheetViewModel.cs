using ITEQ.Desktop.Wpf.Commands;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using ITEQ.Client.Common;
using ITEQ.Wms.Domain.Entities;
using System.Net.Http;
using System.Net.Http.Json;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class LoadingSheetViewModel : BaseViewModel
    {
        public ObservableCollection<LoadingSheet> LoadingSheets { get; set; } = new();
        private LoadingSheet? _selectedLoadingSheet;
        public LoadingSheet? SelectedLoadingSheet
        {
            get => _selectedLoadingSheet;
            set
            {
                _selectedLoadingSheet = value;
                OnPropertyChanged();
                LoadPackages();
            }
        }
        public ObservableCollection<LoadingSheetPackage> Packages { get; set; } = new();
                private async void LoadPackages()
                {
                    Packages.Clear();
                    if (SelectedLoadingSheet == null) return;
                    var sheet = await _http.GetFromJsonAsync<LoadingSheet>($"/api/wms/loading-sheets/{SelectedLoadingSheet.Id}");
                    if (sheet?.Packages != null)
                        foreach (var pkg in sheet.Packages) Packages.Add(pkg);
                }
        public ICommand CreateLoadingSheetCommand { get; }
        public ICommand DispatchCommand { get; }
        public ICommand ScanLoadCommand { get; }

        private readonly HttpClient _http;
        public LoadingSheetViewModel(HttpClient http)
        {
            _http = http;
            CreateLoadingSheetCommand = new AsyncRelayCommand(CreateLoadingSheetAsync);
            DispatchCommand = new AsyncRelayCommand(DispatchAsync);
            ScanLoadCommand = new AsyncRelayCommand(ScanLoadAsync);
            LoadLoadingSheets();
        }

        private async void LoadLoadingSheets()
        {
            var sheets = await _http.GetFromJsonAsync<LoadingSheet[]>("/api/wms/loading-sheets");
            LoadingSheets.Clear();
            if (sheets != null)
                foreach (var s in sheets) LoadingSheets.Add(s);
        }

        private async Task CreateLoadingSheetAsync()
        {
            var req = new { Route = "R1", Vehicle = "Truck 1", Driver = "John Doe", WaveId = (Guid?)null, OrderIds = new Guid[0], User = "demo" };
            var resp = await _http.PostAsJsonAsync("/api/wms/loading-sheets/create", req);
            if (resp.IsSuccessStatusCode)
            {
                LoadLoadingSheets();
                ShowMessage("Loading sheet created.");
            }
            else
            {
                ShowMessage("Failed to create loading sheet.");
            }
        }

        private async Task DispatchAsync()
        {
            if (SelectedLoadingSheet == null) return;
            var resp = await _http.PostAsJsonAsync($"/api/wms/loading-sheets/{SelectedLoadingSheet.Id}/dispatch", new { });
            if (resp.IsSuccessStatusCode)
            {
                LoadLoadingSheets();
                ShowMessage("Dispatched.");
            }
            else
            {
                ShowMessage("Failed to dispatch.");
            }
        }

        private async Task ScanLoadAsync()
        {
            if (SelectedLoadingSheet == null) return;
            // For demo: scan all packages
            bool anyFailed = false;
            foreach (var pkg in Packages)
            {
                var req = new { PackageNo = pkg.PackageNo, User = "demo" };
                var resp = await _http.PostAsJsonAsync($"/api/wms/loading-sheets/{SelectedLoadingSheet.Id}/scan-load", req);
                if (!resp.IsSuccessStatusCode) anyFailed = true;
            }
            LoadLoadingSheets();
            ShowMessage(anyFailed ? "Some packages failed to scan." : "All packages scanned.");
        }
            private void ShowMessage(string message)
            {
                // TODO: Replace with proper dialog or snackbar
                System.Windows.MessageBox.Show(message);
            }
    }
}
