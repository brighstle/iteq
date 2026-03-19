using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ITEQ.Desktop.Wpf
{
    public class PlaceholderViewModel : INotifyPropertyChanged
    {
        private string _title;
        public string Title
        {
            get => _title;
            set { _title = value; OnPropertyChanged(); }
        }

        public PlaceholderViewModel(string title = "Module")
        {
            Title = title;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}