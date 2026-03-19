using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;

namespace ITEQ.Desktop.Wpf.Views
{
    public partial class ShellView : Window
    {
        private readonly DispatcherTimer _clock;
        private string _loggedInUser = "Guest";
        private string _branch = "Main Store";
        private readonly Stack<string> _navigationHistory = new();
        private string _currentView = "home";

        public ShellView()
        {
            InitializeComponent();

            // Status bar clock
            _clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _clock.Tick += (_, __) => StatusTime.Text = DateTime.Now.ToString("ddd dd MMM yyyy  HH:mm:ss");
            _clock.Start();
            StatusTime.Text = DateTime.Now.ToString("ddd dd MMM yyyy  HH:mm:ss");

            StatusServer.Text = "Server: Connected";
            ServerDot.Fill = new SolidColorBrush(Color.FromRgb(0x44, 0xBB, 0x44));

            // Wire up Home button
            BtnHome.Click += (_, __) => Navigate("home");

            // Load home dashboard by default
            ShowDashboard();
        }

        // ── Called by App.xaml.cs after login ──────────────────────────
        public void SetUser(string username, string branch = "Main Store")
        {
            _loggedInUser = username;
            _branch = branch;

            StatusUser.Text   = username;
            StatusBranch.Text = branch;
            HeaderUserText.Text   = $"User: {username}";
            HeaderBranchText.Text = branch;
        }

        public void NavigateToPOS() => Navigate("pos");

        // ── Central navigation with history tracking ─────────────────────────────────────────
        public void Navigate(string key)
        {
            // Track previous view in history (unless navigating to same view)
            if (key != _currentView && _currentView != null)
            {
                _navigationHistory.Push(_currentView);
            }

            _currentView = key;
            BtnBack.IsEnabled = _navigationHistory.Count > 0;

            UserControl? view = key switch
            {
                // Home & Dashboard
                "home"           => MakeDashboard(),

                // Sales / Point of Sale
                "sales"          => MakeDashboard(),
                "pos"            => new PosView(),
                "saleshistory"   => new SalesHistoryView(),
                "salesorder"     => new CreateOrderView(),
                "createorder"    => new CreateInvoiceView(),
                "orderlist"      => new OrderListView(),
                "endofday"       => new EndOfDayView(),

                // Customers
                "customers"      => new CustomersView(),
                "customerstatements" => new CustomerStatementsView(),
                "aftersales"     => new AfterSalesView(),
                "supportnotes"   => new SupportNotesView(),

                // Inventory
                "inventory"      => new InventoryDashboardView(),
                "inventorydash"  => new InventoryDashboardView(),
                "items"          => new InventoryWmsView(),
                "additem"        => MakePlaceholder("Add New Item"),
                "pricemanager"   => MakePlaceholder("Price Manager"),
                "receiveitems"   => new ReceiveItemsView(),
                "stockadjust"    => new StockAdjustmentsView(),
                "reorderlevels"  => new ReorderLevelsView(),

                // Purchasing
                "purchasing"     => new EnterBillView(),
                "enterbill"      => new EnterBillView(),
                "paybills"       => new PayBillsView(),
                "vendors"        => new VendorsView(),
                "polist"         => MakePlaceholder("Purchase Order List"),

                // Warehouse & Logistics
                "warehouse"      => new WarehouseView(),
                "loadingsheets"  => new LoadingSheetView(),
                "deliveries"     => new DeliveriesView(),
                "dispatch"       => new DispatchView(),
                "stockledger"    => new InventoryLedgerView(),
                "invledger"      => new InventoryLedgerView(),
                "transfers"      => new StockTransfersView(),
                "wavepicking"    => new WavePickingView(),
                "receiving"      => new ReceivingView(),
                "putaway"        => new PutawayView(),
                "stockcount"     => new StockCountView(),
                "replenishment"  => new ReplenishmentView(),

                // Financial
                "financial"      => new BankingView(),
                "banking"        => new BankingView(),
                "trialbalance"   => new ReportsView(),
                "bankregister"   => new BankRegisterView(),

                // Employees & Admin
                "employees"      => new EmployeesView(),
                "admin"          => new AdminView(),

                // Stores / Branches
                "stores"         => MakePlaceholder("Stores & Branches"),

                // Reports
                "reports"        => new ReportsView(),
                "viewreports"    => new ReportsView(),

                // File, Edit, View, Tools, Window, Help
                "file"           => MakePlaceholder("File Menu"),
                "edit"           => MakePlaceholder("Edit Menu"),
                "view"           => MakePlaceholder("View Menu"),
                "tools"          => MakePlaceholder("Tools"),
                "window"         => MakePlaceholder("Window Menu"),
                "help"           => MakePlaceholder("Help & Support"),

                _                => MakeDashboard()
            };

            SetContent(view);
        }

        // ── Back button handler ─────────────────────────────────────────
        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            if (_navigationHistory.Count > 0)
            {
                var previousView = _navigationHistory.Pop();
                _currentView = null; // Prevent history tracking on back navigation
                Navigate(previousView);
            }
        }

        // ── Menu bar click handler ─────────────────────────────────────
        private void Nav_Click(object sender, RoutedEventArgs e)
        {
            var key = (sender as MenuItem)?.Name switch
            {
                "MenuFile"         => "file",
                "MenuEdit"         => "edit",
                "MenuView"         => "view",
                "MenuSales"        => "sales",
                "MenuCustomers"    => "customers",
                "MenuInventory"    => "inventory",
                "MenuPurchasing"   => "purchasing",
                "MenuWarehouse"        => "warehouse",
                "MenuWarehouseSetup"   => "warehouse",
                "MenuReceiving"        => "receiving",
                "MenuPutaway"          => "putaway",
                "MenuWavePicking"      => "wavepicking",
                "MenuStockCount"       => "stockcount",
                "MenuReplenishment"    => "replenishment",
                "MenuStockLedger2"     => "stockledger",
                "MenuDeliveries"   => "deliveries",
                "MenuEmployees"    => "employees",
                "MenuFinancial"    => "financial",
                "MenuStores"       => "stores",
                "MenuReports"      => "reports",
                "MenuTools"        => "tools",
                "MenuWindow"       => "window",
                "MenuHelp"         => "help",
                "MenuHome"         => "home",
                "MenuVendors"      => "vendors",
                "MenuBanking"      => "banking",
                "MenuAdmin"        => "admin",
                "MenuPOS"          => "pos",
                _                  => "home"
            };
            Navigate(key);
        }

        // ── Helpers ────────────────────────────────────────────────────
        private void ShowDashboard() => SetContent(MakeDashboard());

        private UserControl MakeDashboard()
        {
            var api  = new ApiClient();
            var vm   = new HomeDashboardViewModel(Navigate, api);
            var view = new HomeDashboardView { DataContext = vm };
            return view;
        }

        private static UserControl MakePlaceholder(string title)
        {
            var vm   = new PlaceholderViewModel(title);
            var view = new PlaceholderView { DataContext = vm };
            return view;
        }

        private void SetContent(UIElement? content) =>
            MainContent.Content = content;
    }
}
