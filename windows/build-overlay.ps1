# Builds WaveCursor.exe, the desktop overlay that brings the playground effects
# (wave trail, spring ring, ripples, readout, rulers) to every app.
# Uses the C# compiler that ships with Windows (.NET Framework 4.x), so nothing to install.
#
# Run:  powershell -NoProfile -ExecutionPolicy Bypass -File .\build-overlay.ps1 [-Run] [-Shortcut]
#   (no switches)  build into %LOCALAPPDATA%\WaveCursor, closing a running copy first
#   -Run           start the overlay after building
#   -Shortcut      add WaveCursor to the Start menu
#   -OutDir <dir>  only compile, into that folder (used by CI); nothing is installed or started

param([switch]$Run, [switch]$Shortcut, [string]$OutDir)

$ErrorActionPreference = 'Stop'
$source = $PSScriptRoot
$icon = Join-Path $source 'wavecursor.ico'
$installing = -not $OutDir
$dest = if ($installing) { Join-Path $env:LOCALAPPDATA 'WaveCursor' } else { $OutDir }
$exe = Join-Path $dest 'WaveCursor.exe'

$csc = @("$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
         "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $csc) { throw 'The .NET Framework 4 C# compiler was not found.' }
if (-not (Test-Path $icon)) {
  & python (Join-Path $source 'make_cursors.py') --icon-only --out $source
  if ($LASTEXITCODE -ne 0) { throw 'Could not make wavecursor.ico (needs Python with numpy).' }
}
if (-not (Test-Path $dest)) { New-Item -ItemType Directory -Path $dest | Out-Null }
$dest = (Resolve-Path $dest).Path
$exe = Join-Path $dest 'WaveCursor.exe'

# A running copy holds the exe open; ask it to exit cleanly so it puts the pointers back.
if ($installing -and (Get-Process -Name WaveCursor -ErrorAction SilentlyContinue)) {
  if (Test-Path $exe) { & $exe --exit | Out-Null }
  for ($i = 0; $i -lt 30 -and (Get-Process -Name WaveCursor -ErrorAction SilentlyContinue); $i++) { Start-Sleep -Milliseconds 100 }
  if (Get-Process -Name WaveCursor -ErrorAction SilentlyContinue) { throw 'WaveCursor is still running. Exit it from the tray icon, then build again.' }
}

& $csc /nologo /target:winexe /optimize+ /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll `
  "/win32icon:$icon" "/resource:$icon,wavecursor.ico" "/out:$exe" (Join-Path $source 'WaveCursor.cs')
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
Write-Host "Built $exe"
if (-not $installing) { return }

$sameFolder = (Resolve-Path $source).Path.TrimEnd('\') -eq $dest.TrimEnd('\')
if (-not $sameFolder) {
  foreach ($f in 'WaveCursor.cs', 'build-overlay.ps1', 'wavecursor.ico') { Copy-Item -LiteralPath (Join-Path $source $f) -Destination $dest -Force }
}

if ($Shortcut) {
  $lnk = Join-Path ([Environment]::GetFolderPath('Programs')) 'WaveCursor.lnk'
  $shell = New-Object -ComObject WScript.Shell
  $s = $shell.CreateShortcut($lnk)
  $s.TargetPath = $exe
  $s.Arguments = '--settings'
  $s.WorkingDirectory = $dest
  $s.IconLocation = "$exe,0"
  $s.Description = 'Wave trail, spring ring, ripples and rulers for your pointer'
  $s.Save()
  Write-Host "Start menu shortcut: $lnk"
}

if ($Run) { Start-Process -FilePath $exe -WorkingDirectory $dest }
