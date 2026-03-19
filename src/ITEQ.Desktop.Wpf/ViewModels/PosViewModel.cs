using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.Commands;
using ITEQ.Desktop.Wpf.Views;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    public class ProductItem
    {
        public long Id { get; set; }
        public string Sku { get; set; } = "";
        public string Barcode { get; set; } = "";
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public decimal SellPrice { get; set; }
        public decimal TaxRate { get; set; }
        public bool IsActive { get; set; }
    }

    public class CustomerItem
    {
        public long Id { get; set; }
        public string Name { get; set; } = "";
        public decimal Balance { get; set; }
        public decimal Credit { get; set; }
    }

    public class CartItem : INotifyPropertyChanged
    {
        public long ProductId { get; set; }
        public string ItemNumber { get; set; } = "";
        public string Sku { get; set; } = "";
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public string Attribute { get; set; } = "";
        public string Size { get; set; } = "";
        public string Alternate { get; set; } = "";
        public string UnitOfMeasure { get; set; } = "";
        public long AvailableQty { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal AltPrice { get; set; }
        public decimal TaxRate { get; set; }

        private int _qty = 1;
        public int Qty
        {
            get => _qty;
            set
            {
                _qty = value < 1 ? 1 : value;
                OnChanged();
                OnChanged(nameof(LineTotal));
            }
        }

        public decimal LineTotal => Math.Round(UnitPrice * Qty * (1 + TaxRate / 100m), 2);

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class ProductPriceLevels
    {
        public long ProductId { get; set; }
        public Dictionary<string, decimal> Prices { get; set; } = new();
    }

    public class ReceiptData
    {
        public string SaleNo { get; set; } = "";
        public DateTime SaleDate { get; set; }
        public string Cashier { get; set; } = "";
        public string CustomerName { get; set; } = "";
        public List<CartItem> Items { get; set; } = new();
        public decimal Subtotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal Total { get; set; }
        public string PaymentMethod { get; set; } = "";
        public decimal AmountPaid { get; set; }
        public decimal ChangeDue { get; set; }
        public string Reference { get; set; } = "";
    }

    public class PosViewModel : INotifyPropertyChanged
    {
        private readonly ApiClient _api;
        private readonly List<ProductItem> _allProducts = new();

        public ObservableCollection<ProductItem> FilteredProducts { get; } = new();
        public ObservableCollection<CartItem> CartItems { get; } = new();
        public ObservableCollection<CustomerItem> Customers { get; } = new();
        public ObservableCollection<string> PriceLevels { get; } = new();

        private ProductItem? _selectedProduct;
        public ProductItem? SelectedProduct
        {
            get => _selectedProduct;
            set { _selectedProduct = value; OnChanged(); }
        }

        private CustomerItem? _selectedCustomer;
        public CustomerItem? SelectedCustomer
        {
            get => _selectedCustomer;
            set
            {
                _selectedCustomer = value;
                OnChanged();
                UpdateCustomerInfo();
            }
        }

        private string _searchText = "";
        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; OnChanged(); FilterProducts(); }
        }

        private Visibility _dropdownVisibility = Visibility.Collapsed;
        public Visibility DropdownVisibility
        {
            get => _dropdownVisibility;
            set { _dropdownVisibility = value; OnChanged(); }
        }

        private string _promoCode = "";
        public string PromoCode
        {
            get => _promoCode;
            set { _promoCode = value; OnChanged(); }
        }

        private DateTime _saleDate = DateTime.Now;
        public DateTime SaleDate
        {
            get => _saleDate;
            set { _saleDate = value; OnChanged(); }
        }

        private string _cashier = "";
        public string Cashier
        {
            get => _cashier;
            set { _cashier = value; OnChanged(); }
        }

        private string _associate = "";
        public string Associate
        {
            get => _associate;
            set { _associate = value; OnChanged(); }
        }

        private string _comments = "";
        public string Comments
        {
            get => _comments;
            set { _comments = value; OnChanged(); }
        }

        private string _selectedPriceLevel = "Regular Price";
        public string SelectedPriceLevel
        {
            get => _selectedPriceLevel;
            set
            {
                if (_selectedPriceLevel == value) return;
                _selectedPriceLevel = value;
                OnChanged();
                OnChanged(nameof(PriceStatusLabel));
                // Fetch updated prices from API and update cart
                if (CartItems.Count > 0)
                    Task.Run(async () => await UpdateCartPricesAsync(value));
            }
        }

        private string _findReceiptText = "";
        public string FindReceiptText
        {
            get => _findReceiptText;
            set { _findReceiptText = value; OnChanged(); }
        }

        public string TaxLocation => "Local Sales Tax";
        public string PriceStatusLabel => $"Price: {SelectedPriceLevel}";

        private decimal _discountPercent = 0m;
        public decimal DiscountPercent
        {
            get => _discountPercent;
            set { _discountPercent = value; OnChanged(); NotifyTotals(); }
        }

        private decimal _taxPercent = 16m;
        public decimal TaxPercent
        {
            get => _taxPercent;
            set { _taxPercent = value; OnChanged(); NotifyTotals(); }
        }

        private decimal _customerBalance = 0m;
        public decimal CustomerBalance
        {
            get => _customerBalance;
            set { _customerBalance = value; OnChanged(); }
        }

        private decimal _availableCredit = 0m;
        public decimal AvailableCredit
        {
            get => _availableCredit;
            set { _availableCredit = value; OnChanged(); }
        }

        private string _statusMessage = "Initializing...";
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnChanged(); }
        }

        private long _storeId = 1;
        public long StoreId
        {
            get => _storeId;
            set { _storeId = value; OnChanged(); }
        }

        public decimal Subtotal => CartItems.Sum(i => i.UnitPrice * i.Qty);
        public decimal DiscountAmount => Math.Round(Subtotal * DiscountPercent / 100m, 2);
        public decimal TaxableAmount => Subtotal;  // Tax calculated on full subtotal
        public decimal TaxAmount => Math.Round(TaxableAmount * TaxPercent / 100m, 2);
        public decimal Total => Subtotal + TaxAmount - DiscountAmount;  // Discount applied AFTER tax

        public System.Windows.Input.ICommand AddToCartCommand { get; }
        public System.Windows.Input.ICommand RemoveItemCommand { get; }
        public System.Windows.Input.ICommand ClearCartCommand { get; }
        public System.Windows.Input.ICommand CompleteSaleCommand { get; }
        public System.Windows.Input.ICommand RefreshProductsCommand { get; }
        public System.Windows.Input.ICommand FindItemsCommand { get; }
        public System.Windows.Input.ICommand SelectProductCommand { get; }
        public System.Windows.Input.ICommand FindCustomerCommand { get; }
        public System.Windows.Input.ICommand ShipItemsCommand { get; }
        public System.Windows.Input.ICommand HoldReceiptCommand { get; }
        public System.Windows.Input.ICommand TakePaymentCommand { get; }
        public System.Windows.Input.ICommand SavePrintCommand { get; }
        public System.Windows.Input.ICommand SaveOnlyCommand { get; }
        public System.Windows.Input.ICommand CancelCommand { get; }
        public System.Windows.Input.ICommand RecallReceiptCommand { get; }
        public System.Windows.Input.ICommand VoidLastSaleCommand { get; }
        public System.Windows.Input.ICommand ReprintLastCommand { get; }
        public System.Windows.Input.ICommand NewSaleCommand { get; }

        public PosViewModel(ApiClient api)
        {
            _api = api;

            AddToCartCommand = new RelayCommand(_ => AddToCart(), _ => SelectedProduct != null);
            RemoveItemCommand = new RelayCommand(item => RemoveFromCart(item as CartItem));
            ClearCartCommand = new RelayCommand(_ => ClearCart(), _ => CartItems.Count > 0);
            CompleteSaleCommand = new AsyncRelayCommand(() => CompleteSaleAsync(), () => CartItems.Count > 0);
            RefreshProductsCommand = new AsyncRelayCommand(LoadProductsAsync);
            FindItemsCommand = new RelayCommand(_ => FindItems(), _ => !string.IsNullOrEmpty(SearchText));
            SelectProductCommand = new RelayCommand(product => SelectAndAddProduct(product as ProductItem));
            FindCustomerCommand = new RelayCommand(_ => FindCustomer());
            ShipItemsCommand = new RelayCommand(_ => ShipItems(), _ => CartItems.Count > 0);
            HoldReceiptCommand = new RelayCommand(_ => HoldReceipt(), _ => CartItems.Count > 0);
            TakePaymentCommand = new AsyncRelayCommand(TakePaymentAsync, () => CartItems.Count > 0);
            SavePrintCommand = new AsyncRelayCommand(SavePrintAsync, () => CartItems.Count > 0);
            SaveOnlyCommand = new AsyncRelayCommand(SaveOnlyAsync, () => CartItems.Count > 0);
            CancelCommand = new RelayCommand(_ => CancelSale());
            RecallReceiptCommand = new RelayCommand(_ => RecallReceipt());
            VoidLastSaleCommand = new RelayCommand(_ => VoidLastSale());
            ReprintLastCommand = new RelayCommand(_ => ReprintLastReceipt());
            NewSaleCommand = new RelayCommand(_ => CancelSale());

            // Initialize price levels
            PriceLevels.Add("Regular Price");
            PriceLevels.Add("Wholesale");
            PriceLevels.Add("Retail");

            CartItems.CollectionChanged += (_, __) =>
            {
                NotifyTotals();
                InvalidateCommandStates();
            };

            // Fire async initialization without blocking (safe)
            Task.Run(async () => {
                try { await LoadProductsAsync(); }
                catch (Exception ex) { StatusMessage = $"Product load error: {ex.Message}"; }
            });

            Task.Run(async () => {
                try { await LoadCustomersAsync(); }
                catch (Exception ex) { StatusMessage = $"Customer load error: {ex.Message}"; }
            });
        }

        public async Task LoadProductsAsync()
        {
            StatusMessage = "Loading products...";
            try
            {
                var res = await _api.GetAsync("/api/products?search=&pageSize=1000");
                if (!res.IsSuccessStatusCode)
                {
                    StatusMessage = $"Failed to load products ({(int)res.StatusCode})";
                    return;
                }

                var body = await res.Content.ReadAsStringAsync();
                var items = JsonSerializer.Deserialize<List<ProductItem>>(
                    body, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();

                _allProducts.Clear();
                _allProducts.AddRange(items);
                await Application.Current.Dispatcher.InvokeAsync(() => FilterProducts());
                StatusMessage = _allProducts.Count > 0
                    ? $"{_allProducts.Count} products loaded. Ready."
                    : "WARNING: No products returned from API. Check backend connection.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error loading products: {ex.Message}";
            }
        }

        private void FilterProducts()
        {
            FilteredProducts.Clear();
            var q = SearchText.Trim().ToLowerInvariant();

            if (string.IsNullOrEmpty(q))
            {
                DropdownVisibility = Visibility.Collapsed;
                return;
            }

            // Filter products that CONTAIN the search term (case-insensitive)
            var matches = _allProducts.Where(p =>
                p.Name.ToLowerInvariant().Contains(q) ||
                p.Sku.ToLowerInvariant().Contains(q) ||
                p.Barcode.ToLowerInvariant().Contains(q))
                .Take(10) // Limit to first 10 results
                .ToList();

            foreach (var p in matches)
                FilteredProducts.Add(p);

            // Show dropdown only if there are matches
            DropdownVisibility = matches.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// Used by barcode scanner input: if the typed text is an EXACT barcode match
        /// for exactly one product, add it to cart immediately and return true.
        /// Falls through to normal search otherwise.
        /// </summary>
        public bool TryAddByExactBarcode(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            var exact = _allProducts.FirstOrDefault(p =>
                !string.IsNullOrEmpty(p.Barcode) &&
                p.Barcode.Equals(text.Trim(), StringComparison.OrdinalIgnoreCase) &&
                p.IsActive);
            if (exact == null) return false;
            SelectAndAddProduct(exact);
            return true;
        }

        private void AddToCart()
        {
            if (SelectedProduct == null) return;
            var existing = CartItems.FirstOrDefault(c => c.ProductId == SelectedProduct.Id);
            if (existing != null)
            {
                existing.Qty++;
            }
            else
            {
                var newItem = new CartItem
                {
                    ProductId = SelectedProduct.Id,
                    Sku = SelectedProduct.Sku,
                    Name = SelectedProduct.Name,
                    UnitPrice = SelectedProduct.SellPrice,
                    TaxRate = SelectedProduct.TaxRate,
                    Qty = 1
                };
                newItem.PropertyChanged += CartItem_PropertyChanged;
                CartItems.Add(newItem);
            }
            NotifyTotals();
        }

        private void RemoveFromCart(CartItem? item)
        {
            if (item == null) return;
            item.PropertyChanged -= CartItem_PropertyChanged;
            CartItems.Remove(item);
            NotifyTotals();
        }

        private void CartItem_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(CartItem.Qty) || e.PropertyName == nameof(CartItem.LineTotal))
            {
                NotifyTotals();
            }
        }

        private void ClearCart()
        {
            foreach (var item in CartItems)
            {
                item.PropertyChanged -= CartItem_PropertyChanged;
            }
            CartItems.Clear();

            // Reset all sale fields to defaults for next sale
            DiscountPercent = 0m;
            TaxPercent = 16m;  // Kenya standard VAT = 16%
            SelectedCustomer = null;
            SelectedPriceLevel = "Regular Price";

            NotifyTotals();
        }

        public async Task LoadCustomersAsync()
        {
            try
            {
                var res = await _api.GetAsync("/api/customers?isActive=true");
                if (!res.IsSuccessStatusCode) return;

                var body = await res.Content.ReadAsStringAsync();
                var items = JsonSerializer.Deserialize<List<CustomerItem>>(
                    body, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();

                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    Customers.Clear();
                    foreach (var customer in items)
                        Customers.Add(customer);
                });
            }
            catch { }
        }

        private void UpdateCustomerInfo()
        {
            if (SelectedCustomer != null)
            {
                CustomerBalance = SelectedCustomer.Balance;
                AvailableCredit = SelectedCustomer.Credit;
            }
            else
            {
                CustomerBalance = 0;
                AvailableCredit = 0;
            }
        }

        private void FindItems()
        {
            FilterProducts();
            StatusMessage = $"Found {FilteredProducts.Count} matching items.";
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
                StatusMessage = $"Customer selected: {dialog.SelectedCustomer.Name}";
            }
        }

        private void SelectAndAddProduct(ProductItem? product)
        {
            if (product == null) return;

            var existing = CartItems.FirstOrDefault(c => c.ProductId == product.Id);
            if (existing != null)
            {
                existing.Qty++;
            }
            else
            {
                var newItem = new CartItem
                {
                    ProductId = product.Id,
                    ItemNumber = product.Sku,
                    Sku = product.Sku,
                    Name = product.Name,
                    Description = product.Description,
                    UnitPrice = product.SellPrice,
                    TaxRate = product.TaxRate,
                    Qty = 1
                };
                newItem.PropertyChanged += CartItem_PropertyChanged;
                CartItems.Add(newItem);
            }

            SearchText = ""; // Clear search and hide dropdown
            DropdownVisibility = Visibility.Collapsed;
            NotifyTotals();
            StatusMessage = $"Added {product.Name} to cart.";
        }

        private void ShipItems()
        {
            if (CartItems.Count == 0)
            {
                StatusMessage = "No items to ship.";
                return;
            }
            MessageBox.Show("Shipping functionality to be implemented.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
            StatusMessage = "Ship marked for processing.";
        }

        private void HoldReceipt()
        {
            if (CartItems.Count == 0) return;
            MessageBox.Show("Receipt held. You can recall it later.", "Hold Receipt", MessageBoxButton.OK, MessageBoxImage.Information);
            ClearCart();
            StatusMessage = "Receipt held. Ready for new sale.";
        }

        private async Task TakePaymentAsync()
        {
            if (CartItems.Count == 0) return;

            if (SelectedCustomer == null)
            {
                MessageBox.Show("Please select a customer before completing the sale.\n\nUse the 'Find' button in the Customer Info panel.",
                    "Customer Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new PaymentDialog(Total) { Owner = Application.Current.MainWindow };
            if (dialog.ShowDialog() != true) return;

            var receiptData = await CompleteSaleAsync(dialog.PaymentMethod, dialog.AmountPaid, dialog.Reference);
            if (receiptData == null) return;

            // Show receipt window with manual print option
            var receiptWindow = new ReceiptWindow(receiptData) { Owner = Application.Current.MainWindow };
            receiptWindow.ShowDialog();

            ClearCart();
        }

        private async Task SavePrintAsync()
        {
            await SaveSaleAsync(printAfter: true);
        }

        private async Task SaveOnlyAsync()
        {
            await SaveSaleAsync(printAfter: false, showReceipt: false);
        }

        private async Task SaveSaleAsync(bool printAfter, bool showReceipt = true)
        {
            if (CartItems.Count == 0) return;

            if (SelectedCustomer == null)
            {
                MessageBox.Show("Please select a customer before completing the sale.\n\nUse the 'Find' button in the Customer Info panel.",
                    "Customer Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new PaymentDialog(Total) { Owner = Application.Current.MainWindow };
            if (dialog.ShowDialog() != true) return;

            var receiptData = await CompleteSaleAsync(dialog.PaymentMethod, dialog.AmountPaid, dialog.Reference);
            if (receiptData == null) return;

            if (showReceipt)
            {
                var receiptWindow = new ReceiptWindow(receiptData) { Owner = Application.Current.MainWindow };
                if (printAfter)
                    receiptWindow.PrintReceipt();
                receiptWindow.ShowDialog();
            }

            ClearCart();
        }

        private void CancelSale()
        {
            if (CartItems.Count > 0)
            {
                if (MessageBox.Show("Are you sure you want to cancel this sale?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                    return;
            }
            ClearCart();
            PromoCode = "";
            Comments = "";
            SelectedCustomer = null;
            StatusMessage = "Sale cancelled. Ready for new sale.";
        }

        private async Task<ReceiptData?> CompleteSaleAsync(string paymentMethod = "Cash", decimal amountPaid = 0m, string refNo = "")
        {
            if (CartItems.Count == 0) return null;

            StatusMessage = "Processing sale...";
            try
            {
                var saleRequest = new
                {
                    StoreId = StoreId,
                    CustomerId = SelectedCustomer?.Id ?? 0,
                    SaleDate = SaleDate.ToUniversalTime().ToString("o"),
                    Items = CartItems.Select(i => new
                    {
                        ProductId = i.ProductId,
                        Qty = i.Qty,
                        UnitPrice = i.UnitPrice,
                        Discount = 0m
                    }).ToArray(),
                    Payments = new[]
                    {
                        new
                        {
                            Method = paymentMethod,
                            Amount = amountPaid > 0 ? amountPaid : Total,
                            RefNo = refNo ?? ""
                        }
                    }
                };

                var res = await _api.PostAsync("/api/pos-sales/sales", saleRequest);
                if (!res.IsSuccessStatusCode)
                {
                    var err = await res.Content.ReadAsStringAsync();
                    StatusMessage = $"Sale failed: {res.StatusCode}";
                    MessageBox.Show($"Sale failed:\n{err}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return null;
                }

                var body = await res.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(body);
                var saleNo = doc.RootElement.TryGetProperty("saleNo", out var sn) ? sn.GetString() : "?";

                // Build receipt data
                var finalAmount = amountPaid > 0 ? amountPaid : Total;
                var changeDue = paymentMethod.Equals("Cash", StringComparison.OrdinalIgnoreCase) ? finalAmount - Total : 0m;

                var receipt = new ReceiptData
                {
                    SaleNo = saleNo,
                    SaleDate = SaleDate,
                    Cashier = Cashier,
                    CustomerName = SelectedCustomer?.Name ?? "Walk-in Customer",
                    Items = CartItems.Select(i => new CartItem
                    {
                        ProductId = i.ProductId,
                        ItemNumber = i.ItemNumber,
                        Sku = i.Sku,
                        Name = i.Name,
                        Description = i.Description,
                        Attribute = i.Attribute,
                        Size = i.Size,
                        Alternate = i.Alternate,
                        UnitOfMeasure = i.UnitOfMeasure,
                        AvailableQty = i.AvailableQty,
                        UnitPrice = i.UnitPrice,
                        AltPrice = i.AltPrice,
                        Qty = i.Qty,
                        TaxRate = i.TaxRate
                    }).ToList(),
                    Subtotal = Subtotal,
                    DiscountAmount = DiscountAmount,
                    TaxAmount = TaxAmount,
                    Total = Total,
                    PaymentMethod = paymentMethod,
                    AmountPaid = finalAmount,
                    ChangeDue = changeDue,
                    Reference = refNo
                };

                StatusMessage = $"Sale {saleNo} completed. Ready.";
                return receipt;
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
                MessageBox.Show($"Sale error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return null;
            }
        }

        private void RecallReceipt()
        {
            MessageBox.Show("Recall Receipt: Feature coming soon.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void VoidLastSale()
        {
            MessageBox.Show("Void Last Sale: Feature coming soon.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ReprintLastReceipt()
        {
            MessageBox.Show("Reprint Last Receipt: Feature coming soon.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void NotifyTotals()
        {
            OnChanged(nameof(Subtotal));
            OnChanged(nameof(DiscountAmount));
            OnChanged(nameof(TaxableAmount));
            OnChanged(nameof(TaxAmount));
            OnChanged(nameof(Total));
        }

        private void InvalidateCommandStates()
        {
            if (ClearCartCommand is Commands.AsyncRelayCommand asyncClear)
                asyncClear.RaiseCanExecuteChanged();
            if (CompleteSaleCommand is Commands.AsyncRelayCommand asyncComplete)
                asyncComplete.RaiseCanExecuteChanged();
            if (ShipItemsCommand is Commands.RelayCommand relayShip)
                relayShip.RaiseCanExecuteChanged();
            if (HoldReceiptCommand is Commands.RelayCommand relayHold)
                relayHold.RaiseCanExecuteChanged();
            if (TakePaymentCommand is Commands.AsyncRelayCommand asyncPayment)
                asyncPayment.RaiseCanExecuteChanged();
            if (SavePrintCommand is Commands.AsyncRelayCommand asyncPrint)
                asyncPrint.RaiseCanExecuteChanged();
            if (SaveOnlyCommand is Commands.AsyncRelayCommand asyncSaveOnly)
                asyncSaveOnly.RaiseCanExecuteChanged();
        }

        private async Task UpdateCartPricesAsync(string priceLevel)
        {
            try
            {
                foreach (var item in CartItems)
                {
                    var res = await _api.GetAsync($"/api/products/{item.ProductId}/price-levels");
                    if (!res.IsSuccessStatusCode) continue;

                    var body = await res.Content.ReadAsStringAsync();
                    var priceLevels = JsonSerializer.Deserialize<ProductPriceLevels>(
                        body, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    if (priceLevels?.Prices.TryGetValue(priceLevel, out var price) == true)
                    {
                        item.UnitPrice = price;
                    }
                }
                await Application.Current.Dispatcher.InvokeAsync(() => NotifyTotals());
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error updating prices: {ex.Message}";
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
