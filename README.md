<p align="center">
  <img src="Assets/pebble-logo.png" alt="Pebble Logo" width="128" />
</p>

<h1 align="center">Pebble</h1>

<p align="center">
  A lightweight, macOS-inspired circular floating utility widget for Windows 11 built in native <strong>.NET 8 WPF</strong>.
</p>

---

## Features

- **Floating Glass Pebble** — Floats cleanly anywhere across your monitors, remembers its position, fades softly when idle, and uses `WS_EX_NOACTIVATE` so it never steals focus from the app you're typing in.
- **Global Hotkey** — Press `Alt + Shift + Space` from anywhere to toggle the radial wheel open or closed (falls back to `Ctrl + Alt + Space` if unavailable).
- **Snipping Tool Control** *(12:00 — or right-click the collapsed Pebble)*
  - **Region Snip** (`ms-screenclip:`, automatically hides Pebble briefly so it never appears in captures)
  - **Screen Record** (`Win + Shift + R`)
  - **3s Delay Snip** (animated `3 → 2 → 1` countdown right inside Pebble)
  - **Snipping Tool App** (`ms-screensketch:` for OCR text extraction, markup & history)
  - *Tip: Right-click the Snipping Tool icon on the main wheel for an instant region snip.*
- **Gemini Desktop Integration** *(1:30)*
  - **Left-click**: Launches or brings forward the installed Google Gemini desktop app (falls back to `gemini.google.com`).
  - **Right-click**: Opens a Spotlight-style **Ask Gemini** pill to type a prompt and paste it straight into Gemini (with a badge showing if you have a snip or text ready on your clipboard).
- **Clipboard Control** *(3:00)*
  - **Left-click**: Opens native Windows Clipboard History (`Win + V`) directly over your active app without stealing focus.
  - **Right-click**: Strips formatting from clipboard text (Plain Text mode).
- **Color Picker** *(4:30)* — Built-in magnifying-loupe eyedropper across all monitors; click any pixel to copy its `#HEX` code.
- **Emoji & GIF Picker** *(6:00)* — Opens native Windows Emoji, GIF & Symbols (`Win + .`).
- **Control Center** *(7:30)* — Opens Windows 11 Quick Settings (`Win + A`) for Wi-Fi, Bluetooth, volume & brightness.
- **Quick Note** *(9:00)* — Persistent frosted-glass floating scratchpad auto-saved to `%APPDATA%\Pebble\scratchpad.txt`.
- **More Tools Sub-Wheel** *(10:30)* — **Gemini Ask**, **Voice Typing** (`Win + H`), **Task Manager**, **Terminal**, **Calculator**, **Mute Audio**, **Lock PC**, and live **Dark Glass / Light Frost** theme toggle.
- **System Tray Icon** — Show/hide Pebble, reset position, toggle Dark/Light theme, toggle idle fade, or enable **Launch on Windows Startup**.

## Controls at a Glance

| Action | Behavior |
|---|---|
| **Left-click Pebble** | Expand / collapse the circular radial wheel |
| **Drag Pebble** | Reposition anywhere across multi-monitor setups |
| **Right-click collapsed Pebble** | Jump straight into Snipping Tool modes |
| **`Alt + Shift + Space`** | Global toggle from any app |
| **Click outside wheel / Center hub** | Collapse wheel (or return to main wheel from a sub-wheel) |

## Requirements

- Windows 11 (or Windows 10 with Clipboard History & Snipping Tool enabled)
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## Build & Run

```powershell
git clone https://github.com/<your-username>/Pebble.git
cd Pebble
dotnet build -c Release
.\bin\Release\net8.0-windows\Pebble.exe
```

Or double-click `Launch-Pebble.cmd` after building.

## Project Structure

```text
Pebble/
├── Assets/                  # Custom Pebble logo PNG & multi-resolution ICO
├── Models/                  # RadialAction & persistent WidgetSettings models
├── Services/                # Win32 SendInput, global hotkey, launchers, settings, vector icons
├── Views/                   # MainWindow radial orb, ColorPicker, QuickNote, GeminiAsk windows
├── App.xaml / App.xaml.cs   # Single-instance guard & System Tray integration
├── Pebble.csproj            # .NET 8 Windows WPF project file
└── Launch-Pebble.cmd        # Quick Release launcher script
```

## License

[MIT](LICENSE)
