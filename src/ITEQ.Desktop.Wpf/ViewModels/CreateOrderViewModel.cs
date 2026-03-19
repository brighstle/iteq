using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.Commands;
using ITEQ.Desktop.Wpf.Views;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class CreateOrderViewModel : BaseViewModel
    {
        private readonly ApiClient _api;

        public ICommand SaveOrderCommand { get; }
        public ICommand NewOrderCommand { get; }
        public ICommand RemoveLineCommand { get; }
        public ICommand PrintCommand { get; }
        public ICommand EmailCommand { get; }
        public ICommand SelectProductCommand { get; }
        public ICommand FindCustomerCommand { get; }

        public CreateOrderViewModel(ApiClient api)
        {
            _api = api;

            // Commands
            SaveOrderCommand = new AsyncRelayCommand(SaveOrderAsync);
            NewOrderCommand = new RelayCommand(_ => NewOrder());
            RemoveLineCommand = new RelayCommand(p => RemoveLine(p as OrderLineItem));
            PrintCommand = new RelayCommand(_ => Print());
            EmailCommand = new RelayCommand(_ => Email());
            SelectProductCommand = new RelayCommand(product => SelectAndAddProduct(product as ProductItem));
            FindCustomerCommand = new RelayCommand(_ => FindCustomer());

            // Initialize
            OrderNumber = $"SO-{DateTime.Now:yyyyMMdd}-{new Random().Next(1000, 9999)}";
            OrderDate = DateTime.Today;
            RequiredDeliveryDate = DateTime.Today.AddDays(7);
            Customers = new ObservableCollection<CustomerItem>();
            FilteredCustomers = new ObservableCollection<CustomerItem>();
            OrderLines = new ObservableCollection<OrderLineItem>();
            FilteredProducts = new ObservableCollection<ProductItem>();
            StatusMessage = "⏳ Loading customers and products from server...";

            OrderLines.CollectionChanged += (_, __) =>
            {
                NotifyTotals();
            };

            // Load data immediately (fire and forget, but don't wait)
            Task.Run(async () => {
                try { await LoadCustomersAsync(); }
                catch (Exception ex) { StatusMessage = $"Customer load error: {ex.Message}"; }
            });

            Task.Run(async () => {
                try { await LoadProductsAsync(); }
                catch (Exception ex) { StatusMessage = $"Product load error: {ex.Message}"; }
            });
        }

        // ── Properties ──────────────────────────────────────────
        private string _orderNumber = "";
        public string OrderNumber
        {
            get => _orderNumber;
            set { _orderNumber = value; OnPropertyChanged(); }
        }

        private DateTime _orderDate = DateTime.Today;
        public DateTime OrderDate
        {
            get => _orderDate;
            set { _orderDate = value; OnPropertyChanged(); }
        }

        private DateTime _requiredDeliveryDate = DateTime.Today.AddDays(7);
        public DateTime RequiredDeliveryDate
        {
            get => _requiredDeliveryDate;
            set { _requiredDeliveryDate = value; OnPropertyChanged(); }
        }

        private string _poNumber = "";
        public string PoNumber
        {
            get => _poNumber;
            set { _poNumber = value; OnPropertyChanged(); }
        }

        private string _notes = "";
        public string Notes
        {
            get => _notes;
            set { _notes = value; OnPropertyChanged(); }
        }

        private string _statusMessage = "Ready to create order...";
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        // ── Customers ──────────────────────────────────────────
        private ObservableCollection<CustomerItem> _customers = new();
        public ObservableCollection<CustomerItem> Customers
        {
            get => _customers;
            set { _customers = value; OnPropertyChanged(); }
        }

        private CustomerItem? _selectedCustomer;
        public CustomerItem? SelectedCustomer
        {
            get => _selectedCustomer;
            set
            {
                if (_selectedCustomer != value)
                {
                    _selectedCustomer = value;
                    OnPropertyChanged();
                    UpdateCustomerInfo();
                }
            }
        }

        private string _customerSearchText = "";
        public string CustomerSearchText
        {
            get => _customerSearchText;
            set
            {
                if (_customerSearchText != value)
                {
                    _customerSearchText = value;
                    OnPropertyChanged();
                    FilterCustomers();
                }
            }
        }

        private ObservableCollection<CustomerItem> _filteredCustomers = new();
        public ObservableCollection<CustomerItem> FilteredCustomers
        {
            get => _filteredCustomers;
            set { _filteredCustomers = value; OnPropertyChanged(); }
        }

        private string _customerAddress = "";
        public string CustomerAddress
        {
            get => _customerAddress;
            set { _customerAddress = value; OnPropertyChanged(); }
        }

        private string _customerPhone = "";
        public string CustomerPhone
        {
            get => _customerPhone;
            set { _customerPhone = value; OnPropertyChanged(); }
        }

        private string _customerEmail = "";
        public string CustomerEmail
        {
            get => _customerEmail;
            set { _customerEmail = value; OnPropertyChanged(); }
        }

        // ── Products & Line Items ──────────────────────────────
        private ObservableCollection<ProductItem> _allProducts = new();

        private ObservableCollection<ProductItem> _filteredProducts = new();
        public ObservableCollection<ProductItem> FilteredProducts
        {
            get => _filteredProducts;
            set { _filteredProducts = value; OnPropertyChanged(); }
        }

        private ProductItem? _selectedProduct;
        public ProductItem? SelectedProduct
        {
            get => _selectedProduct;
            set
            {
                if (_selectedProduct != value)
                {
                    _selectedProduct = value;
                    OnPropertyChanged();
                }
            }
        }

        private string _productSearch = "";
        public string ProductSearch
        {
            get => _productSearch;
            set
            {
                if (_productSearch != value)
                {
                    _productSearch = value;
                    OnPropertyChanged();
                    FilterProducts();
                }
            }
        }

        private Visibility _dropdownVisibility = Visibility.Collapsed;
        public Visibility DropdownVisibility
        {
            get => _dropdownVisibility;
            set { _dropdownVisibility = value; OnPropertyChanged(); }
        }

        private ObservableCollection<OrderLineItem> _orderLines = new();
        public ObservableCollection<OrderLineItem> OrderLines
        {
            get => _orderLines;
            set { _orderLines = value; OnPropertyChanged(); }
        }

        private decimal _taxPercent = 16m;
        public decimal TaxPercent
        {
            get => _taxPercent;
            set { _taxPercent = value; OnPropertyChanged(); NotifyTotals(); }
        }

        // ── Calculations ──────────────────────────────────────
        public decimal Subtotal => OrderLines.Sum(l => l.LineTotal);
        public decimal DiscountTotal => OrderLines.Sum(l => (l.Quantity * l.Rate * l.DiscountPercent) / 100);
        public decimal TaxableAmount => Subtotal;
        public decimal TaxAmount => Math.Round(TaxableAmount * TaxPercent / 100m, 2);
        public decimal Total => Subtotal + TaxAmount - DiscountTotal;

        // ── Methods ──────────────────────────────────────────
        private async Task LoadCustomersAsync()
        {
            try
            {
                StatusMessage = "Loading customers...";
                var resp = await _api.GetAsync("/api/customers");

                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    StatusMessage = $"DEBUG: Got {json.Length} chars from API";

                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var list = JsonSerializer.Deserialize<List<CustomerItem>>(json, opts);

                    if (list != null)
                    {
                        Customers = new ObservableCollection<CustomerItem>(list);
                        FilteredCustomers = new ObservableCollection<CustomerItem>(Customers);
                        StatusMessage = $"✅ Loaded {Customers.Count} customers";
                    }
                    else
                    {
                        StatusMessage = "⚠ Deserialization failed (null result)";
                    }
                }
                else
                {
                    StatusMessage = $"⚠ API error {resp.StatusCode}: {await resp.Content.ReadAsStringAsync()}";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ Error: {ex.GetType().Name} - {ex.Message}";
            }
        }

        private async Task LoadProductsAsync()
        {
            try
            {
                StatusMessage = "Loading products...";
                var resp = await _api.GetAsync("/api/products?search=&pageSize=1000");

                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();

                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var list = JsonSerializer.Deserialize<List<ProductItem>>(json, opts);

                    if (list != null)
                    {
                        _allProducts = new ObservableCollection<ProductItem>(list);
                        FilteredProducts = new ObservableCollection<ProductItem>();
                        StatusMessage = _allProducts.Count > 0
                            ? $"✅ Loaded {_allProducts.Count} products"
                            : "WARNING: No products returned from API. Check backend connection.";
                    }
                    else
                    {
                        StatusMessage = "⚠ Deserialization failed (null result)";
                    }
                }
                else
                {
                    StatusMessage = $"⚠ API error {resp.StatusCode}: {await resp.Content.ReadAsStringAsync()}";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ Error: {ex.GetType().Name} - {ex.Message}";
            }
        }

        private void FilterCustomers()
        {
            if (string.IsNullOrWhiteSpace(CustomerSearchText))
            {
                FilteredCustomers = new ObservableCollection<CustomerItem>(Customers);
                return;
            }

            var filtered = new ObservableCollection<CustomerItem>(
                (Customers ?? new())
                    .Where(c => c.Name.Contains(CustomerSearchText, StringComparison.OrdinalIgnoreCase))
                    .Take(20)
            );
            FilteredCustomers = filtered;
        }

        private void FilterProducts()
        {
            if (string.IsNullOrWhiteSpace(ProductSearch))
            {
                FilteredProducts.Clear();
                DropdownVisibility = Visibility.Collapsed;
                return;
            }

            var filtered = new ObservableCollection<ProductItem>(
                (_allProducts ?? new())
                    .Where(p => p.Name.Contains(ProductSearch, StringComparison.OrdinalIgnoreCase) ||
                               p.Sku.Contains(ProductSearch, StringComparison.OrdinalIgnoreCase) ||
                               p.Barcode.Contains(ProductSearch, StringComparison.OrdinalIgnoreCase))
                    .Take(10)
            );
            FilteredProducts = filtered;
            DropdownVisibility = filtered.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void UpdateCustomerInfo()
        {
            if (SelectedCustomer != null)
            {
                CustomerAddress = SelectedCustomer.Name;
                CustomerPhone = $"Balance: KES {SelectedCustomer.Balance:N0}";
                CustomerEmail = $"Credit: KES {SelectedCustomer.Credit:N0}";
            }
        }

        private void SelectAndAddProduct(ProductItem? product)
        {
            if (product == null) return;

            // Check if product already exists in order
            var existing = OrderLines.FirstOrDefault(l => l.ProductId == product.Id);
            if (existing != null)
            {
                existing.Quantity++;
            }
            else
            {
                var newLine = new OrderLineItem
                {
                    ProductId = product.Id,
                    Item = product.Name,
                    Description = product.Description,
                    Quantity = 1,
                    Rate = product.SellPrice,
                    DiscountPercent = 0
                };
                newLine.PropertyChanged += OrderLine_PropertyChanged;
                OrderLines.Add(newLine);
            }

            // Clear search and hide dropdown
            ProductSearch = "";
            DropdownVisibility = Visibility.Collapsed;
            NotifyTotals();
            StatusMessage = $"✅ Added {product.Name} to order";
        }

        private void OrderLine_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(OrderLineItem.Quantity) || e.PropertyName == nameof(OrderLineItem.LineTotal))
            {
                NotifyTotals();
            }
        }

        private void FindCustomer()
        {
            var dialog = new CustomerSearchDialog(Customers.ToList())
            {
                Owner = Application.Current.MainWindow
            };
            if (dialog.ShowDialog() == true && dialog.SelectedCustomer != null)
            {
                SelectedCustomer = dialog.SelectedCustomer;
                StatusMessage = $"✅ Customer selected: {dialog.SelectedCustomer.Name}";
            }
        }

        private void RemoveLine(OrderLineItem? line)
        {
            if (line != null && OrderLines.Contains(line))
            {
                line.PropertyChanged -= OrderLine_PropertyChanged;
                OrderLines.Remove(line);
                StatusMessage = "✅ Line removed";
                NotifyTotals();
            }
        }

        private async Task SaveOrderAsync()
        {
            try
            {
                StatusMessage = "Saving order...";

                if (SelectedCustomer == null)
                {
                    StatusMessage = "❌ Please select a customer";
                    return;
                }

                if (OrderLines.Count == 0)
                {
                    StatusMessage = "❌ Order must have at least one line item";
                    return;
                }

                var orderData = new
                {
                    customerId = SelectedCustomer.Id,
                    orderNumber = OrderNumber,
                    orderDate = OrderDate,
                    requiredDeliveryDate = RequiredDeliveryDate,
                    poNumber = PoNumber,
                    notes = Notes,
                    lines = OrderLines.Select(l => new
                    {
                        productId = l.ProductId,
                        quantity = l.Quantity,
                        unitPrice = l.Rate,
                        discountPercent = l.DiscountPercent,
                        description = l.Description
                    }).ToList()
                };

                var json = JsonSerializer.Serialize(orderData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var resp = await _api.PostAsync("/api/erp/orders", content);

                if (resp.IsSuccessStatusCode)
                {
                    StatusMessage = "✅ Order saved successfully!";
                    NewOrder();
                }
                else
                {
                    var error = await resp.Content.ReadAsStringAsync();
                    StatusMessage = $"❌ Error: {error}";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ Error: {ex.Message}";
            }
        }

        private void NewOrder()
        {
            OrderNumber = $"SO-{DateTime.Now:yyyyMMdd}-{new Random().Next(1000, 9999)}";
            OrderDate = DateTime.Today;
            RequiredDeliveryDate = DateTime.Today.AddDays(7);
            PoNumber = "";
            Notes = "";
            SelectedCustomer = null;
            CustomerSearchText = "";
            ProductSearch = "";
            TaxPercent = 16m;
            foreach (var line in OrderLines)
            {
                line.PropertyChanged -= OrderLine_PropertyChanged;
            }
            OrderLines.Clear();
            StatusMessage = "Ready to create order...";

            NotifyTotals();
        }

        private void NotifyTotals()
        {
            OnPropertyChanged(nameof(Subtotal));
            OnPropertyChanged(nameof(DiscountTotal));
            OnPropertyChanged(nameof(TaxAmount));
            OnPropertyChanged(nameof(Total));
        }

        private void Print()
        {
            StatusMessage = "🖨 Print functionality coming soon...";
        }

        private void Email()
        {
            StatusMessage = "📧 Email functionality coming soon...";
        }
    }

    // ── DTOs ────────────────────────────────────────────────
    public class OrderLineItem : INotifyPropertyChanged
    {
        public long ProductId { get; set; }
        public string Item { get; set; } = "";
        public string Description { get; set; } = "";

        private decimal _quantity = 1;
        public decimal Quantity
        {
            get => _quantity;
            set
            {
                _quantity = value < 1 ? 1 : value;
                OnChanged();
                OnChanged(nameof(LineTotal));
            }
        }

        private decimal _rate = 0;
        public decimal Rate
        {
            get => _rate;
            set
            {
                _rate = value;
                OnChanged();
                OnChanged(nameof(LineTotal));
            }
        }

        private decimal _discountPercent = 0;
        public decimal DiscountPercent
        {
            get => _discountPercent;
            set
            {
                _discountPercent = value;
                OnChanged();
                OnChanged(nameof(LineTotal));
            }
        }

        public decimal LineTotal => (Quantity * Rate) - ((Quantity * Rate * DiscountPercent) / 100);

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
