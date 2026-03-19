using System;
using System.Windows;
using ITEQ.Client.Common;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class EmployeeDialog : Window
    {
        private readonly ApiClient _api;
        public Guid? EditId { get; set; }

        public EmployeeDialog(ApiClient api = null)
        {
            InitializeComponent();
            _api = api ?? new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (token != null) _api.SetToken(token);
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text))
            {
                ErrorText.Text = "Full Name is required.";
                return;
            }

            try
            {
                ErrorText.Text = "";
                var payload = new
                {
                    fullName = NameBox.Text.Trim(),
                    employeeNo = EmpNoBox.Text?.Trim() ?? "",
                    position = PositionBox.Text?.Trim() ?? "",
                    department = (DeptBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString() ?? DeptBox.Text?.Trim() ?? "",
                    phone = PhoneBox.Text?.Trim() ?? "",
                    email = EmailBox.Text?.Trim() ?? "",
                    hireDate = HireDatePicker.SelectedDate ?? DateTime.Now,
                    salary = decimal.TryParse(SalaryBox.Text, out var sal) ? sal : 0m,
                    isActive = ActiveCheck.IsChecked ?? true
                };

                System.Net.Http.HttpResponseMessage resp;
                if (EditId.HasValue)
                {
                    var json = System.Text.Json.JsonSerializer.Serialize(payload);
                    var content = new System.Net.Http.StringContent(json, System.Text.Encoding.UTF8, "application/json");
                    resp = await _api.PutAsync($"/api/employees/{EditId:D}", content);
                }
                else
                {
                    var json = System.Text.Json.JsonSerializer.Serialize(payload);
                    var content = new System.Net.Http.StringContent(json, System.Text.Encoding.UTF8, "application/json");
                    resp = await _api.PostAsync("/api/employees", content);
                }

                if (resp.IsSuccessStatusCode)
                {
                    DialogResult = true;
                    Close();
                }
                else
                {
                    var body = await resp.Content.ReadAsStringAsync();
                    ErrorText.Text = $"Error: {(int)resp.StatusCode} - {body[..Math.Min(body.Length, 60)]}";
                }
            }
            catch (Exception ex)
            {
                ErrorText.Text = $"Error: {ex.Message[..Math.Min(ex.Message.Length, 60)]}";
            }
        }
    }
}
