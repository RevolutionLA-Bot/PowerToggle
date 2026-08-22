<#
.SYNOPSIS
    PowerToggle Installation Script
.DESCRIPTION
    Installs PowerToggle to %LOCALAPPDATA%\PowerToggle, creates startup shortcut,
    and launches the application. No administrator privileges required.
.NOTES
    Run:  Right-click -> Run with PowerShell
    Or:   powershell -ExecutionPolicy Bypass -File install.ps1
#>

$ErrorActionPreference = "Stop"
$InstallerDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$InstallDir = "$env:LOCALAPPDATA\PowerToggle"
$StartupDir = [Environment]::GetFolderPath("Startup")
$ShortcutPath = "$StartupDir\PowerToggle.lnk"

function Write-Step($msg) { Write-Host "[*] $msg" -ForegroundColor Cyan }
function Write-Ok($msg)   { Write-Host "[+] $msg" -ForegroundColor Green }
function Write-Warn($msg)  { Write-Host "[!] $msg" -ForegroundColor Yellow }
function Write-Err($msg)   { Write-Host "[-] $msg" -ForegroundColor Red }

Write-Host ""
Write-Host "  ================================" -ForegroundColor Magenta
Write-Host "    PowerToggle Installer v1.0" -ForegroundColor Magenta
Write-Host "  ================================" -ForegroundColor Magenta
Write-Host ""

# ============================================================
# Step 1: Check .NET Framework 4.5+
# ============================================================
Write-Step "Checking .NET Framework..."

$netKey = "HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full"
$netRelease = (Get-ItemProperty $netKey -Name Release -ErrorAction SilentlyContinue).Release

if ($netRelease -ge 378389) {
    $netVersion = switch ($netRelease) {
        { $_ -ge 533320 } { "4.8.1"; break }
        { $_ -ge 528040 } { "4.8"; break }
        { $_ -ge 461808 } { "4.7.2"; break }
        { $_ -ge 394802 } { "4.6.2"; break }
        { $_ -ge 379893 } { "4.5.2"; break }
        { $_ -ge 378389 } { "4.5"; break }
        default { "4.5+" }
    }
    Write-Ok ".NET Framework $netVersion detected"
} else {
    Write-Err ".NET Framework 4.5+ is required but not found."
    Write-Host ""
    Write-Host "    Please download and install .NET Framework 4.8 from:" -ForegroundColor White
    Write-Host "    https://dotnet.microsoft.com/download/dotnet-framework" -ForegroundColor White
    Write-Host ""
    Read-Host "Press Enter to exit"
    exit 1
}

# ============================================================
# Step 2: Check Windows version (Win10 1709+ for overlay API)
# ============================================================
Write-Step "Checking Windows version..."

$osInfo = Get-CimInstance Win32_OperatingSystem
$buildNumber = [int]($osInfo.BuildNumber)

if ($buildNumber -ge 16299) {
    Write-Ok "Windows Build $buildNumber (overlay API supported)"
} elseif ($buildNumber -ge 10240) {
    Write-Warn "Windows Build $buildNumber (overlay API not available, basic mode only)"
} else {
    Write-Warn "Older Windows detected. PowerToggle may not work correctly."
}

$manufacturer = (Get-CimInstance Win32_ComputerSystem).Manufacturer
if ($manufacturer -match "LENOVO|Lenovo") {
    Write-Ok "Lenovo detected - ITS guard will be enabled"
}

# ============================================================
# Step 3: Stop running instance
# ============================================================
Write-Step "Stopping existing instance..."

$existing = Get-Process PowerToggle -ErrorAction SilentlyContinue
if ($existing) {
    $existing | Stop-Process -Force
    Start-Sleep -Milliseconds 500
    Write-Ok "Stopped existing instance"
} else {
    Write-Ok "No existing instance running"
}

# ============================================================
# Step 4: Install files
# ============================================================
Write-Step "Installing to $InstallDir ..."

if (!(Test-Path $InstallDir)) {
    New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null
}

# Copy executable
$exeSrc = Join-Path $InstallerDir "PowerToggle.exe"
if (Test-Path $exeSrc) {
    Copy-Item $exeSrc "$InstallDir\PowerToggle.exe" -Force
    Write-Ok "Installed PowerToggle.exe"
} else {
    Write-Err "PowerToggle.exe not found in installer directory!"
    Write-Host "    Expected: $exeSrc" -ForegroundColor White
    Read-Host "Press Enter to exit"
    exit 1
}

# Copy icon files if present (optional - app generates icons from code)
$iconSrc = Join-Path $InstallerDir "icons"
if (Test-Path $iconSrc) {
    Copy-Item "$iconSrc\*" $InstallDir -Force -ErrorAction SilentlyContinue
    Write-Ok "Copied icon files"
}

# ============================================================
# Step 5: Remove old config (fresh install gets fresh schemes)
# ============================================================
$configFile = "$InstallDir\PowerToggle.ini"
if (Test-Path $configFile) {
    Write-Step "Found existing config - keeping current settings"
} else {
    Write-Ok "First install - will auto-create power schemes on first run"
}

# ============================================================
# Step 6: Create startup shortcut
# ============================================================
Write-Step "Creating startup shortcut..."

try {
    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut($ShortcutPath)
    $shortcut.TargetPath = "$InstallDir\PowerToggle.exe"
    $shortcut.WorkingDirectory = $InstallDir
    $shortcut.Description = "PowerToggle - Power Mode Switcher"
    $shortcut.WindowStyle = 1
    $shortcut.Save()
    Write-Ok "Startup shortcut created: $ShortcutPath"
} catch {
    Write-Warn "Could not create startup shortcut: $_"
}

# ============================================================
# Step 7: Launch
# ============================================================
Write-Step "Launching PowerToggle..."

Start-Process "$InstallDir\PowerToggle.exe"
Start-Sleep -Seconds 2

$running = Get-Process PowerToggle -ErrorAction SilentlyContinue
if ($running) {
    Write-Ok "PowerToggle is running (PID: $($running.Id))"
} else {
    Write-Warn "PowerToggle may have failed to start."
    Write-Host "    Try running manually: $InstallDir\PowerToggle.exe" -ForegroundColor White
}

# ============================================================
# Done
# ============================================================
Write-Host ""
Write-Ok "Installation complete!"
Write-Host ""
Write-Host "  Usage:" -ForegroundColor White
Write-Host "    Left-click tray icon  = Switch power mode" -ForegroundColor Gray
Write-Host "    Right-click tray icon = Menu (settings, exit)" -ForegroundColor Gray
Write-Host ""
Write-Host "  Installed to: $InstallDir" -ForegroundColor Gray
Write-Host "  Auto-start:   $ShortcutPath" -ForegroundColor Gray
Write-Host ""
Write-Host "  To uninstall: Run uninstall.ps1" -ForegroundColor Gray
Write-Host ""
Read-Host "Press Enter to close"
