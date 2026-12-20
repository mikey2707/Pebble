using MediaColor = System.Windows.Media.Color;

namespace Pebble.Models;

public enum WheelMode
{
    Main,
    Snip,
    Gemini,
    Tools
}

public sealed class RadialAction
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Subtitle { get; init; }
    public required string IconData { get; init; }
    public required MediaColor AccentColor { get; init; }
    public MediaColor? AccentColorSecondary { get; init; }
    public required Action OnPrimaryClick { get; init; }
    public Action? OnSecondaryClick { get; init; }
    public bool KeepOpenAfterClick { get; init; }
}
