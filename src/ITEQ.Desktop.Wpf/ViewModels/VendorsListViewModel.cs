using System.Collections.ObjectModel;
using System.Windows.Input;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class VendorsListViewModel
    {
        public ObservableCollection<VendorDto> Vendors { get; set; } = new();
        public ICommand AddVendorCommand { get; set; }

        public VendorsListViewModel()
        {
            // TODO: Load vendors from API and initialize command
        }
    }

    public class VendorDto
    {
        public string Name { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Email { get; set; } = "";
        public decimal Balance { get; set; }
    }
}