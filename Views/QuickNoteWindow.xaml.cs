using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Pebble.Services;
using MediaColor = System.Windows.Media.Color;

namespace Pebble.Views;

public partial class QuickNoteWindow : Window
{
    public QuickNoteWindow(bool isDark)
    {
        InitializeComponent();
        NoteBox.Text = SettingsService.LoadScratchpad();
        ApplyTheme(isDark);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        NativeInput.MakeToolWindow(new WindowInteropHelper(this).Handle);
    }

    public void ApplyTheme(bool dark)
    {
        CardBorder.Background = new LinearGradientBrush(
            dark ? FromHex("#ED1E212B") : FromHex("#F5FFFFFF"),
            dark ? FromHex("#F213151D") : FromHex("#F0E9EEF7"),
            new System.Windows.Point(0.1, 0),
            new System.Windows.Point(0.9, 1));

        CardBorder.BorderBrush = new SolidColorBrush(dark ? FromHex("#44FFFFFF") : FromHex("#4494A3B8"));

        var fg = new SolidColorBrush(dark ? FromHex("#F1F5F9") : FromHex("#0F172A"));
        var muted = new SolidColorBrush(dark ? FromHex("#94A3B8") : FromHex("#64748B"));

        TitleText.Foreground = fg;
        StatusText.Foreground = muted;
        NoteBox.Foreground = fg;

        CopyBtn.Background = new SolidColorBrush(dark ? FromHex("#2E38BDF8") : FromHex("#260284C7"));
        CopyBtnText.Foreground = new SolidColorBrush(dark ? FromHex("#7DD3FC") : FromHex("#0369A1"));

        ClearBtn.Background = new SolidColorBrush(dark ? FromHex("#26F87171") : FromHex("#22DC2626"));
        ClearBtnText.Foreground = new SolidColorBrush(dark ? FromHex("#FCA5A5") : FromHex("#B91C1C"));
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

    private void NoteBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        SettingsService.SaveScratchpad(NoteBox.Text);
        StatusText.Text = "Saved";
    }

    private void CopyBtn_Click(object sender, MouseButtonEventArgs e)
    {
        if (!string.IsNullOrEmpty(NoteBox.Text))
        {
            System.Windows.Clipboard.SetText(NoteBox.Text);
            StatusText.Text = "Copied!";
        }
    }

    private void ClearBtn_Click(object sender, MouseButtonEventArgs e)
    {
        NoteBox.Clear();
        SettingsService.SaveScratchpad(string.Empty);
        StatusText.Text = "Cleared";
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape) Hide();
    }

    private static MediaColor FromHex(string hex) =>
        (MediaColor)System.Windows.Media.ColorConverter.ConvertFromString(hex);
}
