using System;
using System.Windows;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class CustomerDialog : Window
    {
        public Guid? EditId { get; set; }

        public CustomerDialog(ITEQ.Client.Common.ApiClient api = null)
        {
            InitializeComponent();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }
    }
}
