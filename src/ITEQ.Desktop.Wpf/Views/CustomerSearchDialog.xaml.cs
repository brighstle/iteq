using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class CustomerSearchDialog : Window
    {
        private readonly List<CustomerItem> _allCustomers;
        public CustomerItem? SelectedCustomer { get; private set; }

        public CustomerSearchDialog(List<CustomerItem> customers)
        {
            InitializeComponent();
            _allCustomers = customers;
            RefreshList("");
        }

        private void Search_TextChanged(object sender, TextChangedEventArgs e)
            => RefreshList(SearchBox.Text.Trim().ToLowerInvariant());

        private void RefreshList(string q)
        {
            var filtered = string.IsNullOrEmpty(q)
                ? _allCustomers
                : _allCustomers.Where(c =>
                    c.Name.ToLowerInvariant().Contains(q)).ToList();
            CustomerListBox.ItemsSource = filtered;
        }

        private void Select_Click(object sender, RoutedEventArgs e)
        {
            if (CustomerListBox.SelectedItem is CustomerItem c)
            {
                SelectedCustomer = c;
                DialogResult = true;
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
