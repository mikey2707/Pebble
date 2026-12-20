using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pebble.Services;
using Forms = System.Windows.Forms;
using MediaColor = System.Windows.Media.Color;

namespace Pebble.Views;

public partial class ColorPickerWindow : Window
{
    private readonly Action<string?> _onColorPicked;
    private Bitmap? _desktopBitmap;
    private BitmapSource? _desktopSource;
    private Rectangle _virtualScreen;
    private string _currentHex = "#FFFFFF";

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    public ColorPickerWindow(Action<string?> onColorPicked)
    {
        _onColorPicked = onColorPicked;
        InitializeComponent();

        CaptureVirtualDesktop();
        Loaded += (_, _) =>
        {
            Activate();
            Focus();
            UpdateLoupeAtCursor();
        };
        Closed += (_, _) =>
        {
            _desktopBitmap?.Dispose();
            _desktopBitmap = null;
        };
    }

    private void CaptureVirtualDesktop()
    {
        _virtualScreen = Forms.SystemInformation.VirtualScreen;
        _desktopBitmap = new Bitmap(_virtualScreen.Width, _virtualScreen.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);

        using (var g = Graphics.FromImage(_desktopBitmap))
        {
            g.CopyFromScreen(_virtualScreen.Left, _virtualScreen.Top, 0, 0, _virtualScreen.Size, CopyPixelOperation.SourceCopy);
        }

        _desktopSource = BitmapToBitmapSource(_desktopBitmap);
        DesktopImage.Source = _desktopSource;

        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth;
        Height = SystemParameters.VirtualScreenHeight;
        DesktopImage.Width = Width;
        DesktopImage.Height = Height;
    }

    private void Window_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        UpdateLoupeAtCursor();
    }

    private void UpdateLoupeAtCursor()
    {
        if (_desktopBitmap is null || _desktopSource is null) return;

        NativeInput.GetCursorPos(out var pt);
        int bmpX = Math.Clamp(pt.X - _virtualScreen.Left, 0, _desktopBitmap.Width - 1);
        int bmpY = Math.Clamp(pt.Y - _virtualScreen.Top, 0, _desktopBitmap.Height - 1);

        var pixel = _desktopBitmap.GetPixel(bmpX, bmpY);
        var wpfColor = MediaColor.FromRgb(pixel.R, pixel.G, pixel.B);
        _currentHex = $"#{pixel.R:X2}{pixel.G:X2}{pixel.B:X2}";

        HexText.Text = _currentHex;
        RgbText.Text = $"{pixel.R}, {pixel.G}, {pixel.B}";
        var brush = new SolidColorBrush(wpfColor);
        SwatchDot.Fill = brush;
        LoupeColorRing.Stroke = brush;

        // Crop 15x15 region around cursor for crisp pixelated magnification
        const int cropSize = 15;
        int half = cropSize / 2;
        int rx = Math.Clamp(bmpX - half, 0, Math.Max(0, _desktopBitmap.Width - cropSize));
        int ry = Math.Clamp(bmpY - half, 0, Math.Max(0, _desktopBitmap.Height - cropSize));
        int rw = Math.Min(cropSize, _desktopBitmap.Width - rx);
        int rh = Math.Min(cropSize, _desktopBitmap.Height - ry);

        LoupeBrush.ImageSource = new CroppedBitmap(_desktopSource, new Int32Rect(rx, ry, rw, rh));

        // Position loupe smartly near cursor without going off-screen
        var pos = Mouse.GetPosition(OverlayCanvas);
        double offsetX = pos.X + 26;
        double offsetY = pos.Y + 26;

        if (offsetX + 140 > Width) offsetX = pos.X - 142;
        if (offsetY + 175 > Height) offsetY = pos.Y - 175;

        Canvas.SetLeft(LoupePanel, Math.Max(8, offsetX));
        Canvas.SetTop(LoupePanel, Math.Max(8, offsetY));
        LoupePanel.Visibility = Visibility.Visible;
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        try
        {
            System.Windows.Clipboard.SetText(_currentHex);
        }
        catch
        {
            // Ignore clipboard lock race
        }

        string picked = _currentHex;
        Close();
        _onColorPicked(picked);
    }

    private void Window_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        Close();
        _onColorPicked(null);
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            _onColorPicked(null);
        }
    }

    private static BitmapSource BitmapToBitmapSource(Bitmap bitmap)
    {
        IntPtr hBitmap = bitmap.GetHbitmap();
        try
        {
            var src = Imaging.CreateBitmapSourceFromHBitmap(
                hBitmap,
                IntPtr.Zero,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            src.Freeze();
            return src;
        }
        finally
        {
            DeleteObject(hBitmap);
        }
    }
}
