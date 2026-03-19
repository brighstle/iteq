using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class PosView : UserControl
    {
        public PosView()
        {
            InitializeComponent();
            var api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (!string.IsNullOrWhiteSpace(token))
                api.SetToken(token);
            DataContext = new PosViewModel(api);
        }

        // Press Enter in the search box → add the first suggestion to cart
        private void SearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                var vm = DataContext as PosViewModel;
                if (vm != null)
                {
                    // Scanner flow: exact barcode match → add immediately
                    if (!vm.TryAddByExactBarcode(vm.SearchText))
                    {
                        // Fallback: add first suggestion from dropdown
                        if (vm.FilteredProducts.Count > 0)
                            vm.SelectProductCommand.Execute(vm.FilteredProducts[0]);
                    }
                }
                e.Handled = true;
            }
        }

        private void IWantTo_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
                btn.ContextMenu.IsOpen = true;
        }
    }
}

