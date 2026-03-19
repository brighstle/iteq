using System.Windows;
using ITEQ.Installer.Wizard.Pages;

namespace ITEQ.Installer.Wizard
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            WizardFrame.Content = new WelcomePage();
        }
    }
}