using System.Diagnostics;
using System.IO;
using Pebble.Models;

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

    public static bool LaunchAiDesktop(WidgetSettings? settings = null)
    {
        string customPath = Environment.ExpandEnvironmentVariables(settings?.AiAppPath ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(customPath))
        {
            try
            {
                if (File.Exists(customPath))
                {
                    string procName = Path.GetFileNameWithoutExtension(customPath);
                    NativeInput.TryFocusWindowByProcessName(procName);
                    Process.Start(new ProcessStartInfo(customPath) { UseShellExecute = true });
                    return true;
                }
                Process.Start(new ProcessStartInfo(customPath) { UseShellExecute = true });
                return true;
            }
            catch
            {
                // Fall through to web URL
            }
        }

        // Default: Google Gemini Desktop App if installed
        if (File.Exists(GeminiDesktopExe))
        {
            try
            {
                NativeInput.TryFocusWindowByProcessName("Gemini");
                Process.Start(new ProcessStartInfo(GeminiDesktopExe) { UseShellExecute = true });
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
            LaunchAiWeb(settings);
            return false;
        }
    }

    public static bool LaunchGeminiDesktop() => LaunchAiDesktop(null);

    public static void LaunchAiWeb(WidgetSettings? settings = null)
    {
        string url = string.IsNullOrWhiteSpace(settings?.AiWebUrl)
            ? "https://gemini.google.com/app"
            : settings.AiWebUrl.Trim();
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // Ignore
        }
    }

    public static void LaunchGeminiWeb() => LaunchAiWeb(null);

    public static void LaunchCustomCommand(string command, string? arguments = null)
    {
        if (string.IsNullOrWhiteSpace(command)) return;
        string expanded = Environment.ExpandEnvironmentVariables(command.Trim());
        try
        {
            var psi = new ProcessStartInfo(expanded) { UseShellExecute = true };
            if (!string.IsNullOrWhiteSpace(arguments))
            {
                psi.Arguments = Environment.ExpandEnvironmentVariables(arguments);
            }
            Process.Start(psi);
        }
        catch
        {
            // Ignore invalid custom target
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

    public static async Task SendCustomShortcutAsync(string shortcut)
    {
        await Task.Delay(75);
        NativeInput.SendShortcutString(shortcut);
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

    public static void OpenCalculator(WidgetSettings? settings = null)
    {
        string cmd = string.IsNullOrWhiteSpace(settings?.CalculatorCommand) ? "calc.exe" : settings.CalculatorCommand;
        LaunchCustomCommand(cmd);
    }

    public static void OpenTerminal(WidgetSettings? settings = null)
    {
        string cmd = string.IsNullOrWhiteSpace(settings?.TerminalCommand) ? "wt.exe" : settings.TerminalCommand;
        try
        {
            Process.Start(new ProcessStartInfo(Environment.ExpandEnvironmentVariables(cmd)) { UseShellExecute = true });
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
