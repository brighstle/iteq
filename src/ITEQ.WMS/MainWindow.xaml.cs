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

namespace ITEQ.WMS;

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
        nav.BtnOnhand.Click += (s, e) => MainContent.Content = new Views.OnhandView();
        nav.BtnWaves.Click += (s, e) => MainContent.Content = new Views.WavesView();
        nav.BtnPick.Click += (s, e) => MainContent.Content = new Views.PickView();
        MainContent.Content = new Views.OnhandView();
    }
}