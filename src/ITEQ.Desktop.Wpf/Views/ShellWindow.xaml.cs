using System.Windows;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class ShellWindow : Window
    {
        public ShellWindow(ShellViewModel vm)
        {
            InitializeComponent();
            DataContext = vm;
        }
    }
}