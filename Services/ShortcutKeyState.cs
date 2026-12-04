using System.Windows.Input;

namespace ScreenKeys.Services;

/// <summary>Tracks modifier keys deliberately held by a toggle shortcut.</summary>
public sealed class ShortcutKeyState
{
    private static readonly Key[] ControlWinKeys = { Key.LeftCtrl, Key.LWin };
    private bool _controlWinHeld;

    public bool IsControlWinHeld => _controlWinHeld;

    public KeyTransition ToggleControlWin()
    {
        if (!_controlWinHeld)
        {
            _controlWinHeld = true;
            return new KeyTransition(ControlWinKeys, Array.Empty<Key>());
        }

        _controlWinHeld = false;
        return new KeyTransition(Array.Empty<Key>(), new[] { Key.LWin, Key.LeftCtrl });
    }

    public KeyTransition ReleaseAll()
    {
        if (!_controlWinHeld) return KeyTransition.Empty;

        _controlWinHeld = false;
        return new KeyTransition(Array.Empty<Key>(), new[] { Key.LWin, Key.LeftCtrl });
    }
}

public sealed record KeyTransition(IReadOnlyList<Key> KeyDown, IReadOnlyList<Key> KeyUp)
{
    public static KeyTransition Empty { get; } = new(Array.Empty<Key>(), Array.Empty<Key>());
}
