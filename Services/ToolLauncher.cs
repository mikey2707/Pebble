using System.Diagnostics;
using System.IO;

namespace Pebble.Services;

public static class ToolLauncher
{
    private static readonly string GeminiDesktopExe = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        @"Google\Gemini\Gemini.exe");

    public static bool HasGeminiDesktopApp => File.Exists(GeminiDesktopExe);

    public static void LaunchSnipRegion()
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-screenclip:") { UseShellExecute = true });
        }
        catch
        {
            NativeInput.SendWinShiftS();
        }
    }

    public static void LaunchSnipRecord()
    {
        NativeInput.SendWinShiftR();
    }

    public static void LaunchSnippingToolApp()
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-screensketch:") { UseShellExecute = true });
        }
        catch
        {
            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe", @"shell:AppsFolder\Microsoft.ScreenSketch_8wekyb3d8bbwe!App")
                {
                    UseShellExecute = true
                });
            }
            catch
            {
                // Ignore if unavailable
            }
        }
    }

    public static bool LaunchGeminiDesktop()
    {
        // Try launching the installed Gemini desktop app directly (handles single-instance activation too)
        if (File.Exists(GeminiDesktopExe))
        {
            try
            {
                if (!NativeInput.TryFocusWindowByProcessName("Gemini"))
                {
                    Process.Start(new ProcessStartInfo(GeminiDesktopExe) { UseShellExecute = true });
                }
                else
                {
                    // Also trigger launcher in case Gemini is minimized to tray / hidden window
                    Process.Start(new ProcessStartInfo(GeminiDesktopExe) { UseShellExecute = true });
                }
                return true;
            }
            catch
            {
                // Fall through to AppsFolder
            }
        }

        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", @"shell:AppsFolder\com.google.gemini.windows")
            {
                UseShellExecute = true
            });
            return true;
        }
        catch
        {
            LaunchGeminiWeb();
            return false;
        }
    }

    public static void LaunchGeminiWeb()
    {
        try
        {
            Process.Start(new ProcessStartInfo("https://gemini.google.com/app") { UseShellExecute = true });
        }
        catch
        {
            // Ignore
        }
    }

    public static async Task OpenClipboardHistoryAsync()
    {
        await Task.Delay(75);
        NativeInput.SendWinV();
    }

    public static async Task OpenEmojiPickerAsync()
    {
        await Task.Delay(75);
        NativeInput.SendWinPeriod();
    }

    public static async Task OpenQuickSettingsAsync()
    {
        await Task.Delay(75);
        NativeInput.SendWinA();
    }

    public static async Task OpenVoiceTypingAsync()
    {
        await Task.Delay(75);
        NativeInput.SendWinH();
    }

    public static void OpenTaskManager()
    {
        try
        {
            Process.Start(new ProcessStartInfo("taskmgr.exe") { UseShellExecute = true });
        }
        catch
        {
            NativeInput.SendCtrlShiftEsc();
        }
    }

    public static void OpenCalculator()
    {
        try
        {
            Process.Start(new ProcessStartInfo("calc.exe") { UseShellExecute = true });
        }
        catch
        {
            // Ignore
        }
    }

    public static void OpenTerminal()
    {
        try
        {
            Process.Start(new ProcessStartInfo("wt.exe") { UseShellExecute = true });
        }
        catch
        {
            try
            {
                Process.Start(new ProcessStartInfo("powershell.exe") { UseShellExecute = true });
            }
            catch
            {
                // Ignore
            }
        }
    }

    public static void ToggleMute()
    {
        NativeInput.ToggleVolumeMute();
    }

    public static void LockScreen()
    {
        NativeInput.LockWorkStation();
    }
}
