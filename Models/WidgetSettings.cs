namespace Pebble.Models;

public sealed class WheelSlotConfig
{
    /// <summary>
    /// Action kind: "builtin", "app", "url", "folder", or "shortcut".
    /// </summary>
    public string ActionType { get; set; } = "builtin";

    /// <summary>
    /// Built-in action id, executable path, URL, folder path, or shortcut string (e.g. "Ctrl+Shift+T").
    /// </summary>
    public string Target { get; set; } = string.Empty;

    /// <summary>
    /// Optional command-line arguments when ActionType == "app".
    /// </summary>
    public string? Arguments { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string IconKey { get; set; } = "star";
    public string AccentHex { get; set; } = "#38BDF8";
    public string? AccentSecondaryHex { get; set; }

    public WheelSlotConfig Clone() => new()
    {
        ActionType = ActionType,
        Target = Target,
        Arguments = Arguments,
        Title = Title,
        Subtitle = Subtitle,
        IconKey = IconKey,
        AccentHex = AccentHex,
        AccentSecondaryHex = AccentSecondaryHex
    };
}

/// <summary>
/// Legacy slot override format kept for backward compatibility with v1.0.0 settings.json files.
/// </summary>
public sealed class CustomSlotOverride
{
    public string SlotId { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Subtitle { get; set; }
    public string? Command { get; set; }
    public string? Arguments { get; set; }
    public string? AccentHex { get; set; }
}

public sealed class WidgetSettings
{
    public double OrbCenterX { get; set; } = -1;
    public double OrbCenterY { get; set; } = -1;
    public bool IsDarkTheme { get; set; } = true;
    public bool IdleFadeEnabled { get; set; } = true;
    public bool AutoHideForSnip { get; set; } = true;
    public bool StartWithWindows { get; set; } = false;
    public bool GeminiAutoSubmit { get; set; } = false;

    // Floating Pebble visibility & look
    public bool ShowFloatingPebble { get; set; } = true;
    public double FloatingPebbleSize { get; set; } = 64;
    public string OpeningAnimation { get; set; } = "Cascade"; // Cascade | AllAtOnce | Instant

    // Hold Middle Mouse Button ("Hold · Aim · Release") gesture
    public bool MiddleMouseHoldEnabled { get; set; } = true;
    public int MiddleMouseHoldDelayMs { get; set; } = 300;
    public bool MiddleMouseReleaseToRun { get; set; } = true;

    // Global keyboard hotkey (e.g. "Alt+Shift" + "Space")
    public string HotkeyModifiers { get; set; } = "Alt+Shift";
    public string HotkeyKey { get; set; } = "Space";

    // AI Assistant customization (defaults to installed Google Gemini desktop app)
    public string AiAppName { get; set; } = "Gemini";
    public string AiAppPath { get; set; } = string.Empty;
    public string AiWebUrl { get; set; } = "https://gemini.google.com/app";

    // Customizable utility commands
    public string TerminalCommand { get; set; } = "wt.exe";
    public string CalculatorCommand { get; set; } = "calc.exe";

    // Customizable main wheel slots (up to 8; auto-populated with Pebble defaults if empty)
    public List<WheelSlotConfig> MainWheelSlots { get; set; } = new();

    // Legacy v1.0.0 custom overrides (still respected if MainWheelSlots was not edited)
    public List<CustomSlotOverride> CustomSlots { get; set; } = new();

    public static List<WheelSlotConfig> CreateDefaultMainSlots(string aiAppName = "Gemini")
    {
        string ai = string.IsNullOrWhiteSpace(aiAppName) ? "Gemini" : aiAppName.Trim();
        return new List<WheelSlotConfig>
        {
            new() { ActionType = "builtin", Target = "snip-menu", Title = "Snipping Tool", Subtitle = "L: Modes • R: Snip", IconKey = "scissors", AccentHex = "#38BDF8" },
            new() { ActionType = "builtin", Target = "ai-app", Title = ai, Subtitle = "L: App • R: Ask", IconKey = "gemini", AccentHex = "#6366F1", AccentSecondaryHex = "#38BDF8" },
            new() { ActionType = "builtin", Target = "clipboard", Title = "Clipboard", Subtitle = "Win+V • R: Plain", IconKey = "clipboard", AccentHex = "#34D399" },
            new() { ActionType = "builtin", Target = "color-picker", Title = "Color Picker", Subtitle = "Sample #HEX", IconKey = "eyedropper", AccentHex = "#F472B6" },
            new() { ActionType = "builtin", Target = "emoji", Title = "Emoji & GIF", Subtitle = "Picker (Win + .)", IconKey = "emoji", AccentHex = "#FBBF24" },
            new() { ActionType = "builtin", Target = "quick-settings", Title = "Control Center", Subtitle = "Quick Settings", IconKey = "sliders", AccentHex = "#818CF8" },
            new() { ActionType = "builtin", Target = "quick-note", Title = "Quick Note", Subtitle = "Scratchpad", IconKey = "note", AccentHex = "#FACC15" },
            new() { ActionType = "builtin", Target = "tools-menu", Title = "More Tools", Subtitle = "System & Settings", IconKey = "grid", AccentHex = "#2DD4BF" }
        };
    }

    public static List<WheelSlotConfig> CreateDeveloperPreset() => new()
    {
        new() { ActionType = "builtin", Target = "snip-menu", Title = "Snipping Tool", Subtitle = "Capture & Record", IconKey = "scissors", AccentHex = "#38BDF8" },
        new() { ActionType = "builtin", Target = "ai-app", Title = "Gemini", Subtitle = "L: App • R: Ask", IconKey = "gemini", AccentHex = "#6366F1", AccentSecondaryHex = "#38BDF8" },
        new() { ActionType = "builtin", Target = "clipboard", Title = "Clipboard", Subtitle = "Win+V • R: Plain", IconKey = "clipboard", AccentHex = "#34D399" },
        new() { ActionType = "builtin", Target = "terminal", Title = "Terminal", Subtitle = "Command shell", IconKey = "terminal", AccentHex = "#94A3B8" },
        new() { ActionType = "app", Target = "code", Title = "VS Code", Subtitle = "Code editor", IconKey = "code", AccentHex = "#38BDF8" },
        new() { ActionType = "builtin", Target = "color-picker", Title = "Color Picker", Subtitle = "Sample #HEX", IconKey = "eyedropper", AccentHex = "#F472B6" },
        new() { ActionType = "builtin", Target = "quick-note", Title = "Quick Note", Subtitle = "Scratchpad", IconKey = "note", AccentHex = "#FACC15" },
        new() { ActionType = "builtin", Target = "tools-menu", Title = "More Tools", Subtitle = "System & Settings", IconKey = "grid", AccentHex = "#2DD4BF" }
    };

    public static List<WheelSlotConfig> CreateCreatorPreset() => new()
    {
        new() { ActionType = "builtin", Target = "snip-region", Title = "Quick Snip", Subtitle = "Region capture", IconKey = "crop", AccentHex = "#38BDF8" },
        new() { ActionType = "builtin", Target = "snip-record", Title = "Screen Record", Subtitle = "Video capture", IconKey = "record", AccentHex = "#FB7185" },
        new() { ActionType = "builtin", Target = "color-picker", Title = "Color Picker", Subtitle = "Sample #HEX", IconKey = "eyedropper", AccentHex = "#F472B6" },
        new() { ActionType = "builtin", Target = "clipboard", Title = "Clipboard", Subtitle = "History (Win+V)", IconKey = "clipboard", AccentHex = "#34D399" },
        new() { ActionType = "builtin", Target = "emoji", Title = "Emoji & GIF", Subtitle = "Picker (Win + .)", IconKey = "emoji", AccentHex = "#FBBF24" },
        new() { ActionType = "builtin", Target = "ai-app", Title = "Gemini", Subtitle = "L: App • R: Ask", IconKey = "gemini", AccentHex = "#6366F1", AccentSecondaryHex = "#38BDF8" },
        new() { ActionType = "builtin", Target = "quick-note", Title = "Quick Note", Subtitle = "Scratchpad", IconKey = "note", AccentHex = "#FACC15" },
        new() { ActionType = "builtin", Target = "tools-menu", Title = "More Tools", Subtitle = "System & Settings", IconKey = "grid", AccentHex = "#2DD4BF" }
    };

    public void EnsureDefaultSlots()
    {
        if (MainWheelSlots is null || MainWheelSlots.Count == 0)
        {
            MainWheelSlots = CreateDefaultMainSlots(AiAppName);
        }
    }
}
