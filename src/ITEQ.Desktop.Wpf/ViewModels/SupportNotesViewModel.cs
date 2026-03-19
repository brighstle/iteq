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
    public class SupportNotesViewModel : BaseViewModel
    {
        private readonly ApiClient _api;

        private List<SupportNoteDto> _allItems = new();
        public ObservableCollection<SupportNoteDto> FilteredItems { get; } = new();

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

        private SupportNoteDto? _selectedNote;
        public SupportNoteDto? SelectedNote
        {
            get => _selectedNote;
            set { _selectedNote = value; OnPropertyChanged(); }
        }

        public ICommand RefreshCommand { get; }
        public ICommand ClearSearchCommand { get; }

        public SupportNotesViewModel(ApiClient api)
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
                var resp = await _api.GetAsync("/api/crm/notes");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var list = JsonSerializer.Deserialize<List<SupportNoteDto>>(json, opts) ?? new();
                    _allItems = list;
                    ApplyFilter();
                    StatusMessage = $"{FilteredItems.Count} support note(s) loaded.";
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
                : _allItems.Where(x => x.CustomerName.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.Subject.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                    || x.Body.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
            foreach (var item in filtered)
                FilteredItems.Add(item);
        }
    }

    public class SupportNoteDto
    {
        public string NoteId { get; set; } = "";
        public DateTime Date { get; set; }
        public string CustomerName { get; set; } = "";
        public string Subject { get; set; } = "";
        public string Body { get; set; } = "";
        public DateTime? FollowUpDate { get; set; }
        public string CreatedBy { get; set; } = "";
    }
}
