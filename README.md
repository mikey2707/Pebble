<p align="center">
  <img src="Assets/pebble-logo.png" alt="Pebble Logo" width="128" />
</p>

<h1 align="center">Pebble</h1>

<p align="center">
  A lightweight, macOS-inspired circular floating utility widget for Windows 11 built in native <strong>.NET 8 WPF</strong>.
</p>

<p align="center">
  <a href="https://github.com/mikey2707/Pebble/releases/latest"><strong>Download Latest Release (.exe)</strong></a>
  ·
  <a href="#visual-wheel-customizer">Customize Visually</a>
  ·
  <a href="#build-from-source">Build from Source</a>
</p>

---

## Download & Run (No Install Required)

1. Go to [**Releases**](https://github.com/mikey2707/Pebble/releases/latest) and download **`Pebble-win-x64.exe`**.
2. Double-click `Pebble-win-x64.exe` — it is a standalone portable executable (no `.NET` runtime installation required).
3. **Hold the Middle Mouse Button** anywhere to spawn Pebble at your cursor, or click the floating Pebble icon on your desktop.

> **Note:** Because Pebble is an unsigned indie executable, Windows SmartScreen may show a one-time *"Windows protected your PC"* prompt — click **More info → Run anyway**, or build directly from source below.

---

## Features

- **Hold Middle Mouse Gesture ("Hold · Aim · Release")**
  - Hold your middle mouse wheel (`300 ms` default, configurable `150–800 ms`) to spawn Pebble's circular wheel **right at your cursor**.
  - Slide toward any tool and release to launch it immediately — or return to the center Pebble hub to cancel cleanly.
  - **Normal middle-click preserved**: Quick middle-clicks still open and close browser tabs normally.
  - **Pause Pebble** toggle in the System Tray for games or 3D/CAD apps that use middle-mouse drag.
- **Floating Glass Pebble & Global Hotkey** — Keep the floating Pebble icon on screen (or hide it for pure cursor-spawn mode), reposition it across multi-monitor setups, or toggle via `Alt + Shift + Space` (customizable). Uses `WS_EX_NOACTIVATE` so Pebble never steals focus from the app you're typing in.
- **Built-In Visual Wheel Customizer** — Open **Settings & Wheel Customizer** from the System Tray (or *More Tools → Customize*) to click any slot on the circular wheel and customize its action, label, icon, and accent color — no JSON editing required.
- **Snipping Tool Control** *(12:00 — or right-click the collapsed Pebble)*
  - **Region Snip** (`ms-screenclip:`, auto-hides Pebble briefly so it never photobombs captures)
  - **Screen Record** (`Win + Shift + R`)
  - **3s Delay Snip** (animated `3 → 2 → 1` countdown right inside Pebble)
  - **Snipping Tool App** (`ms-screensketch:` for OCR text extraction, markup & history)
- **AI Assistant / Gemini Integration** *(1:30)*
  - **Left-click**: Launches or focuses your installed Google Gemini desktop app (or swap to Claude, ChatGPT, Perplexity, or any desktop app/URL in Settings).
  - **Right-click**: Opens a Spotlight-style **Ask** pill to type a prompt and paste it straight into your AI app (with a badge showing if you have a snip or text ready on your clipboard).
- **Clipboard Control** *(3:00)* — Opens native Windows Clipboard History (`Win + V`) right over your active app without stealing focus (right-click strips formatting to plain text).
- **Color Picker** *(4:30)* — Built-in magnifying-loupe eyedropper across all monitors; click any pixel to copy its `#HEX` code.
- **Emoji & GIF Picker** *(6:00)* — Opens native Windows Emoji, GIF & Symbols (`Win + .`).
- **Control Center** *(7:30)* — Opens Windows 11 Quick Settings (`Win + A`) for Wi-Fi, Bluetooth, volume & brightness.
- **Quick Note** *(9:00)* — Persistent frosted-glass floating scratchpad auto-saved to `%APPDATA%\Pebble\scratchpad.txt`.
- **More Tools Sub-Wheel** *(10:30)* — **Customize**, **AI Ask**, **Voice Typing** (`Win + H`), **Task Manager**, **Terminal**, **Calculator**, **Mute Audio**, and live **Dark Glass / Light Frost** theme toggle.

---

## Controls at a Glance

| Action | Behavior |
|---|---|
| **Hold Middle Mouse (~300 ms)** | Spawn Pebble wheel at cursor → **Aim & Release** to run (center cancels) |
| **Quick Middle Click** | Normal middle-click (browser tabs & links work untouched) |
| **Left-click Floating Pebble** | Expand / collapse the circular radial wheel |
| **Drag Floating Pebble** | Reposition anywhere across multi-monitor setups |
| **Right-click Floating Pebble** | Jump straight into Snipping Tool modes |
| **`Alt + Shift + Space`** | Global keyboard toggle (customizable in Settings) |
| **Tray → Pause Pebble** | Temporarily pause middle-mouse & hotkey triggers (great for gaming) |

---

## Visual Wheel Customizer

Right-click the **Pebble** tray icon → **Settings & Wheel Customizer...** (or click **More Tools → Customize**):

- **Wheel Customizer tab**: Click any of the 8 circular slots on the interactive wheel preview to pick:
  - **Built-in Pebble Tool** (22 built-in actions)
  - **Application / Program (`.exe`)** with a *Browse…* picker & optional arguments
  - **Website / URL**
  - **Folder in Explorer** with a *Browse…* folder picker
  - **Keyboard Shortcut** (e.g., `Win+D`, `Win+E`, `Ctrl+Shift+T`, `Alt+Tab`)
  - Customize **Label**, **Subtitle**, **Accent Color**, and **Icon** (31 vector icons), reorder slots, load **Starter Presets** (*Default*, *Developer*, *Creator*), or **Import / Export** setups as `.json`.
- **Gestures & Shortcuts tab**: Toggle Hold Middle Mouse, tune Hold Delay (`150–800 ms`), toggle *Release to Run*, change the global hotkey, and point the AI Assistant button to Gemini, Claude, ChatGPT, or any custom app.
- **Appearance & System tab**: Switch **Dark Glass / Light Frost**, show/hide the floating Pebble icon, resize the floating Pebble (`48–84 px`), pick opening animation (*Cascade*, *All at once*, *Instant*), and toggle **Launch on Windows Startup**.

---

## Build from Source

### Requirements
- Windows 11 (or Windows 10 with Clipboard History & Snipping Tool enabled)
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Development Build

```powershell
git clone https://github.com/mikey2707/Pebble.git
cd Pebble
dotnet build -c Release
.\bin\Release\net8.0-windows\Pebble.exe
```

### Build a Standalone Single-File `.exe`

```powershell
dotnet publish Pebble.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish/win-x64
```

## Project Structure

```text
Pebble/
├── .github/workflows/release.yml  # Automated Windows standalone .exe release workflow
├── Assets/                        # Custom Pebble logo PNG & multi-resolution ICO
├── Models/                        # RadialAction, WheelSlotConfig & WidgetSettings
├── Services/                      # Win32 SendInput, MiddleMouseHoldWatcher, launchers, settings, icons
├── Views/                         # MainWindow radial orb, SettingsWindow, ColorPicker, QuickNote, Ask bar
├── App.xaml / App.xaml.cs         # Single-instance guard & System Tray integration
├── Pebble.csproj                  # .NET 8 Windows WPF project file
└── Launch-Pebble.cmd              # Quick local Release launcher
```

## License

[MIT](LICENSE)
