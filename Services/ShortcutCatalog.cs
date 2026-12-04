using ScreenKeys.Models;

namespace ScreenKeys.Services;

public static class ShortcutCatalog
{
    private static readonly HotkeyBinding[] PreviousDefaults =
    {
        new() { Name = "复制", Combo = "Ctrl+C" },
        new() { Name = "粘贴", Combo = "Ctrl+V" },
        new() { Name = "撤销", Combo = "Ctrl+Z" },
        new() { Name = "切换窗口", Combo = "Alt+Tab" },
    };

    private static readonly HotkeyBinding[] FiveKeyDefaults =
    {
        new() { Name = "Ctrl+Win", Combo = "Ctrl+Win" },
        new() { Name = "回车", Combo = "Enter" },
        new() { Name = "粘贴", Combo = "Ctrl+V" },
        new() { Name = "退格", Combo = "Backspace" },
        new() { Name = "ESC", Combo = "Escape" },
    };

    private static readonly HotkeyBinding[] SixKeyDefaults =
    {
        new() { Name = "Ctrl+Win", Combo = "Ctrl+Win" },
        new() { Name = "回车", Combo = "Enter" },
        new() { Name = "粘贴", Combo = "Ctrl+V" },
        new() { Name = "复制", Combo = "Ctrl+C" },
        new() { Name = "退格", Combo = "Backspace" },
        new() { Name = "ESC", Combo = "Escape" },
    };

    private static readonly HotkeyBinding[] SevenKeyDefaults =
    {
        new() { Name = "Ctrl+Win", Combo = "Ctrl+Win" },
        new() { Name = "回车", Combo = "Enter" },
        new() { Name = "粘贴", Combo = "Ctrl+V" },
        new() { Name = "复制", Combo = "Ctrl+C" },
        new() { Name = "退格", Combo = "Backspace" },
        new() { Name = "ESC", Combo = "Escape" },
        new() { Name = "录屏", Combo = "Win+Shift+R" },
    };

    private static readonly HotkeyBinding[] SevenKeyAltDefaults =
    {
        new() { Name = "Ctrl+Win", Combo = "Ctrl+Win" },
        new() { Name = "回车", Combo = "Enter" },
        new() { Name = "粘贴", Combo = "Ctrl+V" },
        new() { Name = "复制", Combo = "Ctrl+C" },
        new() { Name = "退格", Combo = "Backspace" },
        new() { Name = "ESC", Combo = "Escape" },
        new() { Name = "录屏", Combo = "Alt+Shift+R" },
    };

    private static readonly HotkeyBinding[] EightKeyDefaults =
    {
        new() { Name = "Ctrl+Win", Combo = "Ctrl+Win" },
        new() { Name = "回车", Combo = "Enter" },
        new() { Name = "粘贴", Combo = "Ctrl+V" },
        new() { Name = "复制", Combo = "Ctrl+C" },
        new() { Name = "退格", Combo = "Backspace" },
        new() { Name = "ESC", Combo = "Escape" },
        new() { Name = "录屏", Combo = "Alt+Shift+R" },
        new() { Name = "截屏", Combo = "Ctrl+Alt+A" },
    };

    private static readonly HotkeyBinding[] NineKeyAltShiftRDefaults =
    {
        new() { Name = "Ctrl+Win", Combo = "Ctrl+Win" },
        new() { Name = "回车", Combo = "Enter" },
        new() { Name = "粘贴", Combo = "Ctrl+V" },
        new() { Name = "复制", Combo = "Ctrl+C" },
        new() { Name = "退格", Combo = "Backspace" },
        new() { Name = "ESC", Combo = "Escape" },
        new() { Name = "录屏", Combo = "Alt+Shift+R" },
        new() { Name = "截屏", Combo = "Ctrl+Alt+A" },
        new() { Name = "空格", Combo = "Space" },
    };

    public static List<HotkeyBinding> Defaults() => new()
    {
        new() { Name = "Ctrl+Win", Combo = "Ctrl+Win" },
        new() { Name = "回车", Combo = "Enter" },
        new() { Name = "粘贴", Combo = "Ctrl+V" },
        new() { Name = "复制", Combo = "Ctrl+C" },
        new() { Name = "退格", Combo = "Backspace" },
        new() { Name = "ESC", Combo = "Escape" },
        new() { Name = "录屏", Combo = "RecordRegion" },
        new() { Name = "截屏", Combo = "Ctrl+Alt+A" },
        new() { Name = "空格", Combo = "Space" },
    };

    public static bool IsPreviousDefault(IReadOnlyList<HotkeyBinding> bindings) =>
        Matches(bindings, PreviousDefaults) || Matches(bindings, FiveKeyDefaults) ||
        Matches(bindings, SixKeyDefaults) || Matches(bindings, SevenKeyDefaults) ||
        Matches(bindings, SevenKeyAltDefaults) || Matches(bindings, EightKeyDefaults) ||
        Matches(bindings, NineKeyAltShiftRDefaults);

    private static bool Matches(IReadOnlyList<HotkeyBinding> bindings, IReadOnlyList<HotkeyBinding> expected) =>
        bindings.Count == expected.Count && bindings.Zip(expected).All(pair =>
            pair.First.Name == pair.Second.Name && pair.First.Combo == pair.Second.Combo);
}
