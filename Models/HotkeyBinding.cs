namespace ScreenKeys.Models;

/// <summary>一个悬浮条按钮的持久化定义。</summary>
public class HotkeyBinding
{
    public string Name { get; set; } = "按钮";
    /// <summary>形如 "Ctrl+C" / "Alt+Tab" / "Win+Shift+S" 的组合字符串。</summary>
    public string Combo { get; set; } = "F1";

    public override string ToString() => $"{Name}  ({Combo})";
}
