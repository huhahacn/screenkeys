using System.Windows.Threading;

namespace ScreenKeys.Services;

/// <summary>
/// 短按 / 长按判定：按下开始计时，按住达到阈值立即触发长按（不必等松手）；
/// 松手时若还没触发长按，就算一次短按。
/// </summary>
public sealed class HoldGestureDetector
{
    private readonly DispatcherTimer _timer;
    private readonly Action _onLongPress;
    private bool _armed;

    public HoldGestureDetector(int thresholdMs, Action onLongPress)
    {
        ThresholdMs = thresholdMs;
        _onLongPress = onLongPress;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(thresholdMs) };
        _timer.Tick += (_, _) =>
        {
            _timer.Stop();
            if (!_armed) return;
            LongPressed = true;
            _onLongPress();
        };
    }

    public int ThresholdMs { get; }

    /// <summary>本次按下是否已经触发过长按。</summary>
    public bool LongPressed { get; private set; }

    /// <summary>是否处于按下状态。</summary>
    public bool IsArmed => _armed;

    /// <summary>按下。已在按下状态时返回 false（重复事件忽略）。</summary>
    public bool Begin()
    {
        if (_armed) return false;
        _armed = true;
        LongPressed = false;
        _timer.Start();
        return true;
    }

    /// <summary>松手。返回 true 表示这是一次短按（本次未触发长按）。</summary>
    public bool End()
    {
        var wasShort = _armed && !LongPressed;
        Cancel();
        return wasShort;
    }

    /// <summary>放弃本次手势：鼠标移出、窗口失焦、远程链路断开时调用，避免状态卡住。</summary>
    public void Cancel()
    {
        _timer.Stop();
        _armed = false;
    }
}
