using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.Commands;

namespace ITEQ.Desktop.Wpf.ViewModels
{
    // ─── DTOs ────────────────────────────────────────────────────────────────

    public class CustomerDto
    {
        public long    Id       { get; set; }
        public string  Name     { get; set; } = "";
        public string  Code     { get; set; } = "";
        public string  Phone    { get; set; } = "";
        public string  Email    { get; set; } = "";
        public string  Location { get; set; } = "";
        public decimal Balance  { get; set; }
    }

    public class ProductLookupDto
    {
        public long    Id        { get; set; }
        public string  Name      { get; set; } = "";
        public string  Sku       { get; set; } = "";
        public decimal SellPrice { get; set; }
        public decimal TaxRate   { get; set; }
        public string  TaxCode   => TaxRate > 0 ? $"V{TaxRate:0}%" : "NO VAT";
    }

    public class InvoiceLineDto : INotifyPropertyChanged
    {
        private decimal _quantity        = 1;
        private decimal _rate            = 0;
        private decimal _discountPercent = 0;

        public long    ProductId   { get; set; }
        public string  Item        { get; set; } = "";
        public string  Description { get; set; } = "";
        public string  TaxCode     { get; set; } = "";
        public decimal TaxRate     { get; set; }

        public decimal Quantity
        {
            get => _quantity;
            set { _quantity = value; Fire(); Fire(nameof(LineAmount)); Fire(nameof(LineTax)); Fire(nameof(LineTotal)); }
        }

        public decimal Rate
        {
            get => _rate;
            set { _rate = value; Fire(); Fire(nameof(LineAmount)); Fire(nameof(LineTax)); Fire(nameof(LineTotal)); }
        }

        public decimal DiscountPercent
        {
            get => _discountPercent;
            set { _discountPercent = value; Fire(); Fire(nameof(LineAmount)); Fire(nameof(LineTax)); Fire(nameof(LineTotal)); }
        }

        public decimal LineAmount => Quantity * Rate * (1m - DiscountPercent / 100m);
        public decimal LineTax    => LineAmount * TaxRate / 100m;
        public decimal LineTotal  => LineAmount + LineTax;

        public event PropertyChangedEventHandler? PropertyChanged;
        private void Fire([CallerMemberName] string? n = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
    }

    public class OrderSummaryDto
    {
        public long    Id     { get; set; }
        public string  SaleNo { get; set; } = "";
        public string  Status { get; set; } = "";
        public decimal Total  { get; set; }
    }

    // ─── ViewModel ───────────────────────────────────────────────────────────

    public class CreateInvoiceViewModel : INotifyPropertyChanged
    {
        private readonly ApiClient _api;
        private long? _currentOrderId;
        private List<CustomerDto>      _allCustomers = new();
        private List<ProductLookupDto> _allProducts  = new();

        // Collections ---------------------------------------------------------
        private ObservableCollection<CustomerDto>      _customers        = new();
        private ObservableCollection<ProductLookupDto> _filteredProducts = new();
        private ObservableCollection<InvoiceLineDto>   _invoiceLines     = new();
        private ObservableCollection<string>           _paymentTerms     = new();

        // Selection -----------------------------------------------------------
        private CustomerDto?      _selectedCustomer;
        private ProductLookupDto? _selectedProduct;
        private string            _selectedPaymentTerm = "Net 30";

        // Customer info -------------------------------------------------------
        private string _customerSearchText = "";
        private string _customerAddress    = "";
        private string _customerPhone      = "";
        private string _customerEmail      = "";

        // Product / add-line panel -------------------------------------------
        private string  _productSearch  = "";
        private decimal _addQty         = 1;
        private decimal _addRate        = 0;
        private decimal _addDiscount    = 0;
        private string  _addDescription = "";

        // Invoice header ------------------------------------------------------
        private string   _invoiceNumber = "";
        private DateTime _invoiceDate   = DateTime.Today;
        private DateTime _dueDate       = DateTime.Today.AddDays(30);
        private string   _poNumber      = "";
        private string   _invoiceStatus = "Draft";
        private string   _notes         = "";

        // Totals --------------------------------------------------------------
        private decimal _subtotal      = 0;
        private decimal _discountTotal = 0;
        private decimal _taxTotal      = 0;
        private decimal _total         = 0;
        private decimal _amountPaid    = 0;
        private decimal _balanceDue    = 0;

        private string _statusMessage = "Ready — select a customer and add line items.";

        // ── Constructor ─────────────────────────────────────────────────────
        public CreateInvoiceViewModel(ApiClient api)
        {
            _api = api;

            PaymentTerms = new ObservableCollection<string>
                { "Due on Receipt", "Net 15", "Net 30", "Net 60", "Net 90" };

            CreateOrderCommand   = new AsyncRelayCommand(CreateOrderAsync);
            NewInvoiceCommand    = new RelayCommand(_ => NewInvoice());
            SaveDraftCommand     = new RelayCommand(_ => SaveDraft(),
                                       _ => SelectedCustomer != null && InvoiceLines.Count > 0);
            PostInvoiceCommand   = new RelayCommand(_ => PostInvoice(),
                                       _ => _currentOrderId.HasValue);
            PrintCommand         = new RelayCommand(_ => PrintInvoice(),
                                       _ => InvoiceLines.Count > 0);
            EmailCommand         = new RelayCommand(_ => EmailInvoice(),
                                       _ => SelectedCustomer != null);
            RecordPaymentCommand = new RelayCommand(_ => RecordPayment(),
                                       _ => _currentOrderId.HasValue && BalanceDue > 0);
            VoidCommand          = new RelayCommand(_ => VoidInvoice(),
                                       _ => _currentOrderId.HasValue);
            AddLineCommand       = new RelayCommand(_ => AddLine(),
                                       _ => SelectedProduct != null && AddQty > 0);
            RemoveLineCommand    = new RelayCommand(p => RemoveLine(p as InvoiceLineDto));

            NewInvoice();
            _ = LoadCustomersAsync();
            _ = LoadProductsAsync();
        }

        // ── Bindable Properties ──────────────────────────────────────────────
        public ObservableCollection<CustomerDto>      Customers        { get => _customers;        set { _customers = value;        OnChanged(); } }
        public ObservableCollection<ProductLookupDto> FilteredProducts { get => _filteredProducts; set { _filteredProducts = value; OnChanged(); } }
        public ObservableCollection<InvoiceLineDto>   InvoiceLines     { get => _invoiceLines;     set { _invoiceLines = value;     OnChanged(); } }
        public ObservableCollection<string>           PaymentTerms     { get => _paymentTerms;     set { _paymentTerms = value;     OnChanged(); } }

        public CustomerDto? SelectedCustomer
        {
            get => _selectedCustomer;
            set
            {
                _selectedCustomer = value; OnChanged();
                CustomerAddress = value?.Location ?? "";
                CustomerPhone   = value?.Phone    ?? "";
                CustomerEmail   = value?.Email    ?? "";
            }
        }

        public ProductLookupDto? SelectedProduct
        {
            get => _selectedProduct;
            set
            {
                _selectedProduct = value; OnChanged();
                if (value != null) { AddRate = value.SellPrice; AddDiscount = 0; AddDescription = ""; }
            }
        }

        public string SelectedPaymentTerm
        {
            get => _selectedPaymentTerm;
            set { _selectedPaymentTerm = value; OnChanged(); UpdateDueDateFromTerms(value); }
        }

        public string CustomerSearchText
        {
            get => _customerSearchText;
            set
            {
                _customerSearchText = value; OnChanged();
                var list = string.IsNullOrWhiteSpace(value)
                    ? _allCustomers
                    : _allCustomers.Where(c =>
                          c.Name.Contains(value, StringComparison.OrdinalIgnoreCase) ||
                          c.Code.Contains(value, StringComparison.OrdinalIgnoreCase)).ToList();
                Customers = new ObservableCollection<CustomerDto>(list);
            }
        }

        public string CustomerAddress { get => _customerAddress; set { _customerAddress = value; OnChanged(); } }
        public string CustomerPhone   { get => _customerPhone;   set { _customerPhone   = value; OnChanged(); } }
        public string CustomerEmail   { get => _customerEmail;   set { _customerEmail   = value; OnChanged(); } }

        public string ProductSearch
        {
            get => _productSearch;
            set
            {
                _productSearch = value; OnChanged();
                var list = string.IsNullOrWhiteSpace(value)
                    ? _allProducts.Take(50).ToList()
                    : _allProducts.Where(p =>
                          p.Name.Contains(value, StringComparison.OrdinalIgnoreCase) ||
                          p.Sku.Contains(value,  StringComparison.OrdinalIgnoreCase)).Take(80).ToList();
                FilteredProducts = new ObservableCollection<ProductLookupDto>(list);
            }
        }

        public decimal AddQty          { get => _addQty;         set { _addQty         = value; OnChanged(); } }
        public decimal AddRate         { get => _addRate;        set { _addRate         = value; OnChanged(); } }
        public decimal AddDiscount     { get => _addDiscount;    set { _addDiscount     = value; OnChanged(); } }
        public string  AddDescription  { get => _addDescription; set { _addDescription  = value; OnChanged(); } }

        public string   InvoiceNumber  { get => _invoiceNumber;  set { _invoiceNumber  = value; OnChanged(); } }
        public DateTime InvoiceDate    { get => _invoiceDate;    set { _invoiceDate    = value; OnChanged(); } }
        public DateTime DueDate        { get => _dueDate;        set { _dueDate        = value; OnChanged(); } }
        public string   PoNumber       { get => _poNumber;       set { _poNumber       = value; OnChanged(); } }
        public string   InvoiceStatus  { get => _invoiceStatus;  set { _invoiceStatus  = value; OnChanged(); } }
        public string   Notes          { get => _notes;          set { _notes          = value; OnChanged(); } }

        public decimal Subtotal      { get => _subtotal;      set { _subtotal      = value; OnChanged(); } }
        public decimal DiscountTotal { get => _discountTotal; set { _discountTotal = value; OnChanged(); } }
        public decimal TaxTotal      { get => _taxTotal;      set { _taxTotal      = value; OnChanged(); } }
        public decimal Total         { get => _total;         set { _total         = value; OnChanged(); } }
        public decimal AmountPaid    { get => _amountPaid;    set { _amountPaid    = value; OnChanged(); BalanceDue = Total - value; } }
        public decimal BalanceDue    { get => _balanceDue;    set { _balanceDue    = value; OnChanged(); } }
        public string  StatusMessage  { get => _statusMessage; set { _statusMessage = value; OnChanged(); } }

        // ── Commands ─────────────────────────────────────────────────────────
        public ICommand CreateOrderCommand   { get; }
        public ICommand NewInvoiceCommand    { get; }
        public ICommand SaveDraftCommand     { get; }
        public ICommand PostInvoiceCommand   { get; }
        public ICommand PrintCommand         { get; }
        public ICommand EmailCommand         { get; }
        public ICommand RecordPaymentCommand { get; }
        public ICommand VoidCommand          { get; }
        public ICommand AddLineCommand       { get; }
        public ICommand RemoveLineCommand    { get; }

        // ── Command Implementations ──────────────────────────────────────────
        private async Task CreateOrderAsync()
        {
            try
            {
                StatusMessage = "Creating order...";

                if (SelectedCustomer == null)
                {
                    StatusMessage = "❌ Please select a customer first";
                    return;
                }

                // Prepare order payload
                var orderData = new
                {
                    customerId = SelectedCustomer.Id,
                    orderDate = DateTime.Today,
                    requiredDeliveryDate = DateTime.Today.AddDays(7),
                    notes = Notes,
                    lines = InvoiceLines.Select(l => new
                    {
                        productId = l.ProductId,
                        quantity = l.Quantity,
                        unitPrice = l.Rate,
                        discountPercent = l.DiscountPercent
                    }).ToList()
                };

                var json = JsonSerializer.Serialize(orderData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var resp = await _api.PostAsync("/api/erp/orders", content);

                if (resp.IsSuccessStatusCode)
                {
                    var respJson = await resp.Content.ReadAsStringAsync();
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var result = JsonSerializer.Deserialize<dynamic>(respJson, opts);

                    StatusMessage = "✅ Order created successfully! Ready for invoice.";
                    NewInvoice(); // Clear form for next invoice
                }
                else
                {
                    var error = await resp.Content.ReadAsStringAsync();
                    StatusMessage = $"❌ Failed to create order: {error}";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ Error: {ex.Message}";
            }
        }

        private void NewInvoice()
        {
            foreach (var l in _invoiceLines) UnwireLine(l);
            _currentOrderId = null;
            InvoiceLines   = new ObservableCollection<InvoiceLineDto>();
            InvoiceNumber  = GenerateInvoiceNumber();
            InvoiceDate    = DateTime.Today;
            DueDate        = DateTime.Today.AddDays(30);
            PoNumber       = "";
            Notes          = "";
            InvoiceStatus  = "Draft";
            AmountPaid     = 0;
            SelectedPaymentTerm = "Net 30";
            SelectedCustomer    = null;
            CustomerSearchText  = "";
            SelectedProduct     = null;
            ProductSearch       = "";
            AddQty = 1; AddRate = 0; AddDiscount = 0;
            Recalculate();
            StatusMessage = $"New invoice {InvoiceNumber} ready.";
        }

        private async void SaveDraft()
        {
            if (SelectedCustomer == null || InvoiceLines.Count == 0) return;
            StatusMessage = "Saving draft…";
            try
            {
                if (_currentOrderId.HasValue)
                    await _api.DeleteAsync($"/api/pos/orders/{_currentOrderId}");

                var res   = await _api.PostAsync("/api/pos/orders", BuildOrderPayload("Draft"));
                var json  = await res.Content.ReadAsStringAsync();
                if (!res.IsSuccessStatusCode) { StatusMessage = $"Save failed: {res.StatusCode} — {json}"; return; }
                var doc   = JsonDocument.Parse(json);
                _currentOrderId = doc.RootElement.GetProperty("id").GetInt64();
                InvoiceStatus   = "Draft";
                StatusMessage   = $"Draft saved — {InvoiceNumber}";
            }
            catch (Exception ex) { StatusMessage = $"Save failed: {ex.Message}"; }
        }

        private async void PostInvoice()
        {
            if (!_currentOrderId.HasValue) { StatusMessage = "Save a draft first."; return; }
            StatusMessage = "Posting invoice…";
            try
            {
                await _api.DeleteAsync($"/api/pos/orders/{_currentOrderId}");
                var res   = await _api.PostAsync("/api/pos/orders", BuildOrderPayload("Sent"));
                var json  = await res.Content.ReadAsStringAsync();
                if (!res.IsSuccessStatusCode) { StatusMessage = $"Post failed: {res.StatusCode} — {json}"; return; }
                var doc   = JsonDocument.Parse(json);
                _currentOrderId = doc.RootElement.GetProperty("id").GetInt64();
                InvoiceStatus   = "Sent";
                StatusMessage   = $"Invoice {InvoiceNumber} posted — awaiting payment.";
            }
            catch (Exception ex) { StatusMessage = $"Post failed: {ex.Message}"; }
        }

        private void PrintInvoice()
        {
            if (InvoiceLines.Count == 0) return;
            try
            {
                var dlg = new System.Windows.Controls.PrintDialog();
                if (dlg.ShowDialog() != true) return;

                var doc = new FlowDocument
                {
                    PagePadding = new Thickness(50),
                    FontFamily  = new System.Windows.Media.FontFamily("Segoe UI"),
                    FontSize    = 12
                };

                doc.Blocks.Add(new Paragraph(new Run($"INVOICE  {InvoiceNumber}"))
                    { FontSize = 20, FontWeight = FontWeights.Bold,
                      Foreground = System.Windows.Media.Brushes.DarkBlue,
                      Margin = new Thickness(0, 0, 0, 6) });
                doc.Blocks.Add(new Paragraph(new Run(
                    $"Date: {InvoiceDate:dd MMM yyyy}   Due: {DueDate:dd MMM yyyy}"))
                    { Margin = new Thickness(0, 0, 0, 4) });
                doc.Blocks.Add(new Paragraph(new Run(
                    $"Bill To: {SelectedCustomer?.Name}  |  {CustomerPhone}  |  {CustomerEmail}"))
                    { Margin = new Thickness(0, 0, 0, 12) });

                var tbl = new Table();
                foreach (var w in new[] { 220d, 160d, 50d, 90d, 100d })
                    tbl.Columns.Add(new TableColumn { Width = new GridLength(w) });

                var hg  = new TableRowGroup();
                var hdr = new TableRow { Background = System.Windows.Media.Brushes.LightSteelBlue };
                foreach (var h in new[] { "Product", "Description", "Qty", "Rate", "Amount (KES)" })
                    hdr.Cells.Add(new TableCell(new Paragraph(new Run(h) { FontWeight = FontWeights.Bold })));
                hg.Rows.Add(hdr);
                tbl.RowGroups.Add(hg);

                var bg = new TableRowGroup();
                foreach (var line in InvoiceLines)
                {
                    var row = new TableRow();
                    row.Cells.Add(new TableCell(new Paragraph(new Run(line.Item))));
                    row.Cells.Add(new TableCell(new Paragraph(new Run(line.Description))));
                    row.Cells.Add(new TableCell(new Paragraph(new Run(line.Quantity.ToString("0.##")))));
                    row.Cells.Add(new TableCell(new Paragraph(new Run(line.Rate.ToString("N2")))));
                    row.Cells.Add(new TableCell(new Paragraph(new Run(line.LineTotal.ToString("N2")))));
                    bg.Rows.Add(row);
                }
                tbl.RowGroups.Add(bg);
                doc.Blocks.Add(tbl);

                doc.Blocks.Add(new Paragraph(new Run($"Subtotal:   KES {Subtotal:N2}")) { TextAlignment = TextAlignment.Right });
                if (DiscountTotal > 0)
                    doc.Blocks.Add(new Paragraph(new Run($"Discount:  (KES {DiscountTotal:N2})")) { TextAlignment = TextAlignment.Right });
                doc.Blocks.Add(new Paragraph(new Run($"VAT/Tax:    KES {TaxTotal:N2}")) { TextAlignment = TextAlignment.Right });
                doc.Blocks.Add(new Paragraph(new Run($"TOTAL:      KES {Total:N2}"))
                    { TextAlignment = TextAlignment.Right, FontSize = 14, FontWeight = FontWeights.Bold });
                if (BalanceDue > 0)
                    doc.Blocks.Add(new Paragraph(new Run($"Balance Due: KES {BalanceDue:N2}"))
                        { TextAlignment = TextAlignment.Right, Foreground = System.Windows.Media.Brushes.DarkRed });
                if (!string.IsNullOrWhiteSpace(Notes))
                    doc.Blocks.Add(new Paragraph(new Run($"Notes: {Notes}"))
                        { Margin = new Thickness(0, 14, 0, 0) });

                dlg.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator, $"Invoice {InvoiceNumber}");
                StatusMessage = $"Sent to printer — {InvoiceNumber}";
            }
            catch (Exception ex) { StatusMessage = $"Print error: {ex.Message}"; }
        }

        private void EmailInvoice()
        {
            if (SelectedCustomer == null) { StatusMessage = "Select a customer first."; return; }
            if (string.IsNullOrWhiteSpace(SelectedCustomer.Email))
            {
                StatusMessage = "Customer has no email address on file.";
                return;
            }
            try
            {
                var subject = Uri.EscapeDataString($"Invoice {InvoiceNumber}");
                var body    = Uri.EscapeDataString(
                    $"Dear {SelectedCustomer.Name},\r\n\r\nPlease find your invoice {InvoiceNumber} " +
                    $"for KES {Total:N2} due by {DueDate:dd MMM yyyy}.\r\n\r\nKind regards,\r\nITEQ Solutions Ltd");
                Process.Start(new ProcessStartInfo
                {
                    FileName        = $"mailto:{SelectedCustomer.Email}?subject={subject}&body={body}",
                    UseShellExecute = true
                });
                StatusMessage = $"Email client opened for {SelectedCustomer.Email}";
            }
            catch (Exception ex) { StatusMessage = $"Email error: {ex.Message}"; }
        }

        private async void RecordPayment()
        {
            if (!_currentOrderId.HasValue || BalanceDue <= 0) return;

            var choice = MessageBox.Show(
                $"Record payment of KES {BalanceDue:N2} for invoice {InvoiceNumber}?\n\n  Yes = CASH\n  No  = MPESA\n  Cancel = Abort",
                "Record Payment", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (choice == MessageBoxResult.Cancel) return;

            var method = choice == MessageBoxResult.Yes ? "CASH" : "MPESA";
            StatusMessage = $"Recording {method} payment…";
            try
            {
                var payments = new[] { new { method, amount = BalanceDue, refNo = "" } };
                var content  = new StringContent(
                    JsonSerializer.Serialize(payments), Encoding.UTF8, "application/json");
                var res = await _api.PostAsync($"/api/pos/orders/{_currentOrderId}/complete", content);
                if (!res.IsSuccessStatusCode) { StatusMessage = $"Payment failed: {res.StatusCode}"; return; }
                AmountPaid    = Total;
                InvoiceStatus = "Paid";
                StatusMessage = $"KES {AmountPaid:N2} received via {method} — invoice Paid.";
            }
            catch (Exception ex) { StatusMessage = $"Payment failed: {ex.Message}"; }
        }

        private async void VoidInvoice()
        {
            if (!_currentOrderId.HasValue) return;
            if (MessageBox.Show($"Void invoice {InvoiceNumber}?", "Confirm Void",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            StatusMessage = "Voiding…";
            try
            {
                var res = await _api.DeleteAsync($"/api/pos/orders/{_currentOrderId}");
                if (!res.IsSuccessStatusCode) { StatusMessage = $"Void failed: {res.StatusCode}"; return; }
                _currentOrderId = null;
                InvoiceStatus   = "Void";
                StatusMessage   = $"Invoice {InvoiceNumber} voided.";
            }
            catch (Exception ex) { StatusMessage = $"Void failed: {ex.Message}"; }
        }

        private void AddLine()
        {
            if (SelectedProduct == null || AddQty <= 0) return;

            var line = new InvoiceLineDto
            {
                ProductId      = SelectedProduct.Id,
                Item           = SelectedProduct.Name,
                Description    = AddDescription,
                Quantity       = AddQty,
                Rate           = AddRate,
                DiscountPercent = AddDiscount,
                TaxCode        = SelectedProduct.TaxCode,
                TaxRate        = SelectedProduct.TaxRate
            };

            WireLine(line);
            InvoiceLines.Add(line);
            Recalculate();

            SelectedProduct = null;
            ProductSearch   = "";
            AddQty          = 1;
            AddRate         = 0;
            AddDiscount     = 0;
            AddDescription  = "";
            StatusMessage   = $"Added: {line.Item}  (KES {line.LineTotal:N2})";
        }

        private void RemoveLine(InvoiceLineDto? line)
        {
            if (line == null) return;
            UnwireLine(line);
            InvoiceLines.Remove(line);
            Recalculate();
            StatusMessage = $"Removed: {line.Item}";
        }

        // ── Data Loading ──────────────────────────────────────────────────────
        private async Task LoadCustomersAsync()
        {
            StatusMessage = "Loading customers…";
            try
            {
                var res  = await _api.GetAsync("/api/customers?isActive=true&pageSize=1000");
                var json = await res.Content.ReadAsStringAsync();
                if (!res.IsSuccessStatusCode) { StatusMessage = $"Customer load failed: {res.StatusCode}"; return; }
                var doc  = JsonDocument.Parse(json);
                var arr  = doc.RootElement.TryGetProperty("items", out var pi) ? pi
                         : doc.RootElement.TryGetProperty("data",  out var pd) ? pd
                         : doc.RootElement;

                _allCustomers = arr.EnumerateArray().Select(e => new CustomerDto
                {
                    Id       = e.TryGetProperty("id",       out var v) ? v.GetInt64()   : 0,
                    Name     = e.TryGetProperty("name",     out v)     ? v.GetString()! : "",
                    Code     = e.TryGetProperty("code",     out v)     ? v.GetString()! : "",
                    Phone    = e.TryGetProperty("phone",    out v)     ? v.GetString()! : "",
                    Email    = e.TryGetProperty("email",    out v)     ? v.GetString()! : "",
                    Location = e.TryGetProperty("location", out v)     ? v.GetString()! : "",
                }).ToList();

                Application.Current?.Dispatcher.Invoke(() =>
                    Customers = new ObservableCollection<CustomerDto>(_allCustomers));
                StatusMessage = $"{_allCustomers.Count} customers loaded.";
            }
            catch (Exception ex) { StatusMessage = $"Customer load error: {ex.Message}"; }
        }

        private async Task LoadProductsAsync()
        {
            try
            {
                var res  = await _api.GetAsync("/api/products?search=&pageSize=1000");
                var json = await res.Content.ReadAsStringAsync();
                if (!res.IsSuccessStatusCode) { StatusMessage = $"Product load failed: {res.StatusCode}"; return; }
                var doc  = JsonDocument.Parse(json);
                var arr  = doc.RootElement.TryGetProperty("items", out var pi) ? pi
                         : doc.RootElement.TryGetProperty("data",  out var pd) ? pd
                         : doc.RootElement;

                _allProducts = arr.EnumerateArray().Select(e => new ProductLookupDto
                {
                    Id        = e.TryGetProperty("id",        out var v) ? v.GetInt64()    : 0,
                    Name      = e.TryGetProperty("name",      out v)     ? v.GetString()!  : "",
                    Sku       = e.TryGetProperty("sku",       out v)     ? v.GetString()!  : "",
                    SellPrice = e.TryGetProperty("sellPrice", out v)     ? v.GetDecimal()  : 0,
                    TaxRate   = e.TryGetProperty("taxRate",   out v)     ? v.GetDecimal()  : 0,
                }).ToList();

                Application.Current?.Dispatcher.Invoke(() =>
                    FilteredProducts = new ObservableCollection<ProductLookupDto>(_allProducts.Take(50)));
            }
            catch (Exception ex) { StatusMessage = $"Product load error: {ex.Message}"; }
        }

        // ── Helpers ───────────────────────────────────────────────────────────
        private static string GenerateInvoiceNumber() =>
            $"INV-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..5].ToUpper()}";

        private void UpdateDueDateFromTerms(string term) =>
            DueDate = term switch
            {
                "Due on Receipt" => DateTime.Today,
                "Net 15"         => DateTime.Today.AddDays(15),
                "Net 60"         => DateTime.Today.AddDays(60),
                "Net 90"         => DateTime.Today.AddDays(90),
                _                => DateTime.Today.AddDays(30)   // Net 30 default
            };

        private void WireLine(InvoiceLineDto line)   => line.PropertyChanged += OnLineChanged;
        private void UnwireLine(InvoiceLineDto line) => line.PropertyChanged -= OnLineChanged;
        private void OnLineChanged(object? s, PropertyChangedEventArgs e) => Recalculate();

        private void Recalculate()
        {
            Subtotal      = InvoiceLines.Sum(l => l.Quantity * l.Rate);
            DiscountTotal = InvoiceLines.Sum(l => l.Quantity * l.Rate * l.DiscountPercent / 100m);
            TaxTotal      = InvoiceLines.Sum(l => l.LineTax);
            Total         = InvoiceLines.Sum(l => l.LineTotal);
            BalanceDue    = Total - AmountPaid;
        }

        private object BuildOrderPayload(string status) => new
        {
            customerId = SelectedCustomer!.Id,
            saleNo     = InvoiceNumber,
            notes      = Notes,
            poNumber   = PoNumber,
            status,
            items = InvoiceLines.Select(l => new
            {
                productId       = l.ProductId,
                productName     = l.Item,
                quantity        = l.Quantity,
                unitPrice       = l.Rate,
                discountPercent = l.DiscountPercent,
                taxRate         = l.TaxRate,
                taxCode         = l.TaxCode
            }).ToArray()
        };

        // ── INotifyPropertyChanged ────────────────────────────────────────────
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}