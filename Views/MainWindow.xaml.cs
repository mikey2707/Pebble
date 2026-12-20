using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Pebble.Models;
using Pebble.Services;
using Forms = System.Windows.Forms;
using MediaColor = System.Windows.Media.Color;
using MediaBrushes = System.Windows.Media.Brushes;
using MediaPoint = System.Windows.Point;
using WpfPath = System.Windows.Shapes.Path;

namespace Pebble.Views;

public partial class MainWindow : Window
{
    private const int HotkeyId = 0x51A1;
    private const double WindowSize = 380;
    private const double RadialCenter = 160; // Half of 320x320 WheelContainer
    private const double RadialOrbitRadius = 102;
    private const double ButtonSize = 54;

    private WidgetSettings _settings;
    private readonly DispatcherTimer _idleTimer;
    private readonly DispatcherTimer _toastTimer;
    private OutsideClickWatcher? _outsideClickWatcher;
    private HwndSource? _hwndSource;

    private bool _isExpanded;
    private WheelMode _currentMode = WheelMode.Main;
    private bool _isDragging;
    private bool _dragMoved;
    private NativeInput.POINT _dragStartCursor;
    private double _dragStartLeft;
    private double _dragStartTop;

    // Saved orb position before edge-nudge during expansion
    private double _restLeft;
    private double _restTop;
    private bool _isNudged;

    private QuickNoteWindow? _quickNoteWindow;
    private GeminiAskWindow? _geminiAskWindow;

    public MainWindow(WidgetSettings settings)
    {
        _settings = settings;
        InitializeComponent();

        _idleTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.4) };
        _idleTimer.Tick += (_, _) =>
        {
            _idleTimer.Stop();
            if (!_isExpanded && _settings.IdleFadeEnabled && !FloatingOrb.IsMouseOver)
            {
                AnimateOpacity(FloatingOrb, 0.56, 420);
            }
        };

        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.1) };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            HideToast();
        };

        Loaded += MainWindow_Loaded;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        var helper = new WindowInteropHelper(this);
        NativeInput.MakeNonActivatingToolWindow(helper.Handle);

        _hwndSource = HwndSource.FromHwnd(helper.Handle);
        _hwndSource?.AddHook(WndProc);

        RegisterConfiguredHotkey(helper.Handle);

        _outsideClickWatcher = new OutsideClickWatcher(IsScreenPointInsideWheel, () =>
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (_isExpanded) CollapseWheel();
            });
        });
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeInput.WM_MOUSEACTIVATE)
        {
            handled = true;
            return (IntPtr)NativeInput.MA_NOACTIVATE;
        }

        if (msg == NativeInput.WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            ToggleWheelFromExternal();
        }

        return IntPtr.Zero;
    }

    private void RegisterConfiguredHotkey(IntPtr hwnd)
    {
        NativeInput.UnregisterHotKey(hwnd, HotkeyId);

        uint mods = ParseHotkeyModifiers(_settings.HotkeyModifiers);
        uint vk = ParseHotkeyVirtualKey(_settings.HotkeyKey);

        bool registered = NativeInput.RegisterHotKey(hwnd, HotkeyId, mods | NativeInput.MOD_NOREPEAT, vk);
        if (!registered)
        {
            registered = NativeInput.RegisterHotKey(
                hwnd,
                HotkeyId,
                NativeInput.MOD_ALT | NativeInput.MOD_SHIFT | NativeInput.MOD_NOREPEAT,
                NativeInput.VK_SPACE);
        }

        if (!registered)
        {
            NativeInput.RegisterHotKey(
                hwnd,
                HotkeyId,
                NativeInput.MOD_CONTROL | NativeInput.MOD_ALT | NativeInput.MOD_NOREPEAT,
                NativeInput.VK_SPACE);
        }
    }

    private static uint ParseHotkeyModifiers(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return NativeInput.MOD_ALT | NativeInput.MOD_SHIFT;
        uint mods = 0;
        foreach (string part in text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (part.Equals("Alt", StringComparison.OrdinalIgnoreCase)) mods |= NativeInput.MOD_ALT;
            else if (part.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) || part.Equals("Control", StringComparison.OrdinalIgnoreCase)) mods |= NativeInput.MOD_CONTROL;
            else if (part.Equals("Shift", StringComparison.OrdinalIgnoreCase)) mods |= NativeInput.MOD_SHIFT;
            else if (part.Equals("Win", StringComparison.OrdinalIgnoreCase)) mods |= 0x0008;
        }
        return mods == 0 ? NativeInput.MOD_ALT | NativeInput.MOD_SHIFT : mods;
    }

    private static uint ParseHotkeyVirtualKey(string? keyName)
    {
        if (string.IsNullOrWhiteSpace(keyName)) return NativeInput.VK_SPACE;
        if (Enum.TryParse<Key>(keyName.Trim(), ignoreCase: true, out var key))
        {
            int vk = KeyInterop.VirtualKeyFromKey(key);
            if (vk > 0) return (uint)vk;
        }
        return NativeInput.VK_SPACE;
    }

    public void ReloadSettings(WidgetSettings updated)
    {
        _settings = updated;
        ApplyTheme();
        if (_hwndSource is not null)
        {
            RegisterConfiguredHotkey(_hwndSource.Handle);
        }
        if (_isExpanded)
        {
            BuildRadialButtons(_currentMode, animateEntrance: false);
        }
        _quickNoteWindow?.ApplyTheme(_settings.IsDarkTheme);
        _geminiAskWindow?.ApplySettings(_settings);
        if (!_settings.IdleFadeEnabled)
        {
            _idleTimer.Stop();
            AnimateOpacity(FloatingOrb, 1.0, 200);
        }
        else
        {
            ResetIdleFadeTimer();
        }
        ShowToast("Settings reloaded");
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        ApplyTheme();
        RestoreOrDefaultPosition();
        ResetIdleFadeTimer();
    }

    private void RestoreOrDefaultPosition()
    {
        if (_settings.OrbCenterX >= 0 && _settings.OrbCenterY >= 0)
        {
            Left = _settings.OrbCenterX - WindowSize / 2.0;
            Top = _settings.OrbCenterY - WindowSize / 2.0;
            ClampOrbToVirtualScreen();
        }
        else
        {
            ResetOrbPosition(showToast: false);
        }

        _restLeft = Left;
        _restTop = Top;
    }

    public void ResetOrbPosition(bool showToast = true)
    {
        if (_isExpanded) CollapseWheel();

        var workArea = SystemParameters.WorkArea;
        double centerX = workArea.Right - 64;
        double centerY = workArea.Top + workArea.Height * 0.48;

        Left = centerX - WindowSize / 2.0;
        Top = centerY - WindowSize / 2.0;
        _restLeft = Left;
        _restTop = Top;
        SaveCurrentOrbCenter();

        if (showToast) ShowToast("Pebble position reset");
    }

    private void ClampOrbToVirtualScreen()
    {
        double minLeft = SystemParameters.VirtualScreenLeft - WindowSize / 2.0 + 36;
        double maxLeft = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - WindowSize / 2.0 - 36;
        double minTop = SystemParameters.VirtualScreenTop - WindowSize / 2.0 + 36;
        double maxTop = SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - WindowSize / 2.0 - 36;

        Left = Math.Clamp(Left, minLeft, maxLeft);
        Top = Math.Clamp(Top, minTop, maxTop);
    }

    private void SaveCurrentOrbCenter()
    {
        _settings.OrbCenterX = _restLeft + WindowSize / 2.0;
        _settings.OrbCenterY = _restTop + WindowSize / 2.0;
        SettingsService.Save(_settings);
    }

    private bool IsScreenPointInsideWheel(int screenX, int screenY)
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        double dipX = screenX / dpi.DpiScaleX;
        double dipY = screenY / dpi.DpiScaleY;

        double centerX = Left + WindowSize / 2.0;
        double centerY = Top + WindowSize / 2.0;
        double dx = dipX - centerX;
        double dy = dipY - centerY;
        double distance = Math.Sqrt(dx * dx + dy * dy);
        return distance <= 162; // Slightly generous radius around the 292px wheel
    }

    // -------------------------------------------------------------------------
    // Theme & Visual Styling (macOS Dark Glass / Light Frost)
    // -------------------------------------------------------------------------

    public void SetDarkTheme(bool isDark)
    {
        _settings.IsDarkTheme = isDark;
        SettingsService.Save(_settings);
        ApplyTheme();
        if (_isExpanded) BuildRadialButtons(_currentMode, animateEntrance: false);
        _quickNoteWindow?.ApplyTheme(isDark);
        _geminiAskWindow?.ApplyTheme(isDark);
        ShowToast(isDark ? "Dark Glass theme" : "Light Frost theme");
    }

    public void SetIdleFade(bool enabled)
    {
        _settings.IdleFadeEnabled = enabled;
        SettingsService.Save(_settings);
        if (!enabled)
        {
            _idleTimer.Stop();
            AnimateOpacity(FloatingOrb, 1.0, 200);
        }
        else
        {
            ResetIdleFadeTimer();
        }
        ShowToast(enabled ? "Idle fade on" : "Idle fade off");
    }

    private void ApplyTheme()
    {
        bool dark = _settings.IsDarkTheme;

        // Expanded Wheel Backdrop
        WheelBackdrop.Fill = new RadialGradientBrush
        {
            GradientOrigin = new MediaPoint(0.32, 0.22),
            Center = new MediaPoint(0.5, 0.5),
            RadiusX = 0.68,
            RadiusY = 0.68,
            GradientStops = new GradientStopCollection
            {
                new(dark ? ColorFromHex("#F0272B38") : ColorFromHex("#F4FCFDFE"), 0.0),
                new(dark ? ColorFromHex("#F4161822") : ColorFromHex("#ECE5EBF5"), 1.0)
            }
        };

        WheelOuterRim.Stroke = new LinearGradientBrush(
            dark ? ColorFromHex("#85FFFFFF") : ColorFromHex("#FFFFFFFF"),
            dark ? ColorFromHex("#24FFFFFF") : ColorFromHex("#6694A3B8"),
            new MediaPoint(0.15, 0.05),
            new MediaPoint(0.85, 0.95));

        WheelOrbitGuide.Stroke = new SolidColorBrush(dark ? ColorFromHex("#1FFFFFFF") : ColorFromHex("#241E293B"));

        // Center Hub
        HubBody.Fill = new LinearGradientBrush(
            dark ? ColorFromHex("#F21C1F2A") : ColorFromHex("#F6FFFFFF"),
            dark ? ColorFromHex("#F511131B") : ColorFromHex("#EEDEE4EF"),
            new MediaPoint(0.2, 0.1),
            new MediaPoint(0.8, 0.9));

        HubRim.Stroke = new LinearGradientBrush(
            dark ? ColorFromHex("#52FFFFFF") : ColorFromHex("#FFFFFFFF"),
            dark ? ColorFromHex("#16FFFFFF") : ColorFromHex("#4494A3B8"),
            new MediaPoint(0.1, 0.1),
            new MediaPoint(0.9, 0.9));

        HubTitleText.Foreground = new SolidColorBrush(dark ? ColorFromHex("#F8FAFC") : ColorFromHex("#0F172A"));
        HubSubtitleText.Foreground = new SolidColorBrush(dark ? ColorFromHex("#CBD5E1") : ColorFromHex("#475569"));

        // Toast Pill
        ToastPill.Background = new SolidColorBrush(dark ? ColorFromHex("#EC181B24") : ColorFromHex("#F2FFFFFF"));
        ToastPill.BorderBrush = new SolidColorBrush(dark ? ColorFromHex("#44FFFFFF") : ColorFromHex("#4494A3B8"));
        ToastPill.BorderThickness = new Thickness(1);
        ToastText.Foreground = new SolidColorBrush(dark ? ColorFromHex("#F8FAFC") : ColorFromHex("#0F172A"));
    }

    // -------------------------------------------------------------------------
    // Radial Actions Definition (Main, Snip, Tools)
    // -------------------------------------------------------------------------

    private List<RadialAction> GetActionsForMode(WheelMode mode)
    {
        return mode switch
        {
            WheelMode.Snip => new List<RadialAction>
            {
                new()
                {
                    Id = "snip-region",
                    Title = "Region Snip",
                    Subtitle = "Select area",
                    IconData = Icons.Crop,
                    AccentColor = ColorFromHex("#38BDF8"),
                    OnPrimaryClick = () => _ = RunSnipWithAutoHideAsync(ToolLauncher.LaunchSnipRegion)
                },
                new()
                {
                    Id = "snip-record",
                    Title = "Screen Record",
                    Subtitle = "Video capture",
                    IconData = Icons.Record,
                    AccentColor = ColorFromHex("#FB7185"),
                    OnPrimaryClick = () => _ = RunSnipWithAutoHideAsync(ToolLauncher.LaunchSnipRecord)
                },
                new()
                {
                    Id = "snip-delay",
                    Title = "3s Delay Snip",
                    Subtitle = "Timed capture",
                    IconData = Icons.Timer,
                    AccentColor = ColorFromHex("#FBBF24"),
                    OnPrimaryClick = () => _ = RunDelayedSnipAsync(3)
                },
                new()
                {
                    Id = "snip-app",
                    Title = "Snipping App",
                    Subtitle = "OCR & Editor",
                    IconData = Icons.AppWindow,
                    AccentColor = ColorFromHex("#A78BFA"),
                    OnPrimaryClick = () =>
                    {
                        CollapseWheel();
                        ToolLauncher.LaunchSnippingToolApp();
                    }
                }
            },

            WheelMode.Tools => new List<RadialAction>
            {
                new()
                {
                    Id = "tool-gemini-ask",
                    Title = $"{GetAiAppName()} Ask",
                    Subtitle = "Quick search bar",
                    IconData = Icons.Search,
                    AccentColor = ColorFromHex("#6366F1"),
                    OnPrimaryClick = () =>
                    {
                        CollapseWheel();
                        OpenGeminiAskBar();
                    }
                },
                new()
                {
                    Id = "tool-voice",
                    Title = "Voice Typing",
                    Subtitle = "Dictate (Win+H)",
                    IconData = Icons.Microphone,
                    AccentColor = ColorFromHex("#22D3EE"),
                    OnPrimaryClick = () =>
                    {
                        CollapseWheel();
                        _ = ToolLauncher.OpenVoiceTypingAsync();
                    }
                },
                new()
                {
                    Id = "tool-taskmgr",
                    Title = "Task Manager",
                    Subtitle = "System monitor",
                    IconData = Icons.Activity,
                    AccentColor = ColorFromHex("#4ADE80"),
                    OnPrimaryClick = () =>
                    {
                        CollapseWheel();
                        ToolLauncher.OpenTaskManager();
                    }
                },
                new()
                {
                    Id = "tool-terminal",
                    Title = "Terminal",
                    Subtitle = "Command shell",
                    IconData = Icons.Terminal,
                    AccentColor = ColorFromHex("#94A3B8"),
                    OnPrimaryClick = () =>
                    {
                        CollapseWheel();
                        ToolLauncher.OpenTerminal(_settings);
                    }
                },
                new()
                {
                    Id = "tool-calc",
                    Title = "Calculator",
                    Subtitle = "Quick math",
                    IconData = Icons.Calculator,
                    AccentColor = ColorFromHex("#FB923C"),
                    OnPrimaryClick = () =>
                    {
                        CollapseWheel();
                        ToolLauncher.OpenCalculator(_settings);
                    }
                },
                new()
                {
                    Id = "tool-mute",
                    Title = "Mute Audio",
                    Subtitle = "Toggle sound",
                    IconData = Icons.VolumeMute,
                    AccentColor = ColorFromHex("#F472B6"),
                    OnPrimaryClick = () =>
                    {
                        ToolLauncher.ToggleMute();
                        ShowToast("Audio mute toggled", ColorFromHex("#F472B6"));
                    },
                    KeepOpenAfterClick = true
                },
                new()
                {
                    Id = "tool-lock",
                    Title = "Lock PC",
                    Subtitle = "Secure screen",
                    IconData = Icons.Lock,
                    AccentColor = ColorFromHex("#F87171"),
                    OnPrimaryClick = () =>
                    {
                        CollapseWheel();
                        ToolLauncher.LockScreen();
                    }
                },
                new()
                {
                    Id = "tool-theme",
                    Title = _settings.IsDarkTheme ? "Light Frost" : "Dark Glass",
                    Subtitle = "Switch theme",
                    IconData = Icons.ThemeToggle,
                    AccentColor = ColorFromHex("#FDE047"),
                    OnPrimaryClick = () => SetDarkTheme(!_settings.IsDarkTheme),
                    KeepOpenAfterClick = true
                }
            },

            _ => new List<RadialAction>
            {
                new()
                {
                    Id = "main-snip",
                    Title = "Snipping Tool",
                    Subtitle = "L: Modes • R: Snip",
                    IconData = Icons.Scissors,
                    AccentColor = ColorFromHex("#38BDF8"),
                    OnPrimaryClick = () => SwitchWheelMode(WheelMode.Snip),
                    OnSecondaryClick = () => _ = RunSnipWithAutoHideAsync(ToolLauncher.LaunchSnipRegion),
                    KeepOpenAfterClick = true
                },
                new()
                {
                    Id = "main-gemini",
                    Title = GetAiAppName(),
                    Subtitle = "L: App • R: Ask",
                    IconData = Icons.GeminiSpark,
                    AccentColor = ColorFromHex("#6366F1"),
                    AccentColorSecondary = ColorFromHex("#38BDF8"),
                    OnPrimaryClick = () =>
                    {
                        CollapseWheel();
                        ToolLauncher.LaunchAiDesktop(_settings);
                    },
                    OnSecondaryClick = () =>
                    {
                        CollapseWheel();
                        OpenGeminiAskBar();
                    }
                },
                new()
                {
                    Id = "main-clipboard",
                    Title = "Clipboard",
                    Subtitle = "Win+V • R: Plain",
                    IconData = Icons.Clipboard,
                    AccentColor = ColorFromHex("#34D399"),
                    OnPrimaryClick = () =>
                    {
                        CollapseWheel();
                        _ = ToolLauncher.OpenClipboardHistoryAsync();
                    },
                    OnSecondaryClick = () =>
                    {
                        CollapseWheel();
                        StripClipboardFormatting();
                    }
                },
                new()
                {
                    Id = "main-color",
                    Title = "Color Picker",
                    Subtitle = "Sample #HEX",
                    IconData = Icons.Eyedropper,
                    AccentColor = ColorFromHex("#F472B6"),
                    OnPrimaryClick = () =>
                    {
                        CollapseWheel();
                        OpenColorPicker();
                    }
                },
                new()
                {
                    Id = "main-emoji",
                    Title = "Emoji & GIF",
                    Subtitle = "Picker (Win + .)",
                    IconData = Icons.Emoji,
                    AccentColor = ColorFromHex("#FBBF24"),
                    OnPrimaryClick = () =>
                    {
                        CollapseWheel();
                        _ = ToolLauncher.OpenEmojiPickerAsync();
                    }
                },
                new()
                {
                    Id = "main-quicksettings",
                    Title = "Control Center",
                    Subtitle = "Quick Settings",
                    IconData = Icons.Sliders,
                    AccentColor = ColorFromHex("#818CF8"),
                    OnPrimaryClick = () =>
                    {
                        CollapseWheel();
                        _ = ToolLauncher.OpenQuickSettingsAsync();
                    }
                },
                new()
                {
                    Id = "main-note",
                    Title = "Quick Note",
                    Subtitle = "Scratchpad",
                    IconData = Icons.Note,
                    AccentColor = ColorFromHex("#FACC15"),
                    OnPrimaryClick = () =>
                    {
                        CollapseWheel();
                        ToggleQuickNote();
                    }
                },
                new()
                {
                    Id = "main-tools",
                    Title = "More Tools",
                    Subtitle = "System & Ask",
                    IconData = Icons.GridApps,
                    AccentColor = ColorFromHex("#2DD4BF"),
                    OnPrimaryClick = () => SwitchWheelMode(WheelMode.Tools),
                    KeepOpenAfterClick = true
                }
            }
        };
    }

    private string GetAiAppName() =>
        string.IsNullOrWhiteSpace(_settings.AiAppName) ? "Gemini" : _settings.AiAppName.Trim();

    private RadialAction ApplyCustomOverride(RadialAction action)
    {
        var custom = _settings.CustomSlots?.FirstOrDefault(
            s => string.Equals(s.SlotId, action.Id, StringComparison.OrdinalIgnoreCase));
        if (custom is null || string.IsNullOrWhiteSpace(custom.Command))
        {
            return action;
        }

        MediaColor accent = action.AccentColor;
        if (!string.IsNullOrWhiteSpace(custom.AccentHex))
        {
            try { accent = ColorFromHex(custom.AccentHex); } catch { }
        }

        string cmd = custom.Command;
        string? args = custom.Arguments;

        return new RadialAction
        {
            Id = action.Id,
            Title = string.IsNullOrWhiteSpace(custom.Title) ? action.Title : custom.Title.Trim(),
            Subtitle = string.IsNullOrWhiteSpace(custom.Subtitle) ? "Custom app" : custom.Subtitle.Trim(),
            IconData = action.IconData,
            AccentColor = accent,
            OnPrimaryClick = () =>
            {
                CollapseWheel();
                ToolLauncher.LaunchCustomCommand(cmd, args);
            },
            OnSecondaryClick = action.OnSecondaryClick
        };
    }

    private void BuildRadialButtons(WheelMode mode, bool animateEntrance)
    {
        RadialItemsCanvas.Children.Clear();
        var actions = GetActionsForMode(mode).Select(ApplyCustomOverride).ToList();
        int count = actions.Count;
        bool dark = _settings.IsDarkTheme;

        for (int i = 0; i < count; i++)
        {
            var action = actions[i];
            double angleDeg = -90.0 + (360.0 / count) * i;
            double angleRad = angleDeg * Math.PI / 180.0;

            double cx = RadialCenter + RadialOrbitRadius * Math.Cos(angleRad);
            double cy = RadialCenter + RadialOrbitRadius * Math.Sin(angleRad);

            var btn = CreateRadialButton(action, dark);
            Canvas.SetLeft(btn, cx - ButtonSize / 2.0);
            Canvas.SetTop(btn, cy - ButtonSize / 2.0);
            RadialItemsCanvas.Children.Add(btn);

            if (animateEntrance)
            {
                btn.Opacity = 0;
                var scale = (ScaleTransform)btn.RenderTransform;
                scale.ScaleX = 0.55;
                scale.ScaleY = 0.55;

                var delay = TimeSpan.FromMilliseconds(i * 18);
                var opAnim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(210))
                {
                    BeginTime = delay,
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                var scaleAnim = new DoubleAnimation(0.55, 1.0, TimeSpan.FromMilliseconds(260))
                {
                    BeginTime = delay,
                    EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 }
                };

                btn.BeginAnimation(OpacityProperty, opAnim);
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
            }
        }

        UpdateCenterHubIdle();
    }

    private Grid CreateRadialButton(RadialAction action, bool dark)
    {
        var scaleTransform = new ScaleTransform(1, 1);

        var container = new Grid
        {
            Width = ButtonSize,
            Height = ButtonSize,
            Cursor = System.Windows.Input.Cursors.Hand,
            RenderTransformOrigin = new MediaPoint(0.5, 0.5),
            RenderTransform = scaleTransform,
            Background = MediaBrushes.Transparent
        };

        // Soft hover accent halo
        var glow = new Ellipse
        {
            Width = ButtonSize + 10,
            Height = ButtonSize + 10,
            Margin = new Thickness(-5),
            Opacity = 0,
            IsHitTestVisible = false,
            Fill = new RadialGradientBrush
            {
                GradientStops = new GradientStopCollection
                {
                    new(MediaColor.FromArgb(120, action.AccentColor.R, action.AccentColor.G, action.AccentColor.B), 0.45),
                    new(MediaColor.FromArgb(0, action.AccentColor.R, action.AccentColor.G, action.AccentColor.B), 1.0)
                }
            }
        };
        container.Children.Add(glow);

        // Glass circle disc
        var baseBg = dark
            ? new LinearGradientBrush(
                MediaColor.FromArgb(228, 42, 46, 60),
                MediaColor.FromArgb(236, 26, 29, 40),
                new MediaPoint(0.15, 0.1),
                new MediaPoint(0.85, 0.9))
            : new LinearGradientBrush(
                MediaColor.FromArgb(245, 255, 255, 255),
                MediaColor.FromArgb(238, 232, 238, 248),
                new MediaPoint(0.15, 0.1),
                new MediaPoint(0.85, 0.9));

        var disc = new Ellipse
        {
            Width = ButtonSize,
            Height = ButtonSize,
            Fill = baseBg,
            Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 10,
                ShadowDepth = 2,
                Opacity = dark ? 0.35 : 0.16
            }
        };
        container.Children.Add(disc);

        // Subtle tinted inner sheen matching accent
        var tint = new Ellipse
        {
            Width = ButtonSize - 2,
            Height = ButtonSize - 2,
            IsHitTestVisible = false,
            Fill = new RadialGradientBrush
            {
                GradientOrigin = new MediaPoint(0.3, 0.25),
                GradientStops = new GradientStopCollection
                {
                    new(MediaColor.FromArgb(dark ? (byte)48 : (byte)32, action.AccentColor.R, action.AccentColor.G, action.AccentColor.B), 0.0),
                    new(MediaColor.FromArgb(0, action.AccentColor.R, action.AccentColor.G, action.AccentColor.B), 1.0)
                }
            }
        };
        container.Children.Add(tint);

        // Specular rim
        var defaultRimBrush = new LinearGradientBrush(
            dark ? ColorFromHex("#4DFFFFFF") : ColorFromHex("#FFFFFFFF"),
            dark ? ColorFromHex("#14FFFFFF") : ColorFromHex("#4494A3B8"),
            new MediaPoint(0.15, 0.1),
            new MediaPoint(0.85, 0.9));

        var hoverRimBrush = new SolidColorBrush(action.AccentColor);

        var rim = new Ellipse
        {
            Width = ButtonSize,
            Height = ButtonSize,
            StrokeThickness = 1.25,
            Stroke = defaultRimBrush,
            IsHitTestVisible = false
        };
        container.Children.Add(rim);

        // Vector Icon
        System.Windows.Media.Brush iconBrush = action.AccentColorSecondary is MediaColor secondary
            ? new LinearGradientBrush(action.AccentColor, secondary, new MediaPoint(0, 0), new MediaPoint(1, 1))
            : new SolidColorBrush(action.AccentColor);

        var iconPath = new WpfPath
        {
            Data = Geometry.Parse(action.IconData),
            Fill = iconBrush,
            Stretch = Stretch.Uniform,
            Width = 22,
            Height = 22,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false
        };
        container.Children.Add(iconPath);

        // Hover Interactions
        container.MouseEnter += (_, _) =>
        {
            AnimateScale(scaleTransform, 1.18, 175, bounce: true);
            AnimateOpacity(glow, 1.0, 160);
            rim.Stroke = hoverRimBrush;
            rim.StrokeThickness = 1.75;
            ShowHubHover(action.Title, action.Subtitle, action.AccentColor);
        };

        container.MouseLeave += (_, _) =>
        {
            AnimateScale(scaleTransform, 1.0, 160, bounce: false);
            AnimateOpacity(glow, 0.0, 160);
            rim.Stroke = defaultRimBrush;
            rim.StrokeThickness = 1.25;
            UpdateCenterHubIdle();
        };

        container.MouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            AnimateScale(scaleTransform, 0.94, 70, bounce: false);
        };

        container.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            action.OnPrimaryClick();
        };

        container.MouseRightButtonUp += (_, e) =>
        {
            e.Handled = true;
            if (action.OnSecondaryClick is not null)
            {
                action.OnSecondaryClick();
            }
            else
            {
                action.OnPrimaryClick();
            }
        };

        return container;
    }

    private void UpdateCenterHubIdle()
    {
        HubAccentRing.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(160)));

        if (_currentMode == WheelMode.Main)
        {
            HubPebbleLogo.Visibility = Visibility.Visible;
            HubAccentDot.Visibility = Visibility.Collapsed;
            HubTitleText.Text = "Pebble";
            HubSubtitleText.Text = "Pick a tool";
        }
        else if (_currentMode == WheelMode.Snip)
        {
            HubPebbleLogo.Visibility = Visibility.Collapsed;
            HubAccentDot.Visibility = Visibility.Visible;
            HubAccentDot.Fill = new SolidColorBrush(ColorFromHex("#38BDF8"));
            HubTitleText.Text = "← Snip";
            HubSubtitleText.Text = "Click for back";
        }
        else
        {
            HubPebbleLogo.Visibility = Visibility.Collapsed;
            HubAccentDot.Visibility = Visibility.Visible;
            HubAccentDot.Fill = new SolidColorBrush(ColorFromHex("#2DD4BF"));
            HubTitleText.Text = "← Tools";
            HubSubtitleText.Text = "Click for back";
        }
    }

    private void ShowHubHover(string title, string subtitle, MediaColor accent)
    {
        HubPebbleLogo.Visibility = Visibility.Collapsed;
        HubAccentDot.Visibility = Visibility.Visible;
        HubAccentDot.Fill = new SolidColorBrush(accent);
        HubAccentRing.Stroke = new SolidColorBrush(MediaColor.FromArgb(180, accent.R, accent.G, accent.B));
        HubAccentRing.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(140)));
        HubTitleText.Text = title;
        HubSubtitleText.Text = subtitle;
    }

    // -------------------------------------------------------------------------
    // Expand / Collapse / Mode Switch
    // -------------------------------------------------------------------------

    public void ToggleWheelFromExternal()
    {
        if (Visibility != Visibility.Visible)
        {
            Visibility = Visibility.Visible;
        }

        if (_isExpanded)
        {
            CollapseWheel();
        }
        else
        {
            ExpandWheel(WheelMode.Main);
        }
    }

    public void ToggleOrbVisibility()
    {
        if (Visibility == Visibility.Visible)
        {
            if (_isExpanded) CollapseWheel();
            Visibility = Visibility.Hidden;
        }
        else
        {
            Visibility = Visibility.Visible;
            ResetIdleFadeTimer();
        }
    }

    private void ExpandWheel(WheelMode mode)
    {
        _idleTimer.Stop();
        _isExpanded = true;
        _currentMode = mode;

        if (_hwndSource is not null)
        {
            NativeInput.EnsureTopmostNoActivate(_hwndSource.Handle);
        }

        // Smart edge nudge so the 292px wheel never clips off screen
        _restLeft = Left;
        _restTop = Top;
        NudgeInsideScreenForWheel();

        FloatingOrb.Visibility = Visibility.Collapsed;
        WheelContainer.Visibility = Visibility.Visible;

        BuildRadialButtons(mode, animateEntrance: true);

        WheelContainer.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(190))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });

        var scaleAnim = new DoubleAnimation(0.45, 1.0, TimeSpan.FromMilliseconds(240))
        {
            EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.25 }
        };
        WheelScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
        WheelScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);

        _outsideClickWatcher?.Start();
    }

    private void SwitchWheelMode(WheelMode mode)
    {
        _currentMode = mode;
        BuildRadialButtons(mode, animateEntrance: true);
    }

    private void CollapseWheel()
    {
        if (!_isExpanded) return;
        _isExpanded = false;
        _outsideClickWatcher?.Stop();

        var fadeOut = new DoubleAnimation(0, TimeSpan.FromMilliseconds(140))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        var scaleOut = new DoubleAnimation(0.55, TimeSpan.FromMilliseconds(140))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };

        fadeOut.Completed += (_, _) =>
        {
            if (_isExpanded) return;
            WheelContainer.Visibility = Visibility.Collapsed;
            RestoreFromNudge();
            FloatingOrb.Opacity = 1.0;
            FloatingOrb.Visibility = Visibility.Visible;
            AnimateScale(OrbScale, 1.0, 180, bounce: true);
            ResetIdleFadeTimer();
        };

        WheelContainer.BeginAnimation(OpacityProperty, fadeOut);
        WheelScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleOut);
        WheelScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleOut);
    }

    private void NudgeInsideScreenForWheel()
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        int centerPxX = (int)((Left + WindowSize / 2.0) * dpi.DpiScaleX);
        int centerPxY = (int)((Top + WindowSize / 2.0) * dpi.DpiScaleY);

        var screen = Forms.Screen.FromPoint(new System.Drawing.Point(centerPxX, centerPxY));
        var area = screen.WorkingArea;

        double areaLeft = area.Left / dpi.DpiScaleX;
        double areaTop = area.Top / dpi.DpiScaleY;
        double areaRight = area.Right / dpi.DpiScaleX;
        double areaBottom = area.Bottom / dpi.DpiScaleY;

        double halfWheel = 158;
        double cx = Left + WindowSize / 2.0;
        double cy = Top + WindowSize / 2.0;

        double clampedX = Math.Clamp(cx, areaLeft + halfWheel, areaRight - halfWheel);
        double clampedY = Math.Clamp(cy, areaTop + halfWheel, areaBottom - halfWheel);

        if (Math.Abs(clampedX - cx) > 1 || Math.Abs(clampedY - cy) > 1)
        {
            _isNudged = true;
            Left = clampedX - WindowSize / 2.0;
            Top = clampedY - WindowSize / 2.0;
        }
        else
        {
            _isNudged = false;
        }
    }

    private void RestoreFromNudge()
    {
        if (!_isNudged) return;
        _isNudged = false;
        Left = _restLeft;
        Top = _restTop;
    }

    // -------------------------------------------------------------------------
    // Tool Workflows (Snip Auto-Hide, Delay Countdown, Clipboard, Companion Windows)
    // -------------------------------------------------------------------------

    private async Task RunSnipWithAutoHideAsync(Action launchAction)
    {
        CollapseWheel();
        await Task.Delay(170);

        if (_settings.AutoHideForSnip)
        {
            Visibility = Visibility.Hidden;
            await Task.Delay(90);
        }

        launchAction();

        if (_settings.AutoHideForSnip)
        {
            await Task.Delay(1100);
            Visibility = Visibility.Visible;
            ResetIdleFadeTimer();
        }
    }

    private async Task RunDelayedSnipAsync(int seconds)
    {
        CollapseWheel();
        await Task.Delay(170);

        _idleTimer.Stop();
        FloatingOrb.Opacity = 1.0;
        OrbLogoImage.Opacity = 0.35;
        OrbCountdownText.Visibility = Visibility.Visible;

        for (int i = seconds; i >= 1; i--)
        {
            OrbCountdownText.Text = i.ToString();
            AnimateScale(OrbScale, 1.15, 160, bounce: true);
            await Task.Delay(200);
            AnimateScale(OrbScale, 1.0, 220, bounce: false);
            await Task.Delay(800);
        }

        OrbCountdownText.Visibility = Visibility.Collapsed;
        OrbLogoImage.Opacity = 1.0;

        Visibility = Visibility.Hidden;
        await Task.Delay(110);
        ToolLauncher.LaunchSnipRegion();

        await Task.Delay(1100);
        Visibility = Visibility.Visible;
        ResetIdleFadeTimer();
    }

    private void StripClipboardFormatting()
    {
        try
        {
            if (System.Windows.Clipboard.ContainsText())
            {
                string plain = System.Windows.Clipboard.GetText();
                System.Windows.Clipboard.SetText(plain);
                ShowToast("Converted clipboard to plain text", ColorFromHex("#34D399"));
            }
            else
            {
                ShowToast("No text on clipboard", ColorFromHex("#94A3B8"));
            }
        }
        catch
        {
            ShowToast("Clipboard busy — try again", ColorFromHex("#F87171"));
        }
    }

    private void OpenColorPicker()
    {
        var picker = new ColorPickerWindow(hex =>
        {
            if (!string.IsNullOrWhiteSpace(hex))
            {
                ShowToast($"Copied {hex}", ColorFromHex(hex));
            }
        });
        picker.Show();
    }

    private void ToggleQuickNote()
    {
        if (_quickNoteWindow is { IsVisible: true })
        {
            _quickNoteWindow.Hide();
            return;
        }

        if (_quickNoteWindow is null)
        {
            _quickNoteWindow = new QuickNoteWindow(_settings.IsDarkTheme);
            _quickNoteWindow.Closed += (_, _) => _quickNoteWindow = null;
        }

        PositionCompanionWindow(_quickNoteWindow, _quickNoteWindow.Width, _quickNoteWindow.Height);
        _quickNoteWindow.ApplyTheme(_settings.IsDarkTheme);
        _quickNoteWindow.Show();
        _quickNoteWindow.Activate();
    }

    private void OpenGeminiAskBar()
    {
        if (_geminiAskWindow is null)
        {
            _geminiAskWindow = new GeminiAskWindow(_settings, msg => ShowToast(msg, ColorFromHex("#6366F1")));
            _geminiAskWindow.Closed += (_, _) => _geminiAskWindow = null;
        }

        PositionCompanionWindow(_geminiAskWindow, _geminiAskWindow.Width, _geminiAskWindow.Height);
        _geminiAskWindow.ApplySettings(_settings);
        _geminiAskWindow.RefreshClipboardBadge();
        _geminiAskWindow.Show();
        _geminiAskWindow.Activate();
        _geminiAskWindow.FocusInput();
    }

    private void PositionCompanionWindow(Window companion, double width, double height)
    {
        double orbCenterX = _restLeft + WindowSize / 2.0;
        double orbCenterY = _restTop + WindowSize / 2.0;
        var workArea = SystemParameters.WorkArea;

        // Place to the left of the orb if orb is on the right half of screen, otherwise to the right
        double targetLeft = orbCenterX > (workArea.Left + workArea.Width / 2.0)
            ? orbCenterX - width - 48
            : orbCenterX + 48;
        double targetTop = orbCenterY - height / 2.0;

        companion.Left = Math.Clamp(targetLeft, workArea.Left + 16, workArea.Right - width - 16);
        companion.Top = Math.Clamp(targetTop, workArea.Top + 16, workArea.Bottom - height - 16);
    }

    // -------------------------------------------------------------------------
    // Floating Orb Dragging & Clicks
    // -------------------------------------------------------------------------

    private void FloatingOrb_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        _isDragging = true;
        _dragMoved = false;
        NativeInput.GetCursorPos(out _dragStartCursor);
        _dragStartLeft = Left;
        _dragStartTop = Top;
        FloatingOrb.CaptureMouse();
        AnimateScale(OrbScale, 0.94, 80, bounce: false);
    }

    private void FloatingOrb_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_isDragging) return;

        NativeInput.GetCursorPos(out var current);
        int dxPx = current.X - _dragStartCursor.X;
        int dyPx = current.Y - _dragStartCursor.Y;

        if (!_dragMoved && Math.Sqrt(dxPx * dxPx + dyPx * dyPx) >= 5)
        {
            _dragMoved = true;
        }

        if (_dragMoved)
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            Left = _dragStartLeft + dxPx / dpi.DpiScaleX;
            Top = _dragStartTop + dyPx / dpi.DpiScaleY;
            ClampOrbToVirtualScreen();
        }
    }

    private void FloatingOrb_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging) return;
        e.Handled = true;
        _isDragging = false;
        FloatingOrb.ReleaseMouseCapture();
        AnimateScale(OrbScale, 1.0, 140, bounce: true);

        if (_dragMoved)
        {
            _restLeft = Left;
            _restTop = Top;
            SaveCurrentOrbCenter();
        }
        else
        {
            ExpandWheel(WheelMode.Main);
        }
    }

    private void FloatingOrb_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        // Quick right-click on collapsed orb jumps straight to Snipping Tool sub-wheel!
        ExpandWheel(WheelMode.Snip);
    }

    private void FloatingOrb_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        _idleTimer.Stop();
        AnimateOpacity(FloatingOrb, 1.0, 160);
        AnimateOpacity(OrbHoverGlow, 1.0, 200);
        AnimateScale(OrbScale, 1.11, 180, bounce: true);
    }

    private void FloatingOrb_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_isDragging) return;
        AnimateOpacity(OrbHoverGlow, 0.0, 220);
        AnimateScale(OrbScale, 1.0, 160, bounce: false);
        ResetIdleFadeTimer();
    }

    // -------------------------------------------------------------------------
    // Center Hub Clicks
    // -------------------------------------------------------------------------

    private void CenterHub_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (_currentMode != WheelMode.Main)
        {
            SwitchWheelMode(WheelMode.Main);
        }
        else
        {
            CollapseWheel();
        }
    }

    private void CenterHub_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        CollapseWheel();
    }

    private void CenterHub_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        AnimateScale(HubScale, 1.05, 140, bounce: false);
    }

    private void CenterHub_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        AnimateScale(HubScale, 1.0, 140, bounce: false);
    }

    // -------------------------------------------------------------------------
    // Toast HUD & Animation Helpers
    // -------------------------------------------------------------------------

    public void ShowToast(string message, MediaColor? dotColor = null)
    {
        ToastText.Text = message;
        ToastDot.Fill = new SolidColorBrush(dotColor ?? ColorFromHex("#38BDF8"));
        ToastPill.Visibility = Visibility.Visible;
        AnimateOpacity(ToastPill, 1.0, 170);

        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void HideToast()
    {
        var anim = new DoubleAnimation(0, TimeSpan.FromMilliseconds(220));
        anim.Completed += (_, _) =>
        {
            if (ToastPill.Opacity < 0.05)
            {
                ToastPill.Visibility = Visibility.Collapsed;
            }
        };
        ToastPill.BeginAnimation(OpacityProperty, anim);
    }

    private void ResetIdleFadeTimer()
    {
        _idleTimer.Stop();
        if (_settings.IdleFadeEnabled && !_isExpanded)
        {
            _idleTimer.Start();
        }
    }

    private static void AnimateOpacity(UIElement target, double to, int durationMs)
    {
        target.BeginAnimation(OpacityProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(durationMs))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });
    }

    private static void AnimateScale(ScaleTransform transform, double to, int durationMs, bool bounce)
    {
        IEasingFunction easing = bounce
            ? new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 }
            : new CubicEase { EasingMode = EasingMode.EaseOut };

        var anim = new DoubleAnimation(to, TimeSpan.FromMilliseconds(durationMs)) { EasingFunction = easing };
        transform.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
        transform.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
    }

    private static MediaColor ColorFromHex(string hex) =>
        (MediaColor)System.Windows.Media.ColorConverter.ConvertFromString(hex);

    public void CleanupAndClose()
    {
        _outsideClickWatcher?.Dispose();
        if (_hwndSource is not null)
        {
            NativeInput.UnregisterHotKey(_hwndSource.Handle, HotkeyId);
            _hwndSource.RemoveHook(WndProc);
        }
        _quickNoteWindow?.Close();
        _geminiAskWindow?.Close();
        Close();
    }
}
