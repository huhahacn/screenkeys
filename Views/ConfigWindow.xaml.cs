using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ScreenKeys.Models;

namespace ScreenKeys.Views;

public partial class ConfigWindow : Window
{
    private readonly MainWindow _owner;
    private readonly List<HotkeyBinding> _bindings;

    public ConfigWindow(MainWindow owner, List<HotkeyBinding> bindings)
    {
        InitializeComponent();
        _owner = owner;
        _bindings = bindings;
        Owner = owner;
        RefreshList();
    }

    private void RefreshList()
    {
        BindingsHost.Children.Clear();

        foreach (var binding in _bindings)
        {
            var row = new Grid
            {
                Margin = new Thickness(0, 0, 0, 6),
            };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(86) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var name = new TextBlock
            {
                Text = binding.Name,
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 6, 0),
            };
            Grid.SetColumn(name, 0);
            row.Children.Add(name);

            var combo = new TextBlock
            {
                Text = binding.Combo,
                Foreground = new SolidColorBrush(Color.FromRgb(0xAA, 0xAA, 0xB2)),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 6, 0),
            };
            Grid.SetColumn(combo, 1);
            row.Children.Add(combo);

            var actions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
            };
            Grid.SetColumn(actions, 2);
            row.Children.Add(actions);

            var edit = new Button { Content = "编辑", MinWidth = 46 };
            edit.Click += (_, _) =>
            {
                _owner.Edit(binding);
                RefreshList();
            };
            actions.Children.Add(edit);

            var rename = new Button { Content = "重命名", MinWidth = 58 };
            rename.Click += (_, _) =>
            {
                _owner.Rename(binding);
                RefreshList();
            };
            actions.Children.Add(rename);

            var delete = new Button { Content = "删除", MinWidth = 46 };
            delete.Click += (_, _) =>
            {
                _owner.Delete(binding);
                RefreshList();
            };
            actions.Children.Add(delete);

            BindingsHost.Children.Add(row);
        }
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        _owner.AddButton_Click(this, new RoutedEventArgs());
        RefreshList();
    }

    private void ExitButton_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }
}
