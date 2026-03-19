using System.Windows;
using System.Windows.Controls;

namespace ITEQ.Desktop.Wpf.Controls
{
    [System.Windows.Markup.ContentProperty(nameof(SectionTiles))]
    public partial class DashboardSectionControl : UserControl
    {
        public DashboardSectionControl()
        {
            InitializeComponent();
        }

        // ── SectionTitle ──────────────────────────────────────
        public static readonly DependencyProperty SectionTitleProperty =
            DependencyProperty.Register(nameof(SectionTitle), typeof(string),
                typeof(DashboardSectionControl), new PropertyMetadata(string.Empty));

        public string SectionTitle
        {
            get => (string)GetValue(SectionTitleProperty);
            set => SetValue(SectionTitleProperty, value);
        }

        // ── SectionTiles (ContentProperty) ────────────────────
        public static readonly DependencyProperty SectionTilesProperty =
            DependencyProperty.Register(nameof(SectionTiles), typeof(object),
                typeof(DashboardSectionControl), new PropertyMetadata(null));

        public object SectionTiles
        {
            get => GetValue(SectionTilesProperty);
            set => SetValue(SectionTilesProperty, value);
        }
    }
}
