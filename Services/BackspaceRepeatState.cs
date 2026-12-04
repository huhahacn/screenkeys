namespace ScreenKeys.Services;

/// <summary>Tracks whether the Backspace repeat press is active.</summary>
public sealed class BackspaceRepeatState
{
    public bool IsHolding { get; private set; }

    public bool Start()
    {
        if (IsHolding) return false;
        IsHolding = true;
        return true;
    }

    public bool Stop()
    {
        if (!IsHolding) return false;
        IsHolding = false;
        return true;
    }
}
