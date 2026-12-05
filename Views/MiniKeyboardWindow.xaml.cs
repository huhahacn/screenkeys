using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ScreenKeys.Services;

namespace ScreenKeys.Views;

/// <summary>屏幕小键盘：字母、数字、常用功能键，点哪发哪。</summary>
public partial class MiniKeyboardWindow : Window
{
    private bool _shift;
    private bool _caps;
    private bool _ctrl;
    private bool _alt;

    public MiniKeyboardWindow()
    {
        InitializeComponent();
        Build();
        MouseLeftButtonDown += Window_MouseLeftButtonDown;
        Loaded += (_, _) => WindowStyles.MakeNonActivatable(this);
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (FindVisualParent<Button>(e.OriginalSource as DependencyObject) is not null)
            return;

        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
            ConfigStore.SaveKbdPosition(Left, Top);
        }
    }

    private static T? FindVisualParent<T>(DependencyObject? source) where T : DependencyObject
    {
        while (source is not null)
        {
            if (source is T match) return match;
            source = VisualTreeHelper.GetParent(source);
        }
        return null;
    }

    private void Build()
    {
        Rows.Children.Clear();

        var close = new Button { Content = "\u2715", FontSize = 10, MinWidth = 28, Padding = new Thickness(3), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Tag = "✕", ToolTip = "Close" };
        close.Click += (_, _) => Close();

        var firstRow = CreateRow(new[] { "Esc", "!", "@", "#", "$", "%", "^", "&", "*", "(", ")", "F11", "F12" }, small: true);
        var firstRowGrid = new Grid();
        firstRowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        firstRowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(firstRow, 0);
        Grid.SetColumn(close, 1);
        firstRowGrid.Children.Add(firstRow);
        firstRowGrid.Children.Add(close);
        Rows.Children.Add(firstRowGrid);

        AddRow(new[] { "`", "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=", "Backspace" });
        AddRow(new[] { "Tab", "q", "w", "e", "r", "t", "y", "u", "i", "o", "p", "[", "]", "\\" });
        AddRow(new[] { "Caps", "a", "s", "d", "f", "g", "h", "j", "k", "l", ";", "'", "Enter" });
        AddRow(new[] { "Shift", "z", "x", "c", "v", "b", "n", "m", ",", ".", "/", "←", "↑", "↓", "→" });
        AddRow(new[] { "Ctrl", "Win", "Alt", "Space", "Alt", "Fn", "Ctrl", "PgUp", "PgDn", "Home", "End", "Ins", "Del" });
    }

    private void AddRow(string[] labels, bool small = false)
    {
        Rows.Children.Add(CreateRow(labels, small));
    }

    private StackPanel CreateRow(string[] labels, bool small = false)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 1) };
        foreach (var label in labels)
        {
            var btn = new Button
            {
                Content = label,
                MinWidth = small ? 28 : 34,
                FontSize = small ? 9 : 12,
                Padding = new Thickness(small ? 3 : 6, 3, small ? 3 : 6, 3),
                Tag = label,
            };
            btn.Click += KeyButton_Click;
            row.Children.Add(btn);
        }
        return row;
    }

    private void KeyButton_Click(object sender, RoutedEventArgs e)
    {
        var label = (string)((Button)sender).Tag;
        Press(label);
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) Close();
    }

    private void Press(string label)
    {
        switch (label)
        {
            case "Shift":
                _shift = !_shift;
                break;
            case "Caps":
                _caps = !_caps;
                break;
            case "Ctrl":
                _ctrl = !_ctrl;
                break;
            case "Alt":
                _alt = !_alt;
                break;
            case "Space":
                SendWithMods(Key.Space);
                break;
            case "Backspace":
                SendWithMods(Key.Back);
                break;
            case "Enter":
                SendWithMods(Key.Enter);
                break;
            case "Tab":
                SendWithMods(Key.Tab);
                break;
            case "Esc":
                SendWithMods(Key.Escape);
                break;
            case "Del":
                SendWithMods(Key.Delete);
                break;
            case "Ins":
                SendWithMods(Key.Insert);
                break;
            case "Home":
                SendWithMods(Key.Home);
                break;
            case "End":
                SendWithMods(Key.End);
                break;
            case "PgUp":
                SendWithMods(Key.PageUp);
                break;
            case "PgDn":
                SendWithMods(Key.PageDown);
                break;
            case "←":
                SendWithMods(Key.Left);
                break;
            case "↑":
                SendWithMods(Key.Up);
                break;
            case "↓":
                SendWithMods(Key.Down);
                break;
            case "→":
                SendWithMods(Key.Right);
                break;
            case "Fn":
                // 平板场景暂无定义，忽略
                break;
            default:
                if (label.Length == 1)
                {
                    var c = label[0];
                    var shift = _shift ^ _caps;
                    if ("!@#$%^&*()".Contains(c))
                        KeyboardSender.SendCharDirect(c);
                    else if (char.IsLetter(c) || char.IsDigit(c))
                        KeyboardSender.SendChar(shift ? char.ToUpperInvariant(c) : c, shift && char.IsLetter(c));
                    else
                        KeyboardSender.SendChar(c, _shift);
                }
                else if (label.StartsWith("F") && int.TryParse(label[1..], out var f) && f is >= 1 and <= 12)
                {
                    SendWithMods(KeyInterop.KeyFromVirtualKey(0x70 + f - 1));
                }
                break;
        }

        if (_shift && label is not ("Shift" or "Caps" or "Ctrl" or "Alt")) _shift = false;
        RefreshState();
    }

    private void SendWithMods(Key key)
    {
        var keys = new List<Key>();
        if (_ctrl) keys.Add(Key.LeftCtrl);
        if (_alt) keys.Add(Key.LeftAlt);
        if (_shift) keys.Add(Key.LeftShift);
        keys.Add(key);
        KeyboardSender.Send(keys);
    }

    private void RefreshState()
    {
        foreach (var row in Rows.Children.OfType<StackPanel>())
        {
            foreach (Button b in row.Children)
            {
                var label = (string)b.Tag;
                var active = label switch
                {
                    "Shift" => _shift,
                    "Caps" => _caps,
                    "Ctrl" => _ctrl,
                    "Alt" => _alt,
                    _ => false,
                };
                b.Background = active ? new SolidColorBrush(Color.FromRgb(0x66, 0x99, 0xFF)) : Brushes.Transparent;
            }
        }
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        ConfigStore.SaveKbdPosition(Left, Top);
        _shift = _caps = _ctrl = _alt = false;
    }
}
