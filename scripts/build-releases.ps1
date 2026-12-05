param(
    [string]$Version = "2.0.0",
    [string]$OutDir = "dist"
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
Push-Location $repoRoot

try {
    $distRoot = Join-Path $repoRoot $OutDir
    if (Test-Path $distRoot) { Remove-Item $distRoot -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $distRoot | Out-Null

    $proj = Join-Path $repoRoot "src\Nusantara.Desktop\Nusantara.Desktop.csproj"
    $targets = @(
        @{ Rid = "win-x64";   Ext = "zip" },
        @{ Rid = "linux-x64"; Ext = "tar.gz" },
        @{ Rid = "osx-arm64"; Ext = "tar.gz" },
        @{ Rid = "osx-x64";   Ext = "tar.gz" }
    )

    foreach ($t in $targets) {
        $rid = $t.Rid
        $stageDir = Join-Path $distRoot "stage-$rid"
        $pkgName = "Nusantara-Tides-of-JagatRaya-v$Version-$rid"
        $pkgDir = Join-Path $stageDir $pkgName

        Write-Host "`n=== Publishing $rid (Self-Contained .NET 10) ===" -ForegroundColor Cyan
        dotnet publish $proj -c Release -r $rid --self-contained true -p:PublishReadyToRun=false -p:DebugType=None -p:DebugSymbols=false -o $pkgDir
        if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed for $rid" }

        # Copy README & LICENSE into package
        Copy-Item (Join-Path $repoRoot "README.md") $pkgDir -Force
        Copy-Item (Join-Path $repoRoot "README.id.md") $pkgDir -Force
        Copy-Item (Join-Path $repoRoot "LICENSE") $pkgDir -Force

        if ($rid -eq "win-x64") {
            # Add Windows 1-Click Installer & Uninstaller Scripts (Start Menu + Desktop Shortcut!)
            @'
@echo off
title Installer — Nusantara: Tides of Jagat Raya (Syubadubin Studios)
powershell -ExecutionPolicy Bypass -File "%~dp0Install-Nusantara.ps1"
pause
'@ | Set-Content -Encoding UTF8 (Join-Path $pkgDir "Install-Nusantara.cmd")

            @'
$ErrorActionPreference = "Stop"
$appName = "Nusantara - Tides of Jagat Raya"
$installDir = Join-Path $env:LOCALAPPDATA "SyubadubinStudios\Nusantara-Tides-of-JagatRaya"
$srcDir = Split-Path -Parent $MyInvocation.MyCommand.Path

Write-Host "==========================================================" -ForegroundColor Yellow
Write-Host "  NUSANTARA: TIDES OF JAGAT RAYA — WINDOWS INSTALLER" -ForegroundColor Yellow
Write-Host "  Dibuat oleh Ariana Mischa Fadhila - Syubadubin Studios" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Yellow
Write-Host "Installing to: $installDir"

New-Item -ItemType Directory -Force -Path $installDir | Out-Null
robocopy $srcDir $installDir /E /NFL /NDL /NJH /NJS /R:2 /W:1 | Out-Null

$exePath = Join-Path $installDir "Nusantara.Desktop.exe"
$wsh = New-Object -ComObject WScript.Shell

# Desktop Shortcut
$deskPath = Join-Path ([Environment]::GetFolderPath("Desktop")) "$appName.lnk"
$sc1 = $wsh.CreateShortcut($deskPath)
$sc1.TargetPath = $exePath
$sc1.WorkingDirectory = $installDir
$sc1.Description = "Nusantara: Tides of Jagat Raya — Syubadubin Studios"
$sc1.Save()

# Start Menu Shortcut
$startDir = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\Syubadubin Studios"
New-Item -ItemType Directory -Force -Path $startDir | Out-Null
$sc2 = $wsh.CreateShortcut((Join-Path $startDir "$appName.lnk"))
$sc2.TargetPath = $exePath
$sc2.WorkingDirectory = $installDir
$sc2.Description = "Nusantara: Tides of Jagat Raya — Syubadubin Studios"
$sc2.Save()

Write-Host "`nInstallation complete! Shortcuts created on Desktop and Start Menu." -ForegroundColor Green
$launch = Read-Host "Launch Nusantara: Tides of Jagat Raya now? (Y/n)"
if ($launch -ne "n" -and $launch -ne "N") {
    Start-Process -FilePath $exePath -WorkingDirectory $installDir
}
'@ | Set-Content -Encoding UTF8 (Join-Path $pkgDir "Install-Nusantara.ps1")

            @'
$installDir = Join-Path $env:LOCALAPPDATA "SyubadubinStudios\Nusantara-Tides-of-JagatRaya"
Remove-Item (Join-Path ([Environment]::GetFolderPath("Desktop")) "Nusantara - Tides of Jagat Raya.lnk") -Force -ErrorAction SilentlyContinue
Remove-Item (Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\Syubadubin Studios") -Recurse -Force -ErrorAction SilentlyContinue
if (Test-Path $installDir) { Remove-Item $installDir -Recurse -Force }
Write-Host "Uninstalled Nusantara: Tides of Jagat Raya cleanly." -ForegroundColor Green
'@ | Set-Content -Encoding UTF8 (Join-Path $pkgDir "Uninstall-Nusantara.ps1")

            $zipPath = Join-Path $distRoot "$pkgName.zip"
            Compress-Archive -Path $pkgDir -DestinationPath $zipPath -CompressionLevel Optimal -Force
            Write-Host "Created: $zipPath" -ForegroundColor Green
        }
        elseif ($rid -eq "linux-x64") {
            # Add Linux FreeDesktop installer script
            @'
#!/usr/bin/env bash
set -e
APP_DIR="$HOME/.local/share/nusantara-jagat-raya"
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
echo "Installing Nusantara: Tides of Jagat Raya (Syubadubin Studios) to $APP_DIR ..."
mkdir -p "$APP_DIR" "$HOME/.local/share/applications" "$HOME/.local/bin"
cp -r "$SCRIPT_DIR/"* "$APP_DIR/"
chmod +x "$APP_DIR/Nusantara.Desktop"
ln -sf "$APP_DIR/Nusantara.Desktop" "$HOME/.local/bin/nusantara-jagat-raya"

cat > "$HOME/.local/share/applications/nusantara-jagat-raya.desktop" <<EOF
[Desktop Entry]
Name=Nusantara: Tides of Jagat Raya
Comment=Epic 2D RTS inspired by Warcraft II — Syubadubin Studios
Exec=$APP_DIR/Nusantara.Desktop
Path=$APP_DIR
Icon=$APP_DIR/assets/art/emblems/surya_nusantara.png
Terminal=false
Type=Application
Categories=Game;StrategyGame;
EOF
echo "Installed! Launch from your application menu or run: nusantara-jagat-raya"
'@ | Set-Content -NoNewline (Join-Path $pkgDir "install-linux.sh")

            $tarPath = Join-Path $distRoot "$pkgName.tar.gz"
            tar -czf $tarPath -C $stageDir $pkgName
            Write-Host "Created: $tarPath" -ForegroundColor Green
        }
        else {
            # macOS (osx-arm64 & osx-x64): Create macOS launcher + .app bundle installer script!
            @'
#!/usr/bin/env bash
set -e
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
APP_BUNDLE="$HOME/Applications/Nusantara Tides of Jagat Raya.app"
echo "Installing Nusantara: Tides of Jagat Raya (.app bundle) to $APP_BUNDLE ..."
mkdir -p "$APP_BUNDLE/Contents/MacOS" "$APP_BUNDLE/Contents/Resources"
cp -R "$SCRIPT_DIR/"* "$APP_BUNDLE/Contents/MacOS/"
chmod +x "$APP_BUNDLE/Contents/MacOS/Nusantara.Desktop"

cat > "$APP_BUNDLE/Contents/Info.plist" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key><string>Nusantara Tides of Jagat Raya</string>
    <key>CFBundleDisplayName</key><string>Nusantara: Tides of Jagat Raya</string>
    <key>CFBundleIdentifier</key><string>com.syubadubinstudios.nusantarajagatraya</string>
    <key>CFBundleVersion</key><string>2.0.0</string>
    <key>CFBundleExecutable</key><string>Nusantara.Desktop</string>
    <key>CFBundlePackageType</key><string>APPL</string>
    <key>NSHighResolutionCapable</key><true/>
</dict>
</plist>
EOF
echo "Installed! Open from ~/Applications/Nusantara Tides of Jagat Raya.app"
'@ | Set-Content -NoNewline (Join-Path $pkgDir "install-macos.sh")

            $tarPath = Join-Path $distRoot "$pkgName.tar.gz"
            tar -czf $tarPath -C $stageDir $pkgName
            Write-Host "Created: $tarPath" -ForegroundColor Green
        }

        Remove-Item $stageDir -Recurse -Force
    }

    # Generate SHA256SUMS.txt for release integrity verification
    $checksumFile = Join-Path $distRoot "SHA256SUMS.txt"
    Get-ChildItem $distRoot -File | Where-Object { $_.Name -ne "SHA256SUMS.txt" } | ForEach-Object {
        $hash = (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        "$hash  $($_.Name)"
    } | Set-Content -Encoding UTF8 $checksumFile

    Write-Host "`n=== Release Artifacts Ready ===" -ForegroundColor Yellow
    Get-ChildItem $distRoot -File | Select-Object Name, @{N='MB';E={[Math]::Round($_.Length/1MB,2)}} | Format-Table -AutoSize
}
finally {
    Pop-Location
}
