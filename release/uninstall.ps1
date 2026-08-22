<#
.SYNOPSIS
    PowerToggle Uninstallation Script
.DESCRIPTION
    Stops PowerToggle, removes startup shortcut, deletes install directory,
    and optionally removes the power schemes it created.
.NOTES
    Run:  Right-click -> Run with PowerShell
    Or:   powershell -ExecutionPolicy Bypass -File uninstall.ps1
#>

$ErrorActionPreference = "Stop"
$InstallDir = "$env:LOCALAPPDATA\PowerToggle"
$StartupDir = [Environment]::GetFolderPath("Startup")
$ShortcutPath = "$StartupDir\PowerToggle.lnk"
$ConfigFile = "$InstallDir\PowerToggle.ini"

function Write-Step($msg) { Write-Host "[*] $msg" -ForegroundColor Cyan }
function Write-Ok($msg)   { Write-Host "[+] $msg" -ForegroundColor Green }
function Write-Warn($msg)  { Write-Host "[!] $msg" -ForegroundColor Yellow }

Write-Host ""
Write-Host "  ================================" -ForegroundColor Magenta
Write-Host "   PowerToggle Uninstaller v1.0" -ForegroundColor Magenta
Write-Host "  ================================" -ForegroundColor Magenta
Write-Host ""

# ============================================================
# Step 1: Stop process
# ============================================================
Write-Step "Stopping PowerToggle..."

$proc = Get-Process PowerToggle -ErrorAction SilentlyContinue
if ($proc) {
    $proc | Stop-Process -Force
    Start-Sleep -Milliseconds 500
    Write-Ok "PowerToggle stopped"
} else {
    Write-Ok "PowerToggle not running"
}

# ============================================================
# Step 2: Read config to get scheme GUIDs (for optional cleanup)
# ============================================================
$highGuid = $null
$saverGuid = $null

if (Test-Path $ConfigFile) {
    foreach ($line in Get-Content $ConfigFile) {
        if ($line -match "HighPerfScheme=(.+)") { $highGuid = $matches[1].Trim() }
        if ($line -match "PowerSaverScheme=(.+)") { $saverGuid = $matches[1].Trim() }
    }
}

# ============================================================
# Step 3: Remove startup shortcut
# ============================================================
Write-Step "Removing startup shortcut..."

if (Test-Path $ShortcutPath) {
    Remove-Item $ShortcutPath -Force
    Write-Ok "Startup shortcut removed"
} else {
    Write-Ok "No startup shortcut found"
}

# ============================================================
# Step 4: Delete install directory
# ============================================================
Write-Step "Removing install directory..."

if (Test-Path $InstallDir) {
    Remove-Item $InstallDir -Recurse -Force
    Write-Ok "Install directory removed: $InstallDir"
} else {
    Write-Ok "Install directory not found"
}

# ============================================================
# Step 5: Optionally delete power schemes
# ============================================================
if ($highGuid -or $saverGuid) {
    Write-Host ""
    $choice = Read-Host "Delete the power schemes created by PowerToggle? (y/N)"

    if ($choice -eq "y" -or $choice -eq "Y") {
        # Switch to Balanced first (don't leave system without active scheme)
        Write-Step "Switching to Balanced power scheme..."
        powercfg /setactive 381b4222-f694-41f0-9685-ff5bb260df2e 2>$null
        Start-Sleep -Milliseconds 500

        if ($highGuid) {
            Write-Step "Deleting High Performance scheme ($highGuid)..."
            powercfg /delete $highGuid 2>$null
            Write-Ok "Deleted High Performance scheme"
        }

        if ($saverGuid) {
            Write-Step "Deleting Power Saver scheme ($saverGuid)..."
            powercfg /delete $saverGuid 2>$null
            Write-Ok "Deleted Power Saver scheme"
        }
    } else {
        Write-Ok "Power schemes retained (you can delete them later via powercfg /delete)"
    }
}

# ============================================================
# Done
# ============================================================
Write-Host ""
Write-Ok "Uninstallation complete!"
Write-Host ""
Read-Host "Press Enter to close"
