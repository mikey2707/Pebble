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
  <a href="#customize-without-coding">Customize Apps</a>
  ·
  <a href="#build-from-source">Build from Source</a>
</p>

---

## Download & Run (No Install Required)

1. Go to [**Releases**](https://github.com/mikey2707/Pebble/releases/latest) and download **`Pebble-win-x64.exe`**.
2. Double-click `Pebble-win-x64.exe` — it is a standalone portable executable (no `.NET` runtime installation required).
3. Right-click the **Pebble** icon in your System Tray anytime to toggle **Dark Glass / Light Frost**, enable **Launch on Windows Startup**, or customize your apps.

> **Note:** Because Pebble is an unsigned indie executable, Windows SmartScreen may show a one-time *"Windows protected your PC"* prompt — click **More info → Run anyway**, or build directly from source below.

---

## Features

- **Floating Glass Pebble** — Floats cleanly anywhere across your monitors, remembers its position, fades softly when idle, and uses `WS_EX_NOACTIVATE` so it never steals focus from the app you're typing in.
- **Global Hotkey** — Press `Alt + Shift + Space` from anywhere to toggle the radial wheel open or closed (customizable in `settings.json`).
- **Snipping Tool Control** *(12:00 — or right-click the collapsed Pebble)*
  - **Region Snip** (`ms-screenclip:`, automatically hides Pebble briefly so it never appears in captures)
  - **Screen Record** (`Win + Shift + R`)
  - **3s Delay Snip** (animated `3 → 2 → 1` countdown right inside Pebble)
  - **Snipping Tool App** (`ms-screensketch:` for OCR text extraction, markup & history)
  - *Tip: Right-click the Snipping Tool icon on the main wheel for an instant region snip.*
- **AI Assistant / Gemini Integration** *(1:30)*
  - **Left-click**: Launches or focuses your installed Google Gemini desktop app (falls back to `gemini.google.com`, or any custom AI app/URL you configure).
  - **Right-click**: Opens a Spotlight-style **Ask** pill to type a prompt and paste it straight into your AI app (with a badge showing if you have a snip or text ready on your clipboard).
- **Clipboard Control** *(3:00)*
  - **Left-click**: Opens native Windows Clipboard History (`Win + V`) directly over your active app without stealing focus.
  - **Right-click**: Strips formatting from clipboard text (Plain Text mode).
- **Color Picker** *(4:30)* — Built-in magnifying-loupe eyedropper across all monitors; click any pixel to copy its `#HEX` code.
- **Emoji & GIF Picker** *(6:00)* — Opens native Windows Emoji, GIF & Symbols (`Win + .`).
- **Control Center** *(7:30)* — Opens Windows 11 Quick Settings (`Win + A`) for Wi-Fi, Bluetooth, volume & brightness.
- **Quick Note** *(9:00)* — Persistent frosted-glass floating scratchpad auto-saved to `%APPDATA%\Pebble\scratchpad.txt`.
- **More Tools Sub-Wheel** *(10:30)* — **AI Ask**, **Voice Typing** (`Win + H`), **Task Manager**, **Terminal**, **Calculator**, **Mute Audio**, **Lock PC**, and live **Dark Glass / Light Frost** theme toggle.

---

## Controls at a Glance

| Action | Behavior |
|---|---|
| **Left-click Pebble** | Expand / collapse the circular radial wheel |
| **Drag Pebble** | Reposition anywhere across multi-monitor setups |
| **Right-click collapsed Pebble** | Jump straight into Snipping Tool modes |
| **`Alt + Shift + Space`** | Global toggle from any app |
| **Click outside wheel / Center hub** | Collapse wheel (or return to main wheel from a sub-wheel) |

---

## Customize Without Coding

Right-click the **Pebble** tray icon → **Customize Settings (JSON)...** to open `%APPDATA%\Pebble\settings.json`, edit it, then click **Reload Settings** from the tray menu (no restart needed).

You can customize:
- **Global hotkey**: `HotkeyModifiers` (`"Alt+Shift"`, `"Ctrl+Alt"`, etc.) and `HotkeyKey` (`"Space"`, `"P"`, etc.)
- **AI assistant app**: Change `AiAppName`, `AiAppPath`, and `AiWebUrl` to swap Gemini for ChatGPT, Claude, Perplexity, or any desktop/web app
- **Utility targets**: `TerminalCommand` and `CalculatorCommand`
- **Remap any wheel slot** via `CustomSlots` (valid IDs: `main-snip`, `main-gemini`, `main-clipboard`, `main-color`, `main-emoji`, `main-quicksettings`, `main-note`, `main-tools`, `tool-terminal`, `tool-calc`, etc.):

```json
{
  "HotkeyModifiers": "Ctrl+Alt",
  "HotkeyKey": "Space",
  "AiAppName": "Claude",
  "AiAppPath": "%LOCALAPPDATA%\\AnthropicClaude\\claude.exe",
  "AiWebUrl": "https://claude.ai",
  "CustomSlots": [
    {
      "SlotId": "tool-calc",
      "Title": "VS Code",
      "Subtitle": "Open editor",
      "Command": "code",
      "AccentHex": "#38BDF8"
    }
  ]
}
```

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

### Want to Add Custom Tools or Icons in Code?
- **Wheel layout & actions**: `GetActionsForMode()` in `Views/MainWindow.xaml.cs`
- **App launchers & hotkeys**: `Services/ToolLauncher.cs` and `Services/NativeInput.cs`
- **Vector SVG icons**: `Services/Icons.cs`

## Project Structure

```text
Pebble/
├── .github/workflows/release.yml  # Automated Windows standalone .exe release workflow
├── Assets/                        # Custom Pebble logo PNG & multi-resolution ICO
├── Models/                        # RadialAction & customizable WidgetSettings models
├── Services/                      # Win32 SendInput, global hotkey, launchers, settings, icons
├── Views/                         # MainWindow radial orb, ColorPicker, QuickNote, Ask bar
├── App.xaml / App.xaml.cs         # Single-instance guard & System Tray integration
├── Pebble.csproj                  # .NET 8 Windows WPF project file
└── Launch-Pebble.cmd              # Quick local Release launcher
```

## License

[MIT](LICENSE)
