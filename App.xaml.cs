using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows;
using Pebble.Models;
using Pebble.Services;
using Pebble.Views;
using Forms = System.Windows.Forms;

namespace Pebble;

public partial class App : System.Windows.Application
{
    private Mutex? _singleInstanceMutex;
    private Forms.NotifyIcon? _trayIcon;
    private MainWindow? _mainWindow;
    private SettingsWindow? _settingsWindow;
    private WidgetSettings _settings = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, "Pebble_SingleInstance_Mutex_v1", out bool createdNew);
        if (!createdNew)
        {
            Shutdown();
            return;
        }

        _settings = SettingsService.Load();
        _mainWindow = new MainWindow(_settings, OpenSettingsWindow);

        if (e.Args.Any(a => a.Equals("--open", StringComparison.OrdinalIgnoreCase)))
        {
            _mainWindow.Loaded += (_, _) => _mainWindow.ToggleWheelFromExternal();
        }
        else if (e.Args.Any(a => a.Equals("--settings", StringComparison.OrdinalIgnoreCase)))
        {
            _mainWindow.Loaded += (_, _) => OpenSettingsWindow();
        }

        _mainWindow.Show();

        DispatcherUnhandledException += (_, exArgs) =>
        {
            try
            {
                System.IO.Directory.CreateDirectory(SettingsService.DataDirectory);
                System.IO.File.AppendAllText(
                    System.IO.Path.Combine(SettingsService.DataDirectory, "error.log"),
                    $"[{DateTime.Now:O}] {exArgs.Exception}{Environment.NewLine}");
            }
            catch { }
            exArgs.Handled = true;
        };

        SetupTrayIcon();
    }

    private void OpenSettingsWindow()
    {
        if (_settingsWindow is { IsVisible: true })
        {
            _settingsWindow.Activate();
            return;
        }

        var latest = _mainWindow?.CurrentSettings ?? _settings;
        _settingsWindow = new SettingsWindow(latest, updated =>
        {
            _settings = updated;
            _mainWindow?.ReloadSettings(_settings, showToast: true);
            UpdateTrayTooltip();
        });
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    private void UpdateTrayTooltip()
    {
        if (_trayIcon is null) return;
        bool paused = _mainWindow?.IsPaused == true;
        string hotkey = $"{_settings.HotkeyModifiers}+{_settings.HotkeyKey}";
        string tip = paused
            ? "Pebble (Paused) — Right-click to resume"
            : $"Pebble — Hold Middle Mouse or {hotkey}";
        _trayIcon.Text = tip.Length > 63 ? tip[..63] : tip;
    }

    private void SetupTrayIcon()
    {
        _trayIcon = new Forms.NotifyIcon
        {
            Icon = LoadPebbleTrayIcon(),
            Visible = true
        };
        UpdateTrayTooltip();

        var menu = new Forms.ContextMenuStrip();

        var toggleWheelItem = new Forms.ToolStripMenuItem("Toggle Radial Wheel");
        toggleWheelItem.Click += (_, _) => Dispatcher.Invoke(() => _mainWindow?.ToggleWheelFromExternal());
        menu.Items.Add(toggleWheelItem);

        var settingsItem = new Forms.ToolStripMenuItem("Settings & Wheel Customizer...");
        settingsItem.Click += (_, _) => Dispatcher.Invoke(OpenSettingsWindow);
        menu.Items.Add(settingsItem);

        var pauseItem = new Forms.ToolStripMenuItem("Pause Pebble (Games / CAD)")
        {
            CheckOnClick = true
        };
        pauseItem.Click += (_, _) => Dispatcher.Invoke(() =>
        {
            _mainWindow?.SetPaused(pauseItem.Checked);
            UpdateTrayTooltip();
        });
        menu.Items.Add(pauseItem);

        menu.Items.Add(new Forms.ToolStripSeparator());

        var showFloatingItem = new Forms.ToolStripMenuItem("Show Floating Pebble Icon")
        {
            Checked = _settings.ShowFloatingPebble,
            CheckOnClick = true
        };
        showFloatingItem.Click += (_, _) => Dispatcher.Invoke(() =>
        {
            _mainWindow?.ToggleOrbVisibility();
            _settings = _mainWindow?.CurrentSettings ?? _settings;
        });
        menu.Items.Add(showFloatingItem);

        var centerItem = new Forms.ToolStripMenuItem("Reset Pebble Position");
        centerItem.Click += (_, _) => Dispatcher.Invoke(() => _mainWindow?.ResetOrbPosition());
        menu.Items.Add(centerItem);

        menu.Items.Add(new Forms.ToolStripSeparator());

        var themeItem = new Forms.ToolStripMenuItem("Dark Glass Theme")
        {
            Checked = _settings.IsDarkTheme,
            CheckOnClick = true
        };
        themeItem.Click += (_, _) => Dispatcher.Invoke(() => _mainWindow?.SetDarkTheme(themeItem.Checked));
        menu.Items.Add(themeItem);

        var idleFadeItem = new Forms.ToolStripMenuItem("Fade Pebble When Idle")
        {
            Checked = _settings.IdleFadeEnabled,
            CheckOnClick = true
        };
        idleFadeItem.Click += (_, _) => Dispatcher.Invoke(() => _mainWindow?.SetIdleFade(idleFadeItem.Checked));
        menu.Items.Add(idleFadeItem);

        var startupItem = new Forms.ToolStripMenuItem("Launch on Windows Startup")
        {
            Checked = _settings.StartWithWindows,
            CheckOnClick = true
        };
        startupItem.Click += (_, _) => Dispatcher.Invoke(() =>
        {
            bool ok = SettingsService.SetStartupEnabled(startupItem.Checked);
            if (!ok)
            {
                startupItem.Checked = !startupItem.Checked;
                return;
            }
            _settings.StartWithWindows = startupItem.Checked;
            SettingsService.Save(_settings);
            _mainWindow?.ShowToast(startupItem.Checked ? "Startup enabled" : "Startup disabled");
        });
        menu.Items.Add(startupItem);

        menu.Items.Add(new Forms.ToolStripSeparator());

        var quitItem = new Forms.ToolStripMenuItem("Quit Pebble");
        quitItem.Click += (_, _) => Dispatcher.Invoke(ExitApp);
        menu.Items.Add(quitItem);

        menu.Opening += (_, _) =>
        {
            var cur = _mainWindow?.CurrentSettings ?? _settings;
            pauseItem.Checked = _mainWindow?.IsPaused == true;
            showFloatingItem.Checked = cur.ShowFloatingPebble;
            themeItem.Checked = cur.IsDarkTheme;
            idleFadeItem.Checked = cur.IdleFadeEnabled;
            startupItem.Checked = cur.StartWithWindows;
        };

        _trayIcon.ContextMenuStrip = menu;
        _trayIcon.MouseClick += (_, args) =>
        {
            if (args.Button == Forms.MouseButtons.Left)
            {
                Dispatcher.Invoke(() => _mainWindow?.ToggleWheelFromExternal());
            }
        };
    }

    private static Icon LoadPebbleTrayIcon()
    {
        try
        {
            var resourceInfo = GetResourceStream(new Uri("pack://application:,,,/Assets/pebble.ico"));
            if (resourceInfo?.Stream is not null)
            {
                using var stream = resourceInfo.Stream;
                return new Icon(stream, new System.Drawing.Size(32, 32));
            }
        }
        catch
        {
            // Fallback to simple procedural icon if resource fails
        }

        using var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);
        using var brush = new SolidBrush(Color.FromArgb(245, 56, 189, 248));
        g.FillEllipse(brush, 4, 4, 24, 24);
        return Icon.FromHandle(bmp.GetHicon());
    }

    public void ExitApp()
    {
        if (_trayIcon is not null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _trayIcon = null;
        }
        _settingsWindow?.Close();
        _mainWindow?.CleanupAndClose();
        _singleInstanceMutex?.Dispose();
        Shutdown();
    }
}
