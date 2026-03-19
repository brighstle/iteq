using System.Windows.Controls;

namespace ITEQ.Desktop.Wpf
{
    public partial class PlaceholderView : UserControl
    {
        public string Title { get; set; }

        public PlaceholderView()
        {
            InitializeComponent();
            DataContext = this;
        }

        public PlaceholderView(string title) : this()
        {
            Title = title;
        }
    }
}