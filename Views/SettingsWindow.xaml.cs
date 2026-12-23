using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Pebble.Models;
using Pebble.Services;
using Forms = System.Windows.Forms;
using MediaBrushes = System.Windows.Media.Brushes;
using MediaColor = System.Windows.Media.Color;
using MediaPoint = System.Windows.Point;
using Win32 = Microsoft.Win32;
using WpfPath = System.Windows.Shapes.Path;

namespace Pebble.Views;

public partial class SettingsWindow : Window
{
    private sealed record BuiltinOption(string Id, string Label, string DefaultTitle, string DefaultSubtitle, string IconKey, string AccentHex, string? SecondaryHex = null)
    {
        public override string ToString() => Label;
    }

    private sealed record ActionTypeOption(string Key, string Label)
    {
        public override string ToString() => Label;
    }

    private static readonly List<ActionTypeOption> ActionTypes = new()
    {
        new("builtin", "Built-in Pebble Tool"),
        new("app", "Application / Program (.exe)"),
        new("url", "Website / URL"),
        new("folder", "Folder in Explorer"),
        new("shortcut", "Keyboard Shortcut")
    };

    private static readonly List<BuiltinOption> BuiltinOptions = new()
    {
        new("snip-menu", "Snipping Tool (Sub-Wheel)", "Snipping Tool", "L: Modes • R: Snip", "scissors", "#38BDF8"),
        new("snip-region", "Snip: Region Capture", "Region Snip", "Select area", "crop", "#38BDF8"),
        new("snip-record", "Snip: Screen Record", "Screen Record", "Video capture", "record", "#FB7185"),
        new("snip-delay", "Snip: 3s Delay Capture", "3s Delay Snip", "Timed capture", "timer", "#FBBF24"),
        new("snip-app", "Snip: Full Snipping Tool App", "Snipping App", "OCR & Editor", "window", "#A78BFA"),
        new("ai-app", "AI Assistant (Gemini / Custom)", "Gemini", "L: App • R: Ask", "gemini", "#6366F1", "#38BDF8"),
        new("ai-ask", "AI Quick Ask Bar", "Quick Ask", "Spotlight prompt", "search", "#6366F1"),
        new("clipboard", "Clipboard History (Win+V)", "Clipboard", "Win+V • R: Plain", "clipboard", "#34D399"),
        new("clipboard-plain", "Clipboard: Strip Formatting", "Plain Paste", "Strip rich text", "clipboard", "#34D399"),
        new("color-picker", "Color Picker Eyedropper", "Color Picker", "Sample #HEX", "eyedropper", "#F472B6"),
        new("emoji", "Emoji & GIF Picker (Win+.)", "Emoji & GIF", "Picker (Win + .)", "emoji", "#FBBF24"),
        new("quick-settings", "Control Center (Win+A)", "Control Center", "Quick Settings", "sliders", "#818CF8"),
        new("quick-note", "Quick Note Scratchpad", "Quick Note", "Scratchpad", "note", "#FACC15"),
        new("tools-menu", "More Tools (Sub-Wheel)", "More Tools", "System & Settings", "grid", "#2DD4BF"),
        new("voice-typing", "Voice Typing (Win+H)", "Voice Typing", "Dictate (Win+H)", "mic", "#22D3EE"),
        new("task-manager", "Task Manager", "Task Manager", "System monitor", "activity", "#4ADE80"),
        new("terminal", "Terminal", "Terminal", "Command shell", "terminal", "#94A3B8"),
        new("calculator", "Calculator", "Calculator", "Quick math", "calculator", "#FB923C"),
        new("mute", "Toggle Audio Mute", "Mute Audio", "Toggle sound", "mute", "#F472B6"),
        new("lock", "Lock PC", "Lock PC", "Secure screen", "lock", "#F87171"),
        new("theme-toggle", "Switch Dark / Light Theme", "Theme", "Dark ↔ Light", "theme", "#FDE047"),
        new("open-settings", "Open Pebble Settings", "Customize", "Pebble Settings", "settings", "#38BDF8")
    };

    private static readonly string[] SwatchColors =
    {
        "#38BDF8", "#6366F1", "#A78BFA", "#34D399", "#2DD4BF",
        "#F472B6", "#FB7185", "#FB923C", "#FBBF24", "#94A3B8"
    };

    private static readonly string[] ClockLabels =
    {
        "12:00", "1:30", "3:00", "4:30", "6:00", "7:30", "9:00", "10:30"
    };

    private readonly Action<WidgetSettings> _onSaved;
    private readonly WidgetSettings _draft;
    private int _selectedSlotIndex;
    private bool _isLoadingSlotUi;

    public SettingsWindow(WidgetSettings currentSettings, Action<WidgetSettings> onSaved)
    {
        _onSaved = onSaved;
        _draft = CloneSettings(currentSettings);
        InitializeComponent();

        PopulateStaticDropdowns();
        BuildColorSwatches();
        BuildIconPicker();
        LoadDraftIntoControls();
        SelectTab(0);
        ApplyTheme(_draft.IsDarkTheme);
    }

    private static WidgetSettings CloneSettings(WidgetSettings src)
    {
        src.EnsureDefaultSlots();
        return new WidgetSettings
        {
            OrbCenterX = src.OrbCenterX,
            OrbCenterY = src.OrbCenterY,
            IsDarkTheme = src.IsDarkTheme,
            IdleFadeEnabled = src.IdleFadeEnabled,
            AutoHideForSnip = src.AutoHideForSnip,
            StartWithWindows = src.StartWithWindows,
            GeminiAutoSubmit = src.GeminiAutoSubmit,
            ShowFloatingPebble = src.ShowFloatingPebble,
            FloatingPebbleSize = src.FloatingPebbleSize,
            OpeningAnimation = src.OpeningAnimation,
            MiddleMouseHoldEnabled = src.MiddleMouseHoldEnabled,
            MiddleMouseHoldDelayMs = src.MiddleMouseHoldDelayMs,
            MiddleMouseReleaseToRun = src.MiddleMouseReleaseToRun,
            HotkeyModifiers = src.HotkeyModifiers,
            HotkeyKey = src.HotkeyKey,
            AiAppName = src.AiAppName,
            AiAppPath = src.AiAppPath,
            AiWebUrl = src.AiWebUrl,
            TerminalCommand = src.TerminalCommand,
            CalculatorCommand = src.CalculatorCommand,
            MainWheelSlots = src.MainWheelSlots.Select(s => s.Clone()).ToList(),
            CustomSlots = new List<CustomSlotOverride>()
        };
    }

    private void PopulateStaticDropdowns()
    {
        ActionTypeCombo.ItemsSource = ActionTypes;
        ActionTypeCombo.DisplayMemberPath = "Label";
        ActionTypeCombo.SelectedValuePath = "Key";

        BuiltinTargetCombo.ItemsSource = BuiltinOptions;
        BuiltinTargetCombo.DisplayMemberPath = "Label";
        BuiltinTargetCombo.SelectedValuePath = "Id";

        HotkeyModCombo.ItemsSource = new[] { "Alt+Shift", "Ctrl+Alt", "Ctrl+Shift", "Ctrl+Alt+Shift", "Alt" };
        HotkeyKeyCombo.ItemsSource = new[]
        {
            "Space", "P", "O", "Q", "G", "W", "Tab", "F1", "F2", "F3", "F4", "F8", "F9", "F10"
        };

        AnimationCombo.ItemsSource = new[] { "Cascade", "AllAtOnce", "Instant" };
    }

    private void LoadDraftIntoControls()
    {
        MiddleMouseEnabledCheck.IsChecked = _draft.MiddleMouseHoldEnabled;
        MiddleMouseReleaseRunCheck.IsChecked = _draft.MiddleMouseReleaseToRun;
        HoldDelaySlider.Value = Math.Clamp(_draft.MiddleMouseHoldDelayMs, 150, 800);
        HoldDelayValueText.Text = $"{(int)HoldDelaySlider.Value} ms";

        HotkeyModCombo.SelectedItem = string.IsNullOrWhiteSpace(_draft.HotkeyModifiers) ? "Alt+Shift" : _draft.HotkeyModifiers;
        if (HotkeyModCombo.SelectedItem is null) HotkeyModCombo.SelectedIndex = 0;

        HotkeyKeyCombo.SelectedItem = string.IsNullOrWhiteSpace(_draft.HotkeyKey) ? "Space" : _draft.HotkeyKey;
        if (HotkeyKeyCombo.SelectedItem is null) HotkeyKeyCombo.SelectedIndex = 0;

        AiNameBox.Text = _draft.AiAppName;
        AiAppPathBox.Text = _draft.AiAppPath;
        AiWebUrlBox.Text = _draft.AiWebUrl;

        DarkThemeCheck.IsChecked = _draft.IsDarkTheme;
        ShowFloatingCheck.IsChecked = _draft.ShowFloatingPebble;
        OrbSizeSlider.Value = Math.Clamp(_draft.FloatingPebbleSize, 48, 84);
        OrbSizeValueText.Text = $"{(int)OrbSizeSlider.Value} px";
        AnimationCombo.SelectedItem = string.IsNullOrWhiteSpace(_draft.OpeningAnimation) ? "Cascade" : _draft.OpeningAnimation;
        if (AnimationCombo.SelectedItem is null) AnimationCombo.SelectedIndex = 0;
        IdleFadeCheck.IsChecked = _draft.IdleFadeEnabled;
        AutoHideSnipCheck.IsChecked = _draft.AutoHideForSnip;
        StartupCheck.IsChecked = _draft.StartWithWindows;

        SelectSlot(0);
    }

    // -------------------------------------------------------------------------
    // Theme & Tabs
    // -------------------------------------------------------------------------

    private void ApplyTheme(bool dark)
    {
        ShellBorder.Background = new LinearGradientBrush(
            dark ? FromHex("#F61A1D27") : FromHex("#F8F6F8FC"),
            dark ? FromHex("#FA11131B") : FromHex("#F5E8EEF7"),
            new MediaPoint(0.1, 0),
            new MediaPoint(0.9, 1));

        ShellBorder.BorderBrush = new LinearGradientBrush(
            dark ? FromHex("#5AFFFFFF") : FromHex("#FFFFFFFF"),
            dark ? FromHex("#1AFFFFFF") : FromHex("#5594A3B8"),
            new MediaPoint(0.1, 0),
            new MediaPoint(0.9, 1));

        var fg = new SolidColorBrush(dark ? FromHex("#F8FAFC") : FromHex("#0F172A"));
        Foreground = fg;
        HeaderTitle.Foreground = fg;
        FooterStatusText.Foreground = fg;

        var cardBg = new SolidColorBrush(dark ? FromHex("#881F2330") : FromHex("#B8FFFFFF"));
        var cardBorder = new SolidColorBrush(dark ? FromHex("#26FFFFFF") : FromHex("#3094A3B8"));

        foreach (var card in new[] { PreviewCard, EditorCard, MiddleMouseCard, HotkeyCard, AiCard, LookCard, SystemCard, IconPickerBox })
        {
            card.Background = cardBg;
            card.BorderBrush = cardBorder;
        }

        TabStripBorder.Background = new SolidColorBrush(dark ? FromHex("#660E1017") : FromHex("#3094A3B8"));

        PreviewRing.Fill = new RadialGradientBrush
        {
            GradientStops = new GradientStopCollection
            {
                new(dark ? FromHex("#E8252936") : FromHex("#F2FAFBFD"), 0.0),
                new(dark ? FromHex("#F0151721") : FromHex("#EAE5EBF5"), 1.0)
            }
        };
        PreviewRing.Stroke = new SolidColorBrush(dark ? FromHex("#55FFFFFF") : FromHex("#7794A3B8"));
        PreviewOrbit.Stroke = new SolidColorBrush(dark ? FromHex("#20FFFFFF") : FromHex("#261E293B"));
        PreviewHub.Background = new SolidColorBrush(dark ? FromHex("#F2171A24") : FromHex("#F5FFFFFF"));
        PreviewHub.BorderBrush = new SolidColorBrush(dark ? FromHex("#44FFFFFF") : FromHex("#5594A3B8"));

        // Update input boxes contrast for light/dark
        var inputBg = new SolidColorBrush(dark ? FromHex("#1EFFFFFF") : FromHex("#E6E2E8F0"));
        var inputBorder = new SolidColorBrush(dark ? FromHex("#33FFFFFF") : FromHex("#4464748B"));
        foreach (var tb in new[] { TargetBox, ArgsBox, TitleBox, SubtitleBox, HexBox, AiNameBox, AiWebUrlBox, AiAppPathBox })
        {
            tb.Background = inputBg;
            tb.BorderBrush = inputBorder;
            tb.Foreground = fg;
        }

        foreach (var cmb in new[] { ActionTypeCombo, BuiltinTargetCombo, HotkeyModCombo, HotkeyKeyCombo, AnimationCombo })
        {
            cmb.Background = inputBg;
            cmb.BorderBrush = inputBorder;
            cmb.Foreground = fg;
        }

        foreach (var cb in new[] { MiddleMouseEnabledCheck, MiddleMouseReleaseRunCheck, DarkThemeCheck, ShowFloatingCheck, IdleFadeCheck, AutoHideSnipCheck, StartupCheck })
        {
            cb.Foreground = fg;
        }

        RenderPreviewWheel();
    }

    private void SelectTab(int index)
    {
        WheelTabPanel.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
        GesturesTabPanel.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
        AppearanceTabPanel.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;

        var activeBg = new SolidColorBrush(FromHex("#3D38BDF8"));
        var inactiveBg = MediaBrushes.Transparent;

        TabWheelBtn.Background = index == 0 ? activeBg : inactiveBg;
        TabGesturesBtn.Background = index == 1 ? activeBg : inactiveBg;
        TabAppearanceBtn.Background = index == 2 ? activeBg : inactiveBg;
    }

    private void TabWheelBtn_Click(object sender, RoutedEventArgs e) => SelectTab(0);
    private void TabGesturesBtn_Click(object sender, RoutedEventArgs e) => SelectTab(1);
    private void TabAppearanceBtn_Click(object sender, RoutedEventArgs e) => SelectTab(2);

    // -------------------------------------------------------------------------
    // Visual Wheel Preview & Slot Editor
    // -------------------------------------------------------------------------

    private void RenderPreviewWheel()
    {
        PreviewWheelCanvas.Children.Clear();
        int count = _draft.MainWheelSlots.Count;
        bool dark = _draft.IsDarkTheme;

        const double center = 132;
        const double orbit = 89;
        const double size = 46;

        for (int i = 0; i < count; i++)
        {
            int idx = i;
            var slot = _draft.MainWheelSlots[i];
            double angleRad = (-90.0 + (360.0 / count) * i) * Math.PI / 180.0;
            double cx = center + orbit * Math.Cos(angleRad);
            double cy = center + orbit * Math.Sin(angleRad);

            MediaColor accent = SafeColor(slot.AccentHex, "#38BDF8");
            bool selected = i == _selectedSlotIndex;

            var btn = new Grid
            {
                Width = size,
                Height = size,
                Cursor = System.Windows.Input.Cursors.Hand,
                ToolTip = $"{slot.Title} ({ClockLabelFor(i, count)})"
            };

            var disc = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = new SolidColorBrush(dark ? FromHex("#EE212533") : FromHex("#F5FFFFFF")),
                Stroke = selected
                    ? new SolidColorBrush(accent)
                    : new SolidColorBrush(dark ? FromHex("#44FFFFFF") : FromHex("#4494A3B8")),
                StrokeThickness = selected ? 2.6 : 1.1
            };
            btn.Children.Add(disc);

            if (selected)
            {
                btn.Children.Add(new Ellipse
                {
                    Width = size + 6,
                    Height = size + 6,
                    Margin = new Thickness(-3),
                    Stroke = new SolidColorBrush(MediaColor.FromArgb(130, accent.R, accent.G, accent.B)),
                    StrokeThickness = 2,
                    IsHitTestVisible = false
                });
            }

            var path = new WpfPath
            {
                Data = Geometry.Parse(Icons.Resolve(slot.IconKey)),
                Fill = new SolidColorBrush(accent),
                Stretch = Stretch.Uniform,
                Width = 19,
                Height = 19,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            btn.Children.Add(path);

            btn.MouseLeftButtonUp += (_, _) => SelectSlot(idx);

            Canvas.SetLeft(btn, cx - size / 2.0);
            Canvas.SetTop(btn, cy - size / 2.0);
            PreviewWheelCanvas.Children.Add(btn);
        }

        if (_selectedSlotIndex >= 0 && _selectedSlotIndex < count)
        {
            PreviewHubSlotText.Text = _draft.MainWheelSlots[_selectedSlotIndex].Title;
        }
    }

    private void SelectSlot(int index)
    {
        if (_draft.MainWheelSlots.Count == 0) return;
        _selectedSlotIndex = Math.Clamp(index, 0, _draft.MainWheelSlots.Count - 1);
        var slot = _draft.MainWheelSlots[_selectedSlotIndex];

        _isLoadingSlotUi = true;
        SlotHeaderText.Text = $"Slot {_selectedSlotIndex + 1} — {ClockLabelFor(_selectedSlotIndex, _draft.MainWheelSlots.Count)}";

        string type = string.IsNullOrWhiteSpace(slot.ActionType) ? "builtin" : slot.ActionType.ToLowerInvariant();
        ActionTypeCombo.SelectedValue = ActionTypes.Any(t => t.Key == type) ? type : "builtin";

        if (type == "builtin")
        {
            BuiltinTargetCombo.SelectedValue = BuiltinOptions.Any(b => b.Id == slot.Target) ? slot.Target : "snip-menu";
        }
        else
        {
            TargetBox.Text = slot.Target ?? string.Empty;
            ArgsBox.Text = slot.Arguments ?? string.Empty;
        }

        TitleBox.Text = slot.Title ?? string.Empty;
        SubtitleBox.Text = slot.Subtitle ?? string.Empty;
        HexBox.Text = string.IsNullOrWhiteSpace(slot.AccentHex) ? "#38BDF8" : slot.AccentHex;

        UpdateTargetFieldVisibility(type);
        HighlightSelectedIcon(slot.IconKey);
        _isLoadingSlotUi = false;

        RenderPreviewWheel();
    }

    private void UpdateTargetFieldVisibility(string actionType)
    {
        bool isBuiltin = actionType == "builtin";
        BuiltinPanel.Visibility = isBuiltin ? Visibility.Visible : Visibility.Collapsed;
        CustomTargetPanel.Visibility = isBuiltin ? Visibility.Collapsed : Visibility.Visible;

        ArgsPanel.Visibility = actionType == "app" ? Visibility.Visible : Visibility.Collapsed;
        ShortcutChipsPanel.Visibility = actionType == "shortcut" ? Visibility.Visible : Visibility.Collapsed;
        BrowseTargetBtn.Visibility = actionType is "app" or "folder" ? Visibility.Visible : Visibility.Collapsed;

        TargetLabel.Text = actionType switch
        {
            "app" => "Application Path or Command (e.g. code, spotify.exe, C:\\...)",
            "url" => "Website URL (e.g. https://youtube.com)",
            "folder" => "Folder Path (e.g. C:\\Users\\...\\Downloads)",
            "shortcut" => "Keyboard Shortcut (e.g. Ctrl+Shift+T, Win+D, Win+E)",
            _ => "Target"
        };
    }

    private void ActionTypeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingSlotUi || ActionTypeCombo.SelectedValue is not string type) return;
        var slot = _draft.MainWheelSlots[_selectedSlotIndex];
        slot.ActionType = type;

        if (type == "builtin")
        {
            var defaultOpt = BuiltinOptions.FirstOrDefault(b => b.Id == slot.Target) ?? BuiltinOptions[0];
            slot.Target = defaultOpt.Id;
            _isLoadingSlotUi = true;
            BuiltinTargetCombo.SelectedValue = defaultOpt.Id;
            _isLoadingSlotUi = false;
        }
        else
        {
            if (BuiltinOptions.Any(b => b.Id == slot.Target))
            {
                slot.Target = type switch
                {
                    "url" => "https://",
                    "shortcut" => "Win+D",
                    _ => string.Empty
                };
                _isLoadingSlotUi = true;
                TargetBox.Text = slot.Target;
                _isLoadingSlotUi = false;
            }
            if (type == "url" && string.IsNullOrWhiteSpace(slot.IconKey)) slot.IconKey = "globe";
            if (type == "folder") slot.IconKey = "folder";
            if (type == "shortcut") slot.IconKey = "keyboard";
        }

        UpdateTargetFieldVisibility(type);
        HighlightSelectedIcon(slot.IconKey);
        RenderPreviewWheel();
    }

    private void BuiltinTargetCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingSlotUi || BuiltinTargetCombo.SelectedItem is not BuiltinOption opt) return;
        var slot = _draft.MainWheelSlots[_selectedSlotIndex];
        slot.ActionType = "builtin";
        slot.Target = opt.Id;
        slot.Title = opt.Id == "ai-app" && !string.IsNullOrWhiteSpace(AiNameBox.Text) ? AiNameBox.Text.Trim() : opt.DefaultTitle;
        slot.Subtitle = opt.DefaultSubtitle;
        slot.IconKey = opt.IconKey;
        slot.AccentHex = opt.AccentHex;
        slot.AccentSecondaryHex = opt.SecondaryHex;

        _isLoadingSlotUi = true;
        TitleBox.Text = slot.Title;
        SubtitleBox.Text = slot.Subtitle;
        HexBox.Text = slot.AccentHex;
        _isLoadingSlotUi = false;

        HighlightSelectedIcon(slot.IconKey);
        RenderPreviewWheel();
    }

    private void SlotField_Changed(object sender, TextChangedEventArgs e)
    {
        if (_isLoadingSlotUi) return;
        var slot = _draft.MainWheelSlots[_selectedSlotIndex];
        slot.Title = TitleBox.Text;
        slot.Subtitle = SubtitleBox.Text;
        if (slot.ActionType != "builtin")
        {
            slot.Target = TargetBox.Text;
            slot.Arguments = ArgsBox.Text;
        }
        RenderPreviewWheel();
    }

    private void HexBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isLoadingSlotUi) return;
        string raw = HexBox.Text.Trim();
        if (raw.StartsWith('#') && (raw.Length == 7 || raw.Length == 9))
        {
            try
            {
                _ = FromHex(raw);
                _draft.MainWheelSlots[_selectedSlotIndex].AccentHex = raw;
                _draft.MainWheelSlots[_selectedSlotIndex].AccentSecondaryHex = null;
                RenderPreviewWheel();
            }
            catch { }
        }
    }

    private void BuildColorSwatches()
    {
        ColorSwatchesPanel.Children.Clear();
        foreach (string hex in SwatchColors)
        {
            string colorHex = hex;
            var dot = new Ellipse
            {
                Width = 22,
                Height = 22,
                Fill = new SolidColorBrush(FromHex(colorHex)),
                Stroke = new SolidColorBrush(FromHex("#66FFFFFF")),
                StrokeThickness = 1,
                Margin = new Thickness(0, 2, 6, 2),
                Cursor = System.Windows.Input.Cursors.Hand,
                ToolTip = colorHex
            };
            dot.MouseLeftButtonUp += (_, _) =>
            {
                _draft.MainWheelSlots[_selectedSlotIndex].AccentHex = colorHex;
                _draft.MainWheelSlots[_selectedSlotIndex].AccentSecondaryHex = null;
                _isLoadingSlotUi = true;
                HexBox.Text = colorHex;
                _isLoadingSlotUi = false;
                RenderPreviewWheel();
            };
            ColorSwatchesPanel.Children.Add(dot);
        }
    }

    private void BuildIconPicker()
    {
        IconsWrapPanel.Children.Clear();
        foreach (var item in Icons.Catalog)
        {
            string key = item.Key;
            var border = new Border
            {
                Width = 34,
                Height = 34,
                CornerRadius = new CornerRadius(9),
                Margin = new Thickness(3),
                BorderThickness = new Thickness(1.2),
                BorderBrush = MediaBrushes.Transparent,
                Background = new SolidColorBrush(FromHex("#1AFFFFFF")),
                Cursor = System.Windows.Input.Cursors.Hand,
                Tag = key,
                ToolTip = item.Label
            };

            border.Child = new WpfPath
            {
                Data = Geometry.Parse(item.Data),
                Fill = new SolidColorBrush(FromHex("#CBD5E1")),
                Stretch = Stretch.Uniform,
                Width = 17,
                Height = 17,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };

            border.MouseLeftButtonUp += (_, _) =>
            {
                _draft.MainWheelSlots[_selectedSlotIndex].IconKey = key;
                HighlightSelectedIcon(key);
                RenderPreviewWheel();
            };

            IconsWrapPanel.Children.Add(border);
        }
    }

    private void HighlightSelectedIcon(string? selectedKey)
    {
        foreach (UIElement el in IconsWrapPanel.Children)
        {
            if (el is Border b && b.Tag is string key)
            {
                bool active = string.Equals(key, selectedKey, StringComparison.OrdinalIgnoreCase);
                b.BorderBrush = active ? new SolidColorBrush(FromHex("#38BDF8")) : MediaBrushes.Transparent;
                b.Background = active ? new SolidColorBrush(FromHex("#3838BDF8")) : new SolidColorBrush(FromHex("#1AFFFFFF"));
            }
        }
    }

    // -------------------------------------------------------------------------
    // Reorder / Presets / File Pickers / Import-Export
    // -------------------------------------------------------------------------

    private void MoveSlotLeftBtn_Click(object sender, RoutedEventArgs e)
    {
        int n = _draft.MainWheelSlots.Count;
        if (n < 2) return;
        int prev = (_selectedSlotIndex - 1 + n) % n;
        (_draft.MainWheelSlots[_selectedSlotIndex], _draft.MainWheelSlots[prev]) =
            (_draft.MainWheelSlots[prev], _draft.MainWheelSlots[_selectedSlotIndex]);
        SelectSlot(prev);
    }

    private void MoveSlotRightBtn_Click(object sender, RoutedEventArgs e)
    {
        int n = _draft.MainWheelSlots.Count;
        if (n < 2) return;
        int next = (_selectedSlotIndex + 1) % n;
        (_draft.MainWheelSlots[_selectedSlotIndex], _draft.MainWheelSlots[next]) =
            (_draft.MainWheelSlots[next], _draft.MainWheelSlots[_selectedSlotIndex]);
        SelectSlot(next);
    }

    private void ResetSlotBtn_Click(object sender, RoutedEventArgs e)
    {
        var defaults = WidgetSettings.CreateDefaultMainSlots(_draft.AiAppName);
        if (_selectedSlotIndex < defaults.Count)
        {
            _draft.MainWheelSlots[_selectedSlotIndex] = defaults[_selectedSlotIndex];
            SelectSlot(_selectedSlotIndex);
        }
    }

    private void PresetDefault_Click(object sender, RoutedEventArgs e)
    {
        _draft.MainWheelSlots = WidgetSettings.CreateDefaultMainSlots(_draft.AiAppName);
        SelectSlot(0);
        FooterStatusText.Text = "Applied Pebble Default preset (click Save & Apply to keep)";
    }

    private void PresetDev_Click(object sender, RoutedEventArgs e)
    {
        _draft.MainWheelSlots = WidgetSettings.CreateDeveloperPreset();
        SelectSlot(0);
        FooterStatusText.Text = "Applied Developer preset (click Save & Apply to keep)";
    }

    private void PresetCreator_Click(object sender, RoutedEventArgs e)
    {
        _draft.MainWheelSlots = WidgetSettings.CreateCreatorPreset();
        SelectSlot(0);
        FooterStatusText.Text = "Applied Creator preset (click Save & Apply to keep)";
    }

    private void BrowseTargetBtn_Click(object sender, RoutedEventArgs e)
    {
        string type = _draft.MainWheelSlots[_selectedSlotIndex].ActionType;
        if (type == "folder")
        {
            using var dlg = new Forms.FolderBrowserDialog { Description = "Choose a folder to open from Pebble" };
            if (dlg.ShowDialog() == Forms.DialogResult.OK)
            {
                TargetBox.Text = dlg.SelectedPath;
                if (string.IsNullOrWhiteSpace(TitleBox.Text))
                {
                    TitleBox.Text = System.IO.Path.GetFileName(dlg.SelectedPath.TrimEnd('\\'));
                }
            }
        }
        else
        {
            var dlg = new Win32.OpenFileDialog
            {
                Title = "Choose an application or shortcut",
                Filter = "Programs & Shortcuts (*.exe;*.lnk;*.cmd;*.bat)|*.exe;*.lnk;*.cmd;*.bat|All files (*.*)|*.*"
            };
            if (dlg.ShowDialog(this) == true)
            {
                TargetBox.Text = dlg.FileName;
                if (string.IsNullOrWhiteSpace(TitleBox.Text) || TitleBox.Text == "Action")
                {
                    TitleBox.Text = System.IO.Path.GetFileNameWithoutExtension(dlg.FileName);
                }
            }
        }
    }

    private void BrowseAiPathBtn_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Win32.OpenFileDialog
        {
            Title = "Choose AI Desktop Application (.exe)",
            Filter = "Executables (*.exe)|*.exe|All files (*.*)|*.*"
        };
        if (dlg.ShowDialog(this) == true)
        {
            AiAppPathBox.Text = dlg.FileName;
        }
    }

    private void ShortcutChip_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button btn && btn.Tag is string shortcut)
        {
            TargetBox.Text = shortcut;
            if (string.IsNullOrWhiteSpace(SubtitleBox.Text)) SubtitleBox.Text = shortcut;
        }
    }

    private void ImportBtn_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Win32.OpenFileDialog
        {
            Title = "Import Pebble Setup (.json)",
            Filter = "Pebble Settings (*.json)|*.json"
        };
        if (dlg.ShowDialog(this) == true)
        {
            try
            {
                var imported = SettingsService.ImportFromFile(dlg.FileName);
                if (imported is not null)
                {
                    _draft.MainWheelSlots = imported.MainWheelSlots.Select(s => s.Clone()).ToList();
                    _draft.MiddleMouseHoldEnabled = imported.MiddleMouseHoldEnabled;
                    _draft.MiddleMouseHoldDelayMs = imported.MiddleMouseHoldDelayMs;
                    _draft.MiddleMouseReleaseToRun = imported.MiddleMouseReleaseToRun;
                    _draft.HotkeyModifiers = imported.HotkeyModifiers;
                    _draft.HotkeyKey = imported.HotkeyKey;
                    _draft.AiAppName = imported.AiAppName;
                    _draft.AiAppPath = imported.AiAppPath;
                    _draft.AiWebUrl = imported.AiWebUrl;
                    _draft.IsDarkTheme = imported.IsDarkTheme;
                    _draft.ShowFloatingPebble = imported.ShowFloatingPebble;
                    _draft.FloatingPebbleSize = imported.FloatingPebbleSize;
                    _draft.OpeningAnimation = imported.OpeningAnimation;
                    LoadDraftIntoControls();
                    ApplyTheme(_draft.IsDarkTheme);
                    FooterStatusText.Text = "Imported setup — click Save & Apply to activate";
                }
            }
            catch
            {
                FooterStatusText.Text = "Could not import that JSON file";
            }
        }
    }

    private void ExportBtn_Click(object sender, RoutedEventArgs e)
    {
        CommitControlsToDraft();
        var dlg = new Win32.SaveFileDialog
        {
            Title = "Export Pebble Setup (.json)",
            FileName = "pebble-setup.json",
            Filter = "Pebble Settings (*.json)|*.json"
        };
        if (dlg.ShowDialog(this) == true)
        {
            try
            {
                SettingsService.ExportToFile(_draft, dlg.FileName);
                FooterStatusText.Text = $"Exported to {System.IO.Path.GetFileName(dlg.FileName)}";
            }
            catch
            {
                FooterStatusText.Text = "Export failed — check folder permissions";
            }
        }
    }

    // -------------------------------------------------------------------------
    // Sliders, System Actions & Save
    // -------------------------------------------------------------------------

    private void HoldDelaySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (HoldDelayValueText is not null)
        {
            HoldDelayValueText.Text = $"{(int)HoldDelaySlider.Value} ms";
        }
    }

    private void OrbSizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (OrbSizeValueText is not null)
        {
            OrbSizeValueText.Text = $"{(int)OrbSizeSlider.Value} px";
        }
    }

    private void ThemeCheck_Changed(object sender, RoutedEventArgs e)
    {
        _draft.IsDarkTheme = DarkThemeCheck.IsChecked == true;
        ApplyTheme(_draft.IsDarkTheme);
    }

    private void OpenFolderBtn_Click(object sender, RoutedEventArgs e)
    {
        SettingsService.Save(_draft);
        ToolLauncher.LaunchCustomCommand(SettingsService.DataDirectory);
    }

    private void OpenRawJsonBtn_Click(object sender, RoutedEventArgs e)
    {
        SettingsService.Save(_draft);
        ToolLauncher.LaunchCustomCommand(SettingsService.SettingsPath);
    }

    private void CommitControlsToDraft()
    {
        _draft.MiddleMouseHoldEnabled = MiddleMouseEnabledCheck.IsChecked == true;
        _draft.MiddleMouseReleaseToRun = MiddleMouseReleaseRunCheck.IsChecked == true;
        _draft.MiddleMouseHoldDelayMs = (int)HoldDelaySlider.Value;

        _draft.HotkeyModifiers = HotkeyModCombo.SelectedItem as string ?? "Alt+Shift";
        _draft.HotkeyKey = HotkeyKeyCombo.SelectedItem as string ?? "Space";

        _draft.AiAppName = string.IsNullOrWhiteSpace(AiNameBox.Text) ? "Gemini" : AiNameBox.Text.Trim();
        _draft.AiAppPath = AiAppPathBox.Text.Trim();
        _draft.AiWebUrl = string.IsNullOrWhiteSpace(AiWebUrlBox.Text) ? "https://gemini.google.com/app" : AiWebUrlBox.Text.Trim();

        _draft.IsDarkTheme = DarkThemeCheck.IsChecked == true;
        _draft.ShowFloatingPebble = ShowFloatingCheck.IsChecked == true;
        _draft.FloatingPebbleSize = (int)OrbSizeSlider.Value;
        _draft.OpeningAnimation = AnimationCombo.SelectedItem as string ?? "Cascade";
        _draft.IdleFadeEnabled = IdleFadeCheck.IsChecked == true;
        _draft.AutoHideForSnip = AutoHideSnipCheck.IsChecked == true;
        _draft.StartWithWindows = StartupCheck.IsChecked == true;
    }

    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        CommitControlsToDraft();
        SettingsService.SetStartupEnabled(_draft.StartWithWindows);
        SettingsService.Save(_draft);
        _onSaved(_draft);
        Close();
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e) => Close();

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void CloseDot_Click(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        Close();
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape) Close();
    }

    private static string ClockLabelFor(int index, int total) =>
        total == 8 && index < ClockLabels.Length ? ClockLabels[index] : $"#{index + 1}";

    private static MediaColor FromHex(string hex) =>
        (MediaColor)System.Windows.Media.ColorConverter.ConvertFromString(hex);

    private static MediaColor SafeColor(string? hex, string fallback)
    {
        try { return FromHex(string.IsNullOrWhiteSpace(hex) ? fallback : hex.Trim()); }
        catch { return FromHex(fallback); }
    }
}
