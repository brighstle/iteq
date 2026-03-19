// Enable nullable reference types
#nullable enable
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
    public class WavePickingViewModel : BaseViewModel
    {
        public ObservableCollection<Wave> Waves { get; set; } = new();
        private Wave? _selectedWave;
        public Wave? SelectedWave
        {
            get => _selectedWave;
            set
            {
                _selectedWave = value;
                OnPropertyChanged();
                LoadPickList();
            }
        }
        public ObservableCollection<WaveLine> PickList { get; set; } = new();
        public ICommand CreateWaveCommand { get; }
        public ICommand ReleaseWaveCommand { get; }
        public ICommand ConfirmPickCommand { get; }

        private readonly HttpClient _http;
        public WavePickingViewModel(HttpClient http)
        {
            _http = http;
            CreateWaveCommand = new AsyncRelayCommand(CreateWaveAsync);
            ReleaseWaveCommand = new AsyncRelayCommand(ReleaseWaveAsync);
            ConfirmPickCommand = new AsyncRelayCommand(ConfirmPickAsync);
            LoadWaves();
        }

        private async void LoadWaves()
        {
            var waves = await _http.GetFromJsonAsync<Wave[]>("/api/wms/waves");
            Waves.Clear();
            if (waves != null)
                foreach (var w in waves) Waves.Add(w);
            if (Waves.Count > 0)
                SelectedWave = Waves[0];
        }

        private async void LoadPickList()
        {
            PickList.Clear();
            if (SelectedWave == null) return;
            var pickList = await _http.GetFromJsonAsync<WaveLine[]>($"/api/wms/waves/{SelectedWave.Id}/picklist");
            if (pickList != null)
                foreach (var line in pickList) PickList.Add(line);
        }

        private async Task CreateWaveAsync()
        {
            var req = new { CriteriaJson = "{}", OrderIds = new Guid[0], User = "demo" };
            var resp = await _http.PostAsJsonAsync("/api/wms/waves/create", req);
            if (resp.IsSuccessStatusCode)
            {
                LoadWaves();
                ShowMessage("Wave created successfully.");
            }
            else
            {
                ShowMessage("Failed to create wave.");
            }
        }

        private async Task ReleaseWaveAsync()
        {
            if (SelectedWave == null) return;
            var req = new { User = "demo" };
            var resp = await _http.PostAsJsonAsync($"/api/wms/waves/{SelectedWave.Id}/release", req);
            if (resp.IsSuccessStatusCode)
            {
                LoadWaves();
                ShowMessage("Wave released.");
            }
            else
            {
                ShowMessage("Failed to release wave.");
            }
        }

        private async Task ConfirmPickAsync()
        {
            if (SelectedWave == null) return;
            var pickList = await _http.GetFromJsonAsync<WaveLine[]>($"/api/wms/waves/{SelectedWave.Id}/picklist");
            if (pickList == null) return;
            var picks = new System.Collections.Generic.List<object>();
            foreach (var line in pickList)
            {
                picks.Add(new { WaveId = SelectedWave.Id, PickerUserId = Guid.NewGuid(), PickedAt = DateTime.UtcNow, BinId = line.PreferredBinId, ProductId = line.ProductId, Qty = line.RequiredQty, LotNo = line.LotNo, SerialNo = (string?)null });
            }
            var resp = await _http.PostAsJsonAsync($"/api/wms/waves/{SelectedWave.Id}/pick/confirm", picks);
            if (resp.IsSuccessStatusCode)
            {
                LoadWaves();
                ShowMessage("Pick confirmed.");
            }
            else
            {
                ShowMessage("Failed to confirm pick.");
            }
        }

        private void ShowMessage(string message)
        {
            // TODO: Replace with proper dialog or snackbar
            System.Windows.MessageBox.Show(message);
        }
    }
}
