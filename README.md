# PowerToggle

A lightweight Windows system tray tool for one-click switching between **High Performance** and **Power Saver** modes.

No bloat. No installer wizard. No admin required. Just a tray icon — left-click to switch, right-click for menu.

## Features

- **One-click switching** — Left-click the tray icon to toggle between High Performance and Power Saver
- **Auto-creates power plans** — First run automatically creates optimized power schemes (no manual setup)
- **Forces screen brightness** — Uses WMI to directly set display brightness, bypassing Windows slider overrides
- **Power mode sync** — Syncs the Windows 10/11 power mode slider (Best Performance / Best Power Efficiency)
- **Lenovo ITS guard** — Auto-detects Lenovo laptops and kills the Intelligent Thermal Solution process that overrides power settings
- **Auto-resume** — Automatically switches back to High Performance after system wake/sleep
- **Configurable brightness** — Right-click tray icon -> Brightness Settings to customize
- **Code-drawn icons** — No external icon files needed, everything is self-contained in the .exe
- **Single file** — One 22KB .exe, zero dependencies beyond .NET Framework

## Screenshot

```
  System Tray:
  
  ┌─────────┐  High Performance (orange bolt icon)
  │  ⚡     │  → Brightness 100%, CPU 100%, Never sleep
  └─────────┘
  
  ┌─────────┐  Power Saver (green leaf icon)
  │  🍃     │  → Brightness 40%, CPU 5%, 30min sleep
  └─────────┘
  
  Right-click menu:
  ┌──────────────────────────┐
  │ Current: High Performance │
  │──────────────────────────│
  │ Switch Mode              │
  │──────────────────────────│
  │ Brightness Settings   ▶  │
  │──────────────────────────│
  │ About PowerToggle        │
  │ Exit                     │
  └──────────────────────────┘
```

## System Requirements

| Requirement | Details |
|:------------|:--------|
| **OS** | Windows 10 (1709+) or Windows 11 |
| **Runtime** | .NET Framework 4.5+ (pre-installed on Windows 10 1903+) |
| **Privileges** | No administrator required (installs to `%LOCALAPPDATA%`) |

> On Windows 10 versions older than 1709, the power mode overlay sync feature is unavailable, but power plan switching and brightness control still work.

## Quick Start

### Option A: Download Release (Recommended)

1. Download `PowerToggle-x.x.x.zip` from the [Releases page](../../releases)
2. Extract the zip file
3. **Right-click `install.ps1`** -> **Run with PowerShell**
4. Done! The tray icon appears immediately

### Option B: Manual Install

1. Download `PowerToggle.exe` from the latest release
2. Place it anywhere (e.g., `%LOCALAPPDATA%\PowerToggle\`)
3. Double-click to run
4. (Optional) Create a shortcut in your Startup folder for auto-start

## Usage

| Action | Result |
|:-------|:-------|
| **Left-click** tray icon | Switch between High Performance and Power Saver |
| **Right-click** tray icon | Open menu |
| **Switch Mode** (menu) | Same as left-click |
| **Brightness Settings** (menu) | Customize brightness for each mode |
| **Exit** (menu) | Close PowerToggle |

### What happens when you switch

**To High Performance:**
1. Activates the High Performance power plan (CPU 100%, never sleep)
2. Sets Windows power mode slider to "Best Performance"
3. Forces screen brightness to configured value (default: 100%)

**To Power Saver:**
1. Activates the Power Saver power plan (CPU 5%, 30min sleep)
2. Sets Windows power mode slider to "Best Power Efficiency"
3. Forces screen brightness to configured value (default: 40%)

## Configuration

PowerToggle creates a `PowerToggle.ini` file in its install directory on first run:

```ini
# PowerToggle Configuration
# Auto-generated - you can edit brightness values

[Schemes]
HighPerfScheme=xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx
PowerSaverScheme=xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx

[Settings]
# Screen brightness percentage (0-100)
HighBrightness=100
SaverBrightness=40
```

- **Schemes**: Auto-generated GUIDs — don't edit unless you know what you're doing
- **Brightness**: Edit and restart PowerToggle to apply, or use the right-click menu

## How It Works

### Power Plan Creation
On first run, PowerToggle uses `powercfg /duplicatescheme` to clone the built-in High Performance and Power Saver plans, then configures them with optimized settings. The resulting scheme GUIDs are saved to `PowerToggle.ini`.

### Brightness Control
Windows 11's manual brightness slider can override power plan brightness settings. PowerToggle uses the WMI `WmiSetBrightness` method to directly control display brightness at the hardware level, ensuring the brightness always matches the selected mode.

### Power Mode Overlay
The Windows 10/11 Settings > System > Power page has a "Power Mode" dropdown (Best Performance / Balanced / Best Power Efficiency). PowerToggle syncs this via the `PowerSetActiveOverlayScheme` API.

### Lenovo ITS Guard
Lenovo's Intelligent Thermal Solution (`ITSPowerMode.exe`) aggressively overrides power settings every few seconds. On Lenovo laptops, PowerToggle automatically kills this process every 3 seconds to prevent conflicts. This is auto-detected via WMI — no configuration needed.

### System Resume
When the system wakes from sleep, PowerToggle automatically switches back to High Performance mode after a 2-second delay.

## FAQ

**Q: Does it work on non-Lenovo laptops?**
A: Yes. The Lenovo ITS guard is auto-detected and only activated on Lenovo machines. All other features work on any Windows 10/11 PC.

**Q: Why doesn't the Windows "Energy Saver" toggle turn on?**
A: The Windows 11 Energy Saver toggle (in Quick Settings) is controlled by an internal kernel mechanism with no public API. PowerToggle controls the power plan, power mode slider, and brightness — which achieves the same practical effect. On battery power, the Energy Saver toggle will auto-activate because the power saver plan sets the battery threshold to 100%.

**Q: Can I use my own power plans?**
A: Yes. Edit `PowerToggle.ini` and replace the scheme GUIDs with your own. Run `powercfg /list` to see available scheme GUIDs.

**Q: Where are the power plans stored?**
A: They're stored in the Windows power configuration database, managed by `powercfg`. Uninstalling PowerToggle doesn't delete them — you can delete them manually with `powercfg /delete <GUID>` or use the uninstall script.

**Q: Is administrator access required?**
A: No. PowerToggle installs to `%LOCALAPPDATA%\PowerToggle` and creates power plans using `powercfg`, which works without elevation for the current user.

**Q: How much memory does it use?**
A: Approximately 15-25 MB RAM. The polling timer runs every 3 seconds.

**Q: Can I change the polling interval?**
A: Not currently exposed in the UI. Edit the source code and recompile if needed.

## Known Limitations

- The Windows 11 "Energy Saver" Quick Settings toggle cannot be controlled programmatically (no public API)
- The power mode overlay sync requires Windows 10 1709+ (older versions: basic mode only)
- On desktop PCs without a battery, the Energy Saver threshold has no effect
- Brightness control requires a monitor that supports WMI brightness methods (most laptops do; some external monitors don't)

## Build from Source

### Prerequisites
- .NET Framework 4.0+ (csc.exe)
- Windows 10/11

### Compile
```batch
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe ^
    /target:winexe ^
    /reference:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Windows.Forms.dll" ^
    /reference:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Drawing.dll" ^
    /reference:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Management.dll" ^
    /out:PowerToggle.exe ^
    src\PowerToggle.cs
```

No NuGet packages. No build tools. Just `csc.exe`.

## Project Structure

```
PowerToggle/
├── README.md                # This file
├── LICENSE                  # MIT License
├── .gitignore
├── src/
│   └── PowerToggle.cs       # Main source code (single file)
├── scripts/
│   ├── install.ps1          # Installation script
│   └── uninstall.ps1        # Uninstallation script
└── release/
    ├── PowerToggle.exe      # Pre-built executable
    ├── install.ps1          # Installer (bundled)
    └── uninstall.ps1        # Uninstaller (bundled)
```

## Uninstall

1. Run `uninstall.ps1` (right-click -> Run with PowerShell)
2. Choose whether to delete the power schemes
3. Done

Or manually:
- Stop the process (right-click tray icon -> Exit)
- Delete `%LOCALAPPDATA%\PowerToggle\`
- Delete the startup shortcut (`%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\PowerToggle.lnk`)
- Optionally: `powercfg /delete <scheme-GUID>`

## Contributing

This is a single-file C# project. Fork it, modify `PowerToggle.cs`, and recompile with `csc.exe`. PRs welcome!

Ideas for contribution:
- System tray icon animations
- Custom hotkey support
- Auto-switch based on AC/battery power source
- Localization (currently English)
- Auto-switch based on running applications

## License

[MIT License](LICENSE) - feel free to use, modify, and distribute.

---

Made with care for people who want their Windows laptop to just work.
