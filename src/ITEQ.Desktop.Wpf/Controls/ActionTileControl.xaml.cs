using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ITEQ.Desktop.Wpf.Controls
{
    public partial class ActionTileControl : UserControl
    {
        public ActionTileControl()
        {
            InitializeComponent();
        }

        // ── TileLabel ─────────────────────────────────────────
        public static readonly DependencyProperty TileLabelProperty =
            DependencyProperty.Register(nameof(TileLabel), typeof(string),
                typeof(ActionTileControl), new PropertyMetadata(string.Empty));

        public string TileLabel
        {
            get => (string)GetValue(TileLabelProperty);
            set => SetValue(TileLabelProperty, value);
        }

        // ── TileParam (CommandParameter) ──────────────────────
        public static readonly DependencyProperty TileParamProperty =
            DependencyProperty.Register(nameof(TileParam), typeof(string),
                typeof(ActionTileControl), new PropertyMetadata(string.Empty));

        public string TileParam
        {
            get => (string)GetValue(TileParamProperty);
            set => SetValue(TileParamProperty, value);
        }

        // ── TileCommand ───────────────────────────────────────
        public static readonly DependencyProperty TileCommandProperty =
            DependencyProperty.Register(nameof(TileCommand), typeof(ICommand),
                typeof(ActionTileControl), new PropertyMetadata(null));

        public ICommand TileCommand
        {
            get => (ICommand)GetValue(TileCommandProperty);
            set => SetValue(TileCommandProperty, value);
        }

        // ── TileIcon (arbitrary UIElement / Viewbox) ──────────
        public static readonly DependencyProperty TileIconProperty =
            DependencyProperty.Register(nameof(TileIcon), typeof(object),
                typeof(ActionTileControl), new PropertyMetadata(null));

        public object TileIcon
        {
            get => GetValue(TileIconProperty);
            set => SetValue(TileIconProperty, value);
        }
    }
}
