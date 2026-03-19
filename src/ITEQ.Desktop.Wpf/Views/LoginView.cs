#nullable enable
using System.Windows;
using System.Windows.Controls;

namespace ITEQ.Desktop.Wpf.Views;

public partial class LoginView : Window
{
    public LoginView()
    {
        InitializeComponent();
    }

    private void Pwd_OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is ViewModels.LoginViewModel vm && sender is PasswordBox pb)
            vm.Password = pb.Password;
    }
}
