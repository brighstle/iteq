
using System.Collections.ObjectModel;
using System.Windows.Input;
using ITEQ.Desktop.Wpf.Services;
using ITEQ.Desktop.Wpf.Commands;
using ITEQ.Desktop.Wpf.Commands;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class ShellViewModel
    {
        public ObservableCollection<NavItem> LeftNavItems { get; set; } = new();
        public object CurrentView { get; set; }
        public string LoggedInUser { get; set; } = "";
        public string ApiBaseUrl { get; set; } = "";
        public string CurrentCompany { get; set; } = "";

        public ICommand NavigateHomeCommand { get; set; }
        public ICommand NavigateCustomersCommand { get; set; }
        public ICommand NavigateVendorsCommand { get; set; }
        public ICommand NavigateBankingCommand { get; set; }
        public ICommand NavigateEmployeesCommand { get; set; }
        public ICommand NavigateReportsCommand { get; set; }
        public ICommand NavigateAdminCommand { get; set; }

        private NavigationService _navigationService;
        public ShellViewModel()
        {
            _navigationService = new NavigationService();
            _navigationService.Register("WavePickingView", typeof(WavePickingViewModel));
            _navigationService.Register("LoadingSheetView", typeof(LoadingSheetViewModel));

            LeftNavItems.Add(new NavItem { Label = "Wave Picking", Command = new RelayCommand(_ => _navigationService.Navigate("WavePickingView")) });
            LeftNavItems.Add(new NavItem { Label = "Loading Sheet", Command = new RelayCommand(_ => _navigationService.Navigate("LoadingSheetView")) });
        }
    }
    public class NavItem
    {
        public string Label { get; set; } = "";
        public ICommand Command { get; set; }
    }
}