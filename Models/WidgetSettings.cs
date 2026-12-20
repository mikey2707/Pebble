namespace Pebble.Models;

public sealed class CustomSlotOverride
{
    /// <summary>
    /// Target slot id to override (e.g. "main-gemini", "main-note", "tool-terminal", "tool-calc").
    /// </summary>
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

    // Global hotkey customization (e.g. "Alt+Shift" + "Space", or "Ctrl+Alt" + "Space")
    public string HotkeyModifiers { get; set; } = "Alt+Shift";
    public string HotkeyKey { get; set; } = "Space";

    // AI Assistant customization (defaults to installed Google Gemini desktop app)
    public string AiAppName { get; set; } = "Gemini";
    public string AiAppPath { get; set; } = string.Empty;
    public string AiWebUrl { get; set; } = "https://gemini.google.com/app";

    // Customizable utility commands
    public string TerminalCommand { get; set; } = "wt.exe";
    public string CalculatorCommand { get; set; } = "calc.exe";

    // Optional slot overrides so users can remap any wheel button to their own apps/URLs
    public List<CustomSlotOverride> CustomSlots { get; set; } = new();
}
