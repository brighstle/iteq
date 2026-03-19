using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ITEQ.Client.Common;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class EmployeesView : UserControl
    {
        private readonly ApiClient _api;
        private List<EmployeeRow> _rows = new();

        public EmployeesView()
        {
            InitializeComponent();
            _api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (token != null) _api.SetToken(token);
            Loaded += async (_, _) => await LoadAsync();
        }

        private async Task LoadAsync()
        {
            StatusText.Text = "Loading...";
            try
            {
                var resp = await _api.GetAsync("/api/employees");
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    _rows = JsonSerializer.Deserialize<List<EmployeeRow>>(json, opts) ?? new();
                    EmployeesGrid.ItemsSource = _rows;
                    FooterText.Text = $"{_rows.Count} employee(s) loaded.";
                }
                else
                {
                    var body = await resp.Content.ReadAsStringAsync();
                    FooterText.Text = $"Error {(int)resp.StatusCode}: {body[..Math.Min(body.Length, 120)]}";
                }
            }
            catch (Exception ex)
            {
                FooterText.Text = $"Load error: {ex.Message}";
            }
            StatusText.Text = string.Empty;
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new EmployeeDialog(_api);
            if (dlg.ShowDialog() == true)
                _ = LoadAsync();
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            var selected = EmployeesGrid.SelectedItem as EmployeeRow;
            if (selected == null)
            {
                MessageBox.Show("Select an employee to edit.", "Edit", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var dlg = new EmployeeDialog(_api) { EditId = Guid.Parse(selected.Id) };
            dlg.NameBox.Text = selected.FullName;
            dlg.EmpNoBox.Text = selected.EmployeeNo;
            dlg.PositionBox.Text = selected.Position;
            dlg.DeptBox.Text = selected.Department;
            dlg.PhoneBox.Text = selected.Phone;
            if (dlg.ShowDialog() == true)
                _ = LoadAsync();
        }

        private async void Delete_Click(object sender, RoutedEventArgs e)
        {
            var selected = EmployeesGrid.SelectedItem as EmployeeRow;
            if (selected == null)
            {
                MessageBox.Show("Select an employee to delete.", "Delete", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var result = MessageBox.Show($"Delete '{selected.FullName}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;
            try
            {
                var resp = await _api.DeleteAsync($"/api/employees/{selected.Id}");
                if (resp.IsSuccessStatusCode)
                    await LoadAsync();
                else
                    FooterText.Text = $"Delete failed: {(int)resp.StatusCode}";
            }
            catch (Exception ex)
            {
                FooterText.Text = $"Delete error: {ex.Message}";
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => _ = LoadAsync();

        private class EmployeeRow
        {
            public string Id { get; set; } = string.Empty;
            public string EmployeeNo { get; set; } = string.Empty;
            public string FullName { get; set; } = string.Empty;
            public string Department { get; set; } = string.Empty;
            public string Position { get; set; } = string.Empty;
            public string Phone { get; set; } = string.Empty;
            public string Status { get; set; } = "Active";
        }
    }
}
