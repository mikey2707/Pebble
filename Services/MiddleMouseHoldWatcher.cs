using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace Pebble.Services;

/// <summary>
/// Global low-level mouse hook implementing OMenu-style "Hold · Aim · Release" on the middle mouse button:
/// - Quick middle-click (&lt; HoldDelayMs) replays a clean normal middle-click (preserves browser tab open/close).
/// - Holding middle mouse for HoldDelayMs spawns Pebble right at the cursor, tracks cursor aim,
///   and notifies on release so the hovered sector executes (or cancels in the center dead-zone).
/// </summary>
public sealed class MiddleMouseHoldWatcher : IDisposable
{
    private const int WH_MOUSE_LL = 14;
    private const int WM_MOUSEMOVE = 0x0200;
    private const int WM_MBUTTONDOWN = 0x0207;
    private const int WM_MBUTTONUP = 0x0208;
    private const uint LLMHF_INJECTED = 0x00000001;

    private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct MSLLHOOKSTRUCT
    {
        public NativeInput.POINT pt;
        public uint mouseData;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _holdTimer;
    private readonly LowLevelMouseProc _proc;
    private IntPtr _hookId = IntPtr.Zero;

    private bool _middleDown;
    private bool _gestureActive;
    private NativeInput.POINT _downPoint;

    public bool IsEnabled { get; set; } = true;
    public bool IsPaused { get; set; } = false;

    private int _holdDelayMs = 300;
    public int HoldDelayMs
    {
        get => _holdDelayMs;
        set
        {
            _holdDelayMs = Math.Clamp(value, 120, 1500);
            _holdTimer.Interval = TimeSpan.FromMilliseconds(_holdDelayMs);
        }
    }

    public event Action<int, int>? HoldTriggered;
    public event Action<int, int>? GestureMoved;
    public event Action<int, int>? GestureReleased;

    public MiddleMouseHoldWatcher(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        _proc = HookCallback;
        _holdTimer = new DispatcherTimer(DispatcherPriority.Send, dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(_holdDelayMs)
        };
        _holdTimer.Tick += HoldTimer_Tick;
    }

    public void Start()
    {
        if (_hookId != IntPtr.Zero) return;
        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;
        _hookId = SetWindowsHookEx(WH_MOUSE_LL, _proc, GetModuleHandle(curModule?.ModuleName), 0);
    }

    public void Stop()
    {
        _holdTimer.Stop();
        _middleDown = false;
        _gestureActive = false;

        if (_hookId == IntPtr.Zero) return;
        UnhookWindowsHookEx(_hookId);
        _hookId = IntPtr.Zero;
    }

    public void CancelActiveGesture()
    {
        _holdTimer.Stop();
        _middleDown = false;
        _gestureActive = false;
    }

    private void HoldTimer_Tick(object? sender, EventArgs e)
    {
        _holdTimer.Stop();
        if (!_middleDown || !IsEnabled || IsPaused) return;

        _gestureActive = true;
        NativeInput.GetCursorPos(out var pt);
        HoldTriggered?.Invoke(pt.X, pt.Y);
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && IsEnabled && !IsPaused)
        {
            int msg = wParam.ToInt32();
            if (msg is WM_MBUTTONDOWN or WM_MBUTTONUP or WM_MOUSEMOVE)
            {
                var info = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);

                // Never intercept our own synthetic middle-click replays
                if (info.dwExtraInfo == NativeInput.PebbleInjectedTag || (info.flags & LLMHF_INJECTED) != 0)
                {
                    return CallNextHookEx(_hookId, nCode, wParam, lParam);
                }

                if (msg == WM_MBUTTONDOWN)
                {
                    _middleDown = true;
                    _gestureActive = false;
                    _downPoint = info.pt;
                    _dispatcher.BeginInvoke(() =>
                    {
                        if (_middleDown && IsEnabled && !IsPaused)
                        {
                            _holdTimer.Stop();
                            _holdTimer.Interval = TimeSpan.FromMilliseconds(_holdDelayMs);
                            _holdTimer.Start();
                        }
                    });
                    return (IntPtr)1; // Swallow until we know if it's a quick click or a hold
                }

                if (msg == WM_MOUSEMOVE && _gestureActive)
                {
                    int x = info.pt.X;
                    int y = info.pt.Y;
                    _dispatcher.BeginInvoke(() =>
                    {
                        if (_gestureActive) GestureMoved?.Invoke(x, y);
                    });
                    return CallNextHookEx(_hookId, nCode, wParam, lParam);
                }

                if (msg == WM_MBUTTONUP && _middleDown)
                {
                    bool wasGesture = _gestureActive;
                    int x = info.pt.X;
                    int y = info.pt.Y;
                    _middleDown = false;
                    _gestureActive = false;

                    _dispatcher.BeginInvoke(() =>
                    {
                        _holdTimer.Stop();
                        if (wasGesture)
                        {
                            GestureReleased?.Invoke(x, y);
                        }
                        else
                        {
                            // Normal quick middle-click -> replay cleanly so browser tabs/links work normally
                            NativeInput.ReplayMiddleClick();
                        }
                    });
                    return (IntPtr)1;
                }
            }
        }

        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    public void Dispose() => Stop();
}
