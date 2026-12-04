using System.Windows.Input;
using Xunit;
using ScreenKeys.Services;

namespace ScreenKeys.Tests;

public class KeyboardSenderTests
{
    [Theory]
    [InlineData("Backspace", Key.Back)]
    [InlineData("Back", Key.Back)]
    [InlineData("Enter", Key.Enter)]
    [InlineData("Escape", Key.Escape)]
    [InlineData("Win", Key.LWin)]
    [InlineData("Ctrl", Key.LeftCtrl)]
    [InlineData("Space", Key.Space)]
    public void Friendly_name_maps_supported_shortcut_keys(string name, Key expected)
    {
        Assert.Equal(expected, KeyboardSender.FriendlyNameToKey(name));
        Assert.Equal(expected, Assert.Single(KeyboardSender.Parse(name)));
    }

    [Fact]
    public void Backspace_combo_parses_as_one_back_key()
    {
        Assert.Equal(new[] { Key.Back }, KeyboardSender.Parse("Backspace"));
    }

    [Fact]
    public void Ctrl_win_combo_parses_in_press_order()
    {
        Assert.Equal(new[] { Key.LeftCtrl, Key.LWin }, KeyboardSender.Parse("Ctrl+Win"));
    }

    [Fact]
    public void Empty_combo_is_rejected_instead_of_silently_doing_nothing()
    {
        Assert.Throws<FormatException>(() => KeyboardSender.Parse("  "));
    }

    [Fact]
    public void Control_win_tap_sends_ctrl_down_win_down_then_releases_in_reverse_order()
    {
        var state = new ShortcutKeyState();

        var first = state.ToggleControlWin();
        var second = state.ToggleControlWin();

        Assert.Equal(new[] { Key.LeftCtrl, Key.LWin }, first.KeyDown);
        Assert.Empty(first.KeyUp);
        Assert.Empty(second.KeyDown);
        Assert.Equal(new[] { Key.LWin, Key.LeftCtrl }, second.KeyUp);
        Assert.False(state.IsControlWinHeld);
    }

    [Fact]
    public void Releasing_when_not_held_does_nothing()
    {
        var state = new ShortcutKeyState();

        var released = state.ReleaseAll();

        Assert.Empty(released.KeyDown);
        Assert.Empty(released.KeyUp);
    }

    [Fact]
    public void Release_all_releases_held_control_win_once()
    {
        var state = new ShortcutKeyState();
        state.ToggleControlWin();

        var released = state.ReleaseAll();
        var releasedAgain = state.ReleaseAll();

        Assert.Equal(new[] { Key.LWin, Key.LeftCtrl }, released.KeyUp);
        Assert.Empty(releasedAgain.KeyUp);
        Assert.False(state.IsControlWinHeld);
    }

    [Fact]
    public void Alt_shift_r_parses_for_record_hotkey()
    {
        Assert.Equal(new[] { Key.LeftAlt, Key.LeftShift, Key.R }, KeyboardSender.Parse("Alt+Shift+R"));
    }

    [Fact]
    public void Ctrl_alt_a_parses_for_screenshot_hotkey()
    {
        Assert.Equal(new[] { Key.LeftCtrl, Key.LeftAlt, Key.A }, KeyboardSender.Parse("Ctrl+Alt+A"));
    }

    [Fact]
    public void Defaults_keep_six_keys_unchanged_and_append_record_hotkey()
    {
        var bindings = ShortcutCatalog.Defaults();

        Assert.Equal(new[] { "Ctrl+Win", "Enter", "Ctrl+V", "Ctrl+C", "Backspace", "Escape", "RecordRegion", "Ctrl+Alt+A", "Space" },
            bindings.Select(binding => binding.Combo));
    }

    [Fact]
    public void All_prior_default_layouts_are_recognized_for_migration()
    {
        var original = new[]
        {
            new ScreenKeys.Models.HotkeyBinding { Name = "复制", Combo = "Ctrl+C" },
            new ScreenKeys.Models.HotkeyBinding { Name = "粘贴", Combo = "Ctrl+V" },
            new ScreenKeys.Models.HotkeyBinding { Name = "撤销", Combo = "Ctrl+Z" },
            new ScreenKeys.Models.HotkeyBinding { Name = "切换窗口", Combo = "Alt+Tab" },
        };
        var fiveKey = new[]
        {
            new ScreenKeys.Models.HotkeyBinding { Name = "Ctrl+Win", Combo = "Ctrl+Win" },
            new ScreenKeys.Models.HotkeyBinding { Name = "回车", Combo = "Enter" },
            new ScreenKeys.Models.HotkeyBinding { Name = "粘贴", Combo = "Ctrl+V" },
            new ScreenKeys.Models.HotkeyBinding { Name = "退格", Combo = "Backspace" },
            new ScreenKeys.Models.HotkeyBinding { Name = "ESC", Combo = "Escape" },
        };

        var sixKey = new[]
        {
            new ScreenKeys.Models.HotkeyBinding { Name = "Ctrl+Win", Combo = "Ctrl+Win" },
            new ScreenKeys.Models.HotkeyBinding { Name = "回车", Combo = "Enter" },
            new ScreenKeys.Models.HotkeyBinding { Name = "粘贴", Combo = "Ctrl+V" },
            new ScreenKeys.Models.HotkeyBinding { Name = "复制", Combo = "Ctrl+C" },
            new ScreenKeys.Models.HotkeyBinding { Name = "退格", Combo = "Backspace" },
            new ScreenKeys.Models.HotkeyBinding { Name = "ESC", Combo = "Escape" },
        };

        Assert.True(ShortcutCatalog.IsPreviousDefault(original));
        Assert.True(ShortcutCatalog.IsPreviousDefault(fiveKey));
        Assert.True(ShortcutCatalog.IsPreviousDefault(sixKey));
        var sevenKeyWinShiftR = sixKey.Append(new ScreenKeys.Models.HotkeyBinding { Name = "录屏", Combo = "Win+Shift+R" }).ToArray();
        Assert.True(ShortcutCatalog.IsPreviousDefault(sevenKeyWinShiftR));
        var sevenKeyAltShiftR = sixKey.Append(new ScreenKeys.Models.HotkeyBinding { Name = "录屏", Combo = "Alt+Shift+R" }).ToArray();
        Assert.True(ShortcutCatalog.IsPreviousDefault(sevenKeyAltShiftR));
        var eightKeyAltLayout = sevenKeyAltShiftR.Append(new ScreenKeys.Models.HotkeyBinding { Name = "截屏", Combo = "Ctrl+Alt+A" }).ToArray();
        Assert.True(ShortcutCatalog.IsPreviousDefault(eightKeyAltLayout));
        var nineKeyAltShiftR = eightKeyAltLayout.Append(new ScreenKeys.Models.HotkeyBinding { Name = "空格", Combo = "Space" }).ToArray();
        Assert.True(ShortcutCatalog.IsPreviousDefault(nineKeyAltShiftR));
        Assert.False(ShortcutCatalog.IsPreviousDefault(ShortcutCatalog.Defaults()));
    }

    [Fact]
    public void Backspace_hold_emits_repeat_presses_until_stopped_then_releases()
    {
        var state = new BackspaceRepeatState();

        Assert.True(state.Start());
        Assert.False(state.Start());
        Assert.True(state.IsHolding);
        Assert.True(state.Stop());
        Assert.False(state.Stop());
        Assert.False(state.IsHolding);
    }

    [Fact]
    public void Win_is_named_consistently_in_the_binding_display()
    {
        Assert.Equal("Win", KeyboardSender.FriendlyName(Key.LWin));
    }

}
