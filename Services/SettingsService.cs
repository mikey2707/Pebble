using System.IO;
using System.Text.Json;
using Microsoft.Win32;
using Pebble.Models;

namespace Pebble.Services;

public static class SettingsService
{
    private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppRegistryValue = "Pebble";

    public static string DataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Pebble");

    public static string SettingsPath => Path.Combine(DataDirectory, "settings.json");
    public static string ScratchpadPath => Path.Combine(DataDirectory, "scratchpad.txt");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static WidgetSettings Load()
    {
        try
        {
            Directory.CreateDirectory(DataDirectory);
            if (File.Exists(SettingsPath))
            {
                string json = File.ReadAllText(SettingsPath);
                var settings = JsonSerializer.Deserialize<WidgetSettings>(json);
                if (settings is not null)
                {
                    settings.StartWithWindows = IsStartupEnabled();
                    settings.EnsureDefaultSlots();
                    return settings;
                }
            }
        }
        catch
        {
            // Fall back to defaults on corrupted config
        }

        var fallback = new WidgetSettings
        {
            StartWithWindows = IsStartupEnabled()
        };
        fallback.EnsureDefaultSlots();
        return fallback;
    }

    public static void ExportToFile(WidgetSettings settings, string filePath)
    {
        string json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(filePath, json);
    }

    public static WidgetSettings? ImportFromFile(string filePath)
    {
        string json = File.ReadAllText(filePath);
        var imported = JsonSerializer.Deserialize<WidgetSettings>(json);
        imported?.EnsureDefaultSlots();
        return imported;
    }

    public static void Save(WidgetSettings settings)
    {
        try
        {
            Directory.CreateDirectory(DataDirectory);
            string json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(SettingsPath, json);
        }
        catch
        {
            // Ignore transient IO failures
        }
    }

    public static bool IsStartupEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, writable: false);
            return key?.GetValue(AppRegistryValue) is string val && !string.IsNullOrWhiteSpace(val);
        }
        catch
        {
            return false;
        }
    }

    public static bool SetStartupEnabled(bool enable)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, writable: true);
            if (key is null) return false;

            if (enable)
            {
                string? exePath = Environment.ProcessPath;
                if (string.IsNullOrWhiteSpace(exePath)) return false;
                key.SetValue(AppRegistryValue, $"\"{exePath}\"");
            }
            else
            {
                key.DeleteValue(AppRegistryValue, throwOnMissingValue: false);
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static string LoadScratchpad()
    {
        try
        {
            Directory.CreateDirectory(DataDirectory);
            return File.Exists(ScratchpadPath) ? File.ReadAllText(ScratchpadPath) : string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    public static void SaveScratchpad(string content)
    {
        try
        {
            Directory.CreateDirectory(DataDirectory);
            File.WriteAllText(ScratchpadPath, content);
        }
        catch
        {
            // Ignore transient IO errors
        }
    }
}
