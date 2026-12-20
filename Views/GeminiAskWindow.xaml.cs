using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Pebble.Models;
using Pebble.Services;
using MediaColor = System.Windows.Media.Color;

namespace Pebble.Views;

public partial class GeminiAskWindow : Window
{
    private readonly Action<string> _notify;
    private WidgetSettings _settings;

    public GeminiAskWindow(WidgetSettings settings, Action<string> notify)
    {
        _settings = settings;
        _notify = notify;
        InitializeComponent();
        ApplySettings(settings);
    }

    public void ApplySettings(WidgetSettings settings)
    {
        _settings = settings;
        string appName = string.IsNullOrWhiteSpace(settings.AiAppName) ? "Gemini" : settings.AiAppName.Trim();
        Title = $"Ask {appName}";
        TitleText.Text = $"Ask {appName}";
        PlaceholderText.Text = $"Type a prompt and press Enter to paste into {appName}...";
        HintText.Text = $"Enter: Copy & Open {appName} App";
        ApplyTheme(settings.IsDarkTheme);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        NativeInput.MakeToolWindow(new WindowInteropHelper(this).Handle);
    }

    public void ApplyTheme(bool dark)
    {
        CardBorder.Background = new LinearGradientBrush(
            dark ? FromHex("#F01D202C") : FromHex("#F6FFFFFF"),
            dark ? FromHex("#F512141D") : FromHex("#F0E8EEF8"),
            new System.Windows.Point(0.1, 0),
            new System.Windows.Point(0.9, 1));

        CardBorder.BorderBrush = new LinearGradientBrush(
            dark ? FromHex("#66818CF8") : FromHex("#666366F1"),
            dark ? FromHex("#3338BDF8") : FromHex("#440284C7"),
            new System.Windows.Point(0, 0),
            new System.Windows.Point(1, 1));

        var fg = new SolidColorBrush(dark ? FromHex("#F8FAFC") : FromHex("#0F172A"));
        var muted = new SolidColorBrush(dark ? FromHex("#94A3B8") : FromHex("#64748B"));

        TitleText.Foreground = fg;
        HintText.Foreground = muted;
        PlaceholderText.Foreground = fg;
        PromptBox.Foreground = fg;

        InputPill.Background = new SolidColorBrush(dark ? FromHex("#B811131B") : FromHex("#DCE2E8F0"));
        InputPill.BorderBrush = new SolidColorBrush(dark ? FromHex("#33FFFFFF") : FromHex("#33475569"));

        OpenAppBtn.Background = new SolidColorBrush(dark ? FromHex("#386366F1") : FromHex("#284F46E5"));
        OpenAppBtnText.Foreground = new SolidColorBrush(dark ? FromHex("#A5B4FC") : FromHex("#4338CA"));

        OpenWebBtn.Background = new SolidColorBrush(dark ? FromHex("#2A38BDF8") : FromHex("#240284C7"));
        OpenWebBtnText.Foreground = new SolidColorBrush(dark ? FromHex("#7DD3FC") : FromHex("#0369A1"));

        ClipBadge.Background = new SolidColorBrush(dark ? FromHex("#2A34D399") : FromHex("#2210B981"));
        ClipBadgeText.Foreground = new SolidColorBrush(dark ? FromHex("#6EE7B7") : FromHex("#047857"));
    }

    public void RefreshClipboardBadge()
    {
        try
        {
            if (System.Windows.Clipboard.ContainsImage())
            {
                ClipBadgeText.Text = "Snip in clipboard";
                ClipBadge.Visibility = Visibility.Visible;
            }
            else if (System.Windows.Clipboard.ContainsText())
            {
                ClipBadgeText.Text = "Text in clipboard";
                ClipBadge.Visibility = Visibility.Visible;
            }
            else
            {
                ClipBadge.Visibility = Visibility.Collapsed;
            }
        }
        catch
        {
            ClipBadge.Visibility = Visibility.Collapsed;
        }
    }

    public void FocusInput()
    {
        PromptBox.Focus();
        PromptBox.SelectAll();
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void CloseDot_Click(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        Hide();
    }

    private void PromptBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        PlaceholderText.Visibility = string.IsNullOrEmpty(PromptBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void PromptBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            _ = SendPromptToGeminiAsync();
        }
    }

    private void OpenAppBtn_Click(object sender, MouseButtonEventArgs e)
    {
        _ = SendPromptToGeminiAsync();
    }

    private void OpenWebBtn_Click(object sender, MouseButtonEventArgs e)
    {
        string query = PromptBox.Text.Trim();
        string appName = string.IsNullOrWhiteSpace(_settings.AiAppName) ? "Gemini" : _settings.AiAppName.Trim();
        if (!string.IsNullOrEmpty(query))
        {
            try { System.Windows.Clipboard.SetText(query); } catch { }
            PromptBox.Clear();
            _notify($"Prompt copied — opening {appName} Web");
        }
        Hide();
        ToolLauncher.LaunchAiWeb(_settings);
    }

    private async Task SendPromptToGeminiAsync()
    {
        string query = PromptBox.Text.Trim();
        string appName = string.IsNullOrWhiteSpace(_settings.AiAppName) ? "Gemini" : _settings.AiAppName.Trim();
        Hide();

        if (!string.IsNullOrEmpty(query))
        {
            try
            {
                System.Windows.Clipboard.SetText(query);
            }
            catch
            {
                // Ignore clipboard lock race
            }
            PromptBox.Clear();
            ToolLauncher.LaunchAiDesktop(_settings);

            // Wait briefly for AI desktop window to activate, then paste prompt cleanly
            await Task.Delay(550);
            NativeInput.SendCtrlV();
            _notify($"Pasted prompt into {appName}");
        }
        else
        {
            ToolLauncher.LaunchAiDesktop(_settings);
        }
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape) Hide();
    }

    private static MediaColor FromHex(string hex) =>
        (MediaColor)System.Windows.Media.ColorConverter.ConvertFromString(hex);
}
