using System;
using System.Text.Json;
using System.Windows;
using ITEQ.Client.Common;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class WarehouseDialog : Window
    {
        private readonly ApiClient _api;
        public Guid? EditId { get; set; }

        public WarehouseDialog(ApiClient api)
        {
            InitializeComponent();
            _api = api;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";
            if (string.IsNullOrWhiteSpace(CodeBox.Text)) { ErrorText.Text = "Code is required."; return; }
            if (string.IsNullOrWhiteSpace(NameBox.Text)) { ErrorText.Text = "Name is required."; return; }

            try
            {
                var payload = new
                {
                    code = CodeBox.Text.Trim().ToUpper(),
                    name = NameBox.Text.Trim(),
                    isActive = ActiveCheck.IsChecked ?? true
                };
                var json = JsonSerializer.Serialize(payload);
                var content = new System.Net.Http.StringContent(json, System.Text.Encoding.UTF8, "application/json");

                System.Net.Http.HttpResponseMessage resp;
                if (EditId.HasValue)
                    resp = await _api.PutAsync($"/api/wms/warehouses/{EditId:D}", content);
                else
                    resp = await _api.PostAsync("/api/wms/warehouses", content);

                if (resp.IsSuccessStatusCode)
                {
                    DialogResult = true;
                    Close();
                }
                else
                {
                    var body = await resp.Content.ReadAsStringAsync();
                    ErrorText.Text = $"Error {(int)resp.StatusCode}: {body[..Math.Min(body.Length, 60)]}";
                }
            }
            catch (Exception ex)
            {
                ErrorText.Text = $"Error: {ex.Message[..Math.Min(ex.Message.Length, 60)]}";
            }
        }
    }
}
