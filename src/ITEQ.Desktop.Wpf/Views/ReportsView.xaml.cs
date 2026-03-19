using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ITEQ.Client.Common;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class ReportsView : UserControl
    {
        private readonly ApiClient _api;
        private string _currentTag = string.Empty;
        private List<Dictionary<string, object?>> _currentData = new();

        public ReportsView()
        {
            InitializeComponent();
            _api = new ApiClient();
            var token = AuthTokenStore.LoadToken();
            if (token != null) _api.SetToken(token);
        }

        private async void Report_Click(object s, RoutedEventArgs e)
        {
            _currentTag = ((Button)s).Tag?.ToString() ?? string.Empty;
            ReportTitle.Text = ((Button)s).Content?.ToString() ?? string.Empty;
            EmptyText.Visibility = Visibility.Collapsed;
            ReportGrid.ItemsSource = null;
            StatusText.Text = "Loading...";
            ExportBtn.Visibility = Visibility.Collapsed;

            try
            {
                switch (_currentTag)
                {
                    // POS Reports
                    case "daily_sales":
                        await LoadDailySalesAsync(); break;
                    case "sales_by_product":
                        await LoadSalesByProductAsync(); break;
                    case "sales_by_cashier":
                        await LoadSalesByCashierAsync(); break;
                    case "sales_by_store":
                        await LoadSalesByStoreAsync(); break;
                    case "z_report":
                        await LoadZReportAsync(); break;
                    case "payment_summary":
                        await LoadPaymentSummaryAsync(); break;
                    case "returns":
                        await LoadReturnsAsync(); break;

                    // WMS Reports
                    case "wms_stock_levels":
                        await LoadWmsStockLevelsAsync(); break;
                    case "wms_stock_movement":
                        await LoadWmsStockMovementAsync(); break;
                    case "wms_low_stock":
                        await LoadWmsLowStockAsync(); break;
                    case "wms_goods_history":
                        await LoadWmsGoodsHistoryAsync(); break;

                    // ERP Reports
                    case "erp_profit_loss":
                        await LoadErpProfitLossAsync(); break;
                    case "erp_balance_sheet":
                        await LoadErpBalanceSheetAsync(); break;
                    case "erp_trial_balance":
                        await LoadErpTrialBalanceAsync(); break;
                    case "erp_ar_ap_aging":
                        await LoadErpArApAgingAsync(); break;
                    case "erp_statement":
                        await LoadErpStatementAsync(); break;

                    // Payroll Reports
                    case "payroll_summary":
                        await LoadPayrollSummaryAsync(); break;
                    case "payroll_payslips":
                        await LoadPayrollPayslipsAsync(); break;
                    case "payroll_statutory":
                        await LoadPayrollStatutoryAsync(); break;
                    case "payroll_earnings":
                        await LoadPayrollEarningsAsync(); break;

                    // Legacy/Other
                    case "stock_valuation":
                        await LoadStockValuationAsync(); break;
                    case "price_list":
                        await LoadPriceListAsync(); break;
                    case "low_stock":
                        await LoadLowStockAsync(); break;
                    case "accounts_receivable":
                        await LoadAccountsReceivableAsync(); break;
                }
                ExportBtn.Visibility = _currentData.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Error: {ex.Message}";
            }
        }

        // --- POS Reports ---
        private async Task LoadSalesByCashierAsync()
        {
            var resp = await _api.GetAsync("api/pos-sales/by-cashier");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }
            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var rows = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json, opts) ?? new();
            _currentData = rows;
            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} cashier(s).";
        }

        private async Task LoadSalesByStoreAsync()
        {
            var resp = await _api.GetAsync("api/pos-sales/by-store");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }
            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var rows = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json, opts) ?? new();
            _currentData = rows;
            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} store(s).";
        }

        private async Task LoadZReportAsync()
        {
            var resp = await _api.GetAsync("api/pos-sales/z-report");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }
            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var rows = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json, opts) ?? new();
            _currentData = rows;
            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} shift(s).";
        }

        private async Task LoadPaymentSummaryAsync()
        {
            var resp = await _api.GetAsync("api/pos-sales/payment-summary");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }
            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var rows = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json, opts) ?? new();
            _currentData = rows;
            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} payment method(s).";
        }

        private async Task LoadReturnsAsync()
        {
            var resp = await _api.GetAsync("api/pos-sales/returns");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }
            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var rows = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json, opts) ?? new();
            _currentData = rows;
            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} return(s).";
        }

        // --- WMS Reports ---
        private async Task LoadWmsStockLevelsAsync()
        {
            var resp = await _api.GetAsync("api/wms/inventory/stocklevels");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }
            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var rows = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json, opts) ?? new();
            _currentData = rows;
            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} item(s).";
        }

        private async Task LoadWmsStockMovementAsync()
        {
            var resp = await _api.GetAsync("api/wms/inventory/movement");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }
            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var rows = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json, opts) ?? new();
            _currentData = rows;
            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} movement(s).";
        }

        private async Task LoadWmsLowStockAsync()
        {
            var resp = await _api.GetAsync("api/wms/inventory/lowstock");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }
            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var rows = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json, opts) ?? new();
            _currentData = rows;
            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} low/out of stock item(s).";
        }

        private async Task LoadWmsGoodsHistoryAsync()
        {
            var resp = await _api.GetAsync("api/wms/inventory/goodshistory");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }
            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var rows = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json, opts) ?? new();
            _currentData = rows;
            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} record(s).";
        }

        // --- ERP Reports ---
        private async Task LoadErpProfitLossAsync()
        {
            var resp = await _api.GetAsync("api/erp/profitloss");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }
            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var rows = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json, opts) ?? new();
            _currentData = rows;
            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} row(s).";
        }

        private async Task LoadErpBalanceSheetAsync()
        {
            var resp = await _api.GetAsync("api/erp/balancesheet");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }
            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var rows = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json, opts) ?? new();
            _currentData = rows;
            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} row(s).";
        }

        private async Task LoadErpTrialBalanceAsync()
        {
            var resp = await _api.GetAsync("api/erp/trialbalance");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }
            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var rows = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json, opts) ?? new();
            _currentData = rows;
            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} row(s).";
        }

        private async Task LoadErpArApAgingAsync()
        {
            var resp = await _api.GetAsync("api/erp/ar-ap-aging");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }
            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var rows = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json, opts) ?? new();
            _currentData = rows;
            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} row(s).";
        }

        private async Task LoadErpStatementAsync()
        {
            var resp = await _api.GetAsync("api/erp/statement");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }
            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var rows = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json, opts) ?? new();
            _currentData = rows;
            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} row(s).";
        }

        // --- Payroll Reports ---
        private async Task LoadPayrollSummaryAsync()
        {
            var resp = await _api.GetAsync("api/payroll/summary");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }
            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var rows = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json, opts) ?? new();
            _currentData = rows;
            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} payroll run(s).";
        }

        private async Task LoadPayrollPayslipsAsync()
        {
            var resp = await _api.GetAsync("api/payroll/payslips");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }
            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var rows = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json, opts) ?? new();
            _currentData = rows;
            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} payslip(s).";
        }

        private async Task LoadPayrollStatutoryAsync()
        {
            var resp = await _api.GetAsync("api/payroll/statutory");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }
            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var rows = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json, opts) ?? new();
            _currentData = rows;
            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} deduction(s).";
        }

        private async Task LoadPayrollEarningsAsync()
        {
            var resp = await _api.GetAsync("api/payroll/earnings");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }
            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var rows = JsonSerializer.Deserialize<List<Dictionary<string, object?>>>(json, opts) ?? new();
            _currentData = rows;
            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} earning(s).";
        }

        private class DailySalesReportRow
        {
            public string Date { get; set; } = string.Empty;
            public int Transactions { get; set; }
            public decimal Total { get; set; }
            public decimal Tax { get; set; }
            public decimal Discount { get; set; }
        }

        private async Task LoadDailySalesAsync()
        {
            var resp = await _api.GetAsync("api/pos-sales/list");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }

            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var sales = JsonSerializer.Deserialize<List<SaleDto>>(json, opts) ?? new();

            var rows = sales
                .GroupBy(s => s.SaleDate.Date)
                .OrderByDescending(g => g.Key)
                .Select(g => new DailySalesReportRow
                {
                    Date = g.Key.ToString("dd/MM/yyyy"),
                    Transactions = g.Count(),
                    Total = g.Sum(s => s.GrandTotal),
                    Tax = g.Sum(s => s.TaxTotal),
                    Discount = g.Sum(s => s.DiscountAmount)
                }).ToList();

            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} day(s) of sales data.";
        }

        private class ProductSalesReportRow
        {
            public string ProductName { get; set; } = string.Empty;
            public int QuantitySold { get; set; }
            public decimal Revenue { get; set; }
        }

        private async Task LoadSalesByProductAsync()
        {
            var resp = await _api.GetAsync("api/pos-sales/list");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }

            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var sales = JsonSerializer.Deserialize<List<SaleDto>>(json, opts) ?? new();

            var rows = sales
                .SelectMany(s => s.Items ?? new())
                .GroupBy(i => i.ProductName)
                .OrderByDescending(g => g.Sum(i => i.LineTotal))
                .Select(g => new ProductSalesReportRow
                {
                    ProductName = g.Key,
                    QuantitySold = g.Sum(i => i.Qty),
                    Revenue = g.Sum(i => i.LineTotal)
                }).ToList();

            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} product(s).";
        }

        private class StockValuationReportRow
        {
            public string SKU { get; set; } = string.Empty;
            public string Product { get; set; } = string.Empty;
            public decimal CostPrice { get; set; }
            public decimal SellPrice { get; set; }
            public string Margin { get; set; } = string.Empty;
        }

        private async Task LoadStockValuationAsync()
        {
            var resp = await _api.GetAsync("api/products");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }

            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var products = JsonSerializer.Deserialize<List<ProductDto>>(json, opts) ?? new();

            var rows = products
                .Where(p => p.IsActive)
                .OrderBy(p => p.Name)
                .Select(p => new StockValuationReportRow
                {
                    SKU = p.Sku,
                    Product = p.Name,
                    CostPrice = p.CostPrice,
                    SellPrice = p.SellPrice,
                    Margin = p.CostPrice > 0 ? ((p.SellPrice - p.CostPrice) / p.SellPrice * 100m).ToString("N1") + "%" : "—"
                }).ToList();

            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} product(s).";
        }

        private class PriceListReportRow
        {
            public string SKU { get; set; } = string.Empty;
            public string Barcode { get; set; } = string.Empty;
            public string Product { get; set; } = string.Empty;
            public decimal SellPrice { get; set; }
            public decimal TaxRate { get; set; }
        }

        private async Task LoadPriceListAsync()
        {
            var resp = await _api.GetAsync("api/products");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }

            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var products = JsonSerializer.Deserialize<List<ProductDto>>(json, opts) ?? new();

            var rows = products
                .Where(p => p.IsActive)
                .OrderBy(p => p.Name)
                .Select(p => new PriceListReportRow
                {
                    SKU = p.Sku,
                    Barcode = p.Barcode,
                    Product = p.Name,
                    SellPrice = p.SellPrice,
                    TaxRate = p.TaxRate
                }).ToList();

            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} product(s).";
        }

        private class LowStockReportRow
        {
            public string SKU { get; set; } = string.Empty;
            public string Product { get; set; } = string.Empty;
            public int StockQty { get; set; }
            public int ReorderLevel { get; set; }
            public string Status { get; set; } = string.Empty;
        }

        private async Task LoadLowStockAsync()
        {
            var resp = await _api.GetAsync("api/products");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }

            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var products = JsonSerializer.Deserialize<List<ProductDto>>(json, opts) ?? new();

            var rows = products
                .Where(p => p.IsActive)
                .OrderBy(p => p.Name)
                .Select(p => new LowStockReportRow
                {
                    SKU = p.Sku,
                    Product = p.Name,
                    StockQty = 0, // Placeholder, update with real stock qty if available
                    ReorderLevel = 5,
                    Status = "Low Stock"
                }).ToList();

            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} low/zero stock item(s).";
        }

        private class AccountsReceivableReportRow
        {
            public string Customer { get; set; } = string.Empty;
            public string Phone { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string Location { get; set; } = string.Empty;
            public decimal Balance { get; set; }
        }

        private async Task LoadAccountsReceivableAsync()
        {
            var resp = await _api.GetAsync("api/erp/customers");
            if (!resp.IsSuccessStatusCode) { StatusText.Text = $"Error {(int)resp.StatusCode}"; return; }

            var json = await resp.Content.ReadAsStringAsync();
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var customers = JsonSerializer.Deserialize<List<CustomerArDto>>(json, opts) ?? new();

            var rows = customers
                .Where(c => c.IsActive)
                .OrderByDescending(c => c.Balance)
                .Select(c => new AccountsReceivableReportRow
                {
                    Customer = c.Name,
                    Phone = c.Phone,
                    Email = c.Email,
                    Location = c.Location,
                    Balance = c.Balance
                }).ToList();

            ReportGrid.ItemsSource = rows;
            StatusText.Text = $"{rows.Count} customer(s). Total: KES {customers.Sum(c => c.Balance):N2}";
        }

        private void Export_Click(object s, RoutedEventArgs e)
        {
            if (_currentData.Count == 0) return;
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                FileName = $"{_currentTag}_{DateTime.Now:yyyyMMdd}",
                DefaultExt = ".csv",
                Filter = "CSV files|*.csv"
            };
            if (dlg.ShowDialog() != true) return;

            var sb = new StringBuilder();
            var headers = _currentData[0].Keys.ToList();
            sb.AppendLine(string.Join(",", headers.Select(h => $"\"{h}\"")));
            foreach (var row in _currentData)
                sb.AppendLine(string.Join(",", headers.Select(h => $"\"{row[h]}\"")));

            File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show($"Exported {_currentData.Count} row(s) to:\n{dlg.FileName}",
                "Export", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // DTOs
        private class SaleDto
        {
            public DateTime SaleDate { get; set; }
            public decimal GrandTotal { get; set; }
            public decimal TaxTotal { get; set; }
            public decimal DiscountAmount { get; set; }
            public List<SaleItemDto>? Items { get; set; }
        }
        private class SaleItemDto
        {
            public string ProductName { get; set; } = string.Empty;
            public int Qty { get; set; }
            public decimal LineTotal { get; set; }
        }
        private class ProductDto
        {
            public string Sku { get; set; } = string.Empty;
            public string Barcode { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public decimal CostPrice { get; set; }
            public decimal SellPrice { get; set; }
            public decimal TaxRate { get; set; }
            public bool IsActive { get; set; }
        }
        private class CustomerArDto
        {
            public string Name { get; set; } = string.Empty;
            public string Phone { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string Location { get; set; } = string.Empty;
            public decimal Balance { get; set; }
            public bool IsActive { get; set; }
        }
    }
}
