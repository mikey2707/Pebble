namespace Pebble.Models;

public sealed class WidgetSettings
{
    public double OrbCenterX { get; set; } = -1;
    public double OrbCenterY { get; set; } = -1;
    public bool IsDarkTheme { get; set; } = true;
    public bool IdleFadeEnabled { get; set; } = true;
    public bool AutoHideForSnip { get; set; } = true;
    public bool StartWithWindows { get; set; } = false;
    public bool GeminiAutoSubmit { get; set; } = false;
}
