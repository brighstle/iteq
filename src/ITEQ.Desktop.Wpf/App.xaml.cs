#nullable enable
using System;
using System.Windows;
using ITEQ.Client.Common;
using ITEQ.Desktop.Wpf.ViewModels;
using ITEQ.Desktop.Wpf.Views;

namespace ITEQ.Desktop.Wpf;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var module = ParseModule(e.Args);

        var api = new ApiClient();

        var vm = new LoginViewModel(api, module);
        var view = new LoginView { DataContext = vm };

        vm.RequestClose += (_, __) => view.Close();

        vm.LoginSucceeded += (_, args) =>
        {
            var shell = new ShellView();
            shell.SetUser(args.Username ?? "User", "Main Store");
            Application.Current.MainWindow = shell;
            shell.Show();

            if (args.StartModule == "pos")
                shell.NavigateToPOS();
        };

        view.Show();
    }

    private static string ParseModule(string[] args)
    {
        foreach (var a in args)
        {
            if (a.StartsWith("--module=", StringComparison.OrdinalIgnoreCase))
            {
                var v = a.Substring("--module=".Length).Trim().ToLowerInvariant();
                return v is "pos" or "wms" or "erp" ? v : "home";
            }
        }
        return "home";
    }
}
