using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ITEQ.POS;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var login = new Views.LoginView();
        var result = login.ShowDialog();
        if (result != true)
        {
            Application.Current.Shutdown();
            return;
        }
        var nav = (Views.NavMenu)this.FindName("NavMenu") ?? new Views.NavMenu();
        nav.BtnNewSale.Click += (s, e) => MainContent.Content = new Views.NewSaleView();
        nav.BtnReceipts.Click += (s, e) => MainContent.Content = new Views.ReceiptsView();
        nav.BtnEndOfDay.Click += (s, e) => MainContent.Content = new Views.EndOfDayView();
        MainContent.Content = new Views.NewSaleView();
    }
}