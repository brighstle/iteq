using ITEQ.Desktop.Wpf.Commands;
using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Threading.Tasks;
using ITEQ.Client.Common;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class ReportsViewModel : BaseViewModel
    {
        public ObservableCollection<string> ReportTypes { get; set; }
        public string SelectedReportType { get; set; }
        public ObservableCollection<object> ReportData { get; set; }
        public ICommand GenerateReportCommand { get; }

        private readonly ReportsClient _reportsClient;

        public ReportsViewModel(ReportsClient reportsClient)
        {
            _reportsClient = reportsClient;
            ReportTypes = new ObservableCollection<string> { "Profit & Loss", "Balance Sheet", "Trial Balance", "AR Aging", "AP Aging" };
            ReportData = new ObservableCollection<object>();
            GenerateReportCommand = new AsyncRelayCommand(GenerateReportAsync);
        }

        private async Task GenerateReportAsync()
        {
            ReportData.Clear();
            var data = await _reportsClient.GetReportAsync(SelectedReportType);
            // Ensure ReportsClient and DTOs are referenced
            foreach (var item in data)
                ReportData.Add(item);
        }
    }
}
