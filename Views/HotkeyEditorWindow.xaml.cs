using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using ScreenKeys.Models;
using ScreenKeys.Services;

namespace ScreenKeys.Views;

/// <summary>编辑按钮：可改名称，也可录制快捷键。</summary>
public partial class HotkeyEditorWindow : Window
{
    private readonly HotkeyBinding _binding;
    private readonly bool _editCombo;
    private bool _recording;
    private string _combo = "";

    public HotkeyEditorWindow(HotkeyBinding binding, bool editCombo = true)
    {
        InitializeComponent();
        _binding = binding;
        _editCombo = editCombo;
        _combo = binding.Combo;

        NameBox.Text = binding.Name;
        NameBox.IsEnabled = true;
        ComboText.Text = _combo;
        RecordButton.IsEnabled = _editCombo;
        ClearButton.IsEnabled = _editCombo;
        Hint.Visibility = _editCombo ? Visibility.Visible : Visibility.Collapsed;
        Title = _editCombo ? "编辑按钮" : "重命名按钮";

        if (!_editCombo) ComboBorder.Visibility = Visibility.Collapsed;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        // 录制时捕获所有按键，包括系统键
        Focus();
    }

    private void RecordButton_Click(object sender, RoutedEventArgs e)
    {
        _recording = !_recording;
        RecordButton.Content = _recording ? "停止" : "录制";
        ComboText.Text = _recording ? "请按下组合键…" : _combo;
        ComboBorder.Background = new SolidColorBrush(_recording ? Color.FromRgb(0x88, 0x33, 0x33) : Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF));
        if (_recording) _combo = "";
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        _combo = "";
        ComboText.Text = "（空）";
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (!_recording) return;
        e.Handled = true;

        switch (e.Key)
        {
            case Key.LeftCtrl:
            case Key.RightCtrl:
            case Key.LeftAlt:
            case Key.RightAlt:
            case Key.LeftShift:
            case Key.RightShift:
            case Key.LWin:
            case Key.RWin:
                return; // 修饰键单独按下不算完成
            case Key.Escape:
                if (Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl)) break;
                e.Handled = false;
                RecordButton_Click(this, new RoutedEventArgs());
                return;
        }

        var parts = new List<string>();
        if (Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl)) parts.Add("Ctrl");
        if (Keyboard.IsKeyDown(Key.LeftAlt) || Keyboard.IsKeyDown(Key.RightAlt)) parts.Add("Alt");
        if (Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift)) parts.Add("Shift");
        if (Keyboard.IsKeyDown(Key.LWin) || Keyboard.IsKeyDown(Key.RWin)) parts.Add("Win");
        parts.Add(KeyboardSender.FriendlyName(e.Key));

        _combo = string.Join("+", parts);
        ComboText.Text = _combo;
        _recording = false;
        RecordButton.Content = "录制";
        ComboBorder.Background = new SolidColorBrush(Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF));
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        if (name.Length == 0)
        {
            MessageBox.Show("名称不能为空。", "ScreenKeys", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (_editCombo && string.IsNullOrEmpty(_combo))
        {
            MessageBox.Show("请先录制快捷键。", "ScreenKeys", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _binding.Name = name;
        if (_editCombo) _binding.Combo = _combo;
        DialogResult = true;
    }
}
