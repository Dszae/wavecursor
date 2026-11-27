# Installs WaveCursor for the current Windows user (no admin rights needed).
# - copies everything to %LOCALAPPDATA%\WaveCursor
# - backs up your current pointer settings once, to backup-before-wavecursor.reg
# - registers "WaveCursor" as a pointer scheme and switches to it right away
# - when WaveCursor.exe is next to this script (release zip): adds a Start menu
#   shortcut and starts the live overlay (wave trail, ring, ripples, readout)
#
# Run:   powershell -NoProfile -ExecutionPolicy Bypass -File .\install-wavecursor.ps1 [-NoOverlay]
# Undo:  powershell -NoProfile -ExecutionPolicy Bypass -File "$env:LOCALAPPDATA\WaveCursor\restore-cursors.ps1"
# Remove everything: "$env:LOCALAPPDATA\WaveCursor\uninstall-wavecursor.ps1"

param([switch]$NoOverlay)

$ErrorActionPreference = 'Stop'
$source = $PSScriptRoot
$dest = Join-Path $env:LOCALAPPDATA 'WaveCursor'
$key = 'HKCU:\Control Panel\Cursors'

$map = [ordered]@{
  Arrow       = 'wave-normal.cur'
  Help        = 'wave-help.cur'
  AppStarting = 'wave-working.ani'
  Wait        = 'wave-busy.ani'
  Crosshair   = 'wave-precision.cur'
  IBeam       = 'wave-text.cur'
  NWPen       = 'wave-pen.cur'
  No          = 'wave-unavailable.cur'
  SizeNS      = 'wave-size-ns.cur'
  SizeWE      = 'wave-size-we.cur'
  SizeNWSE    = 'wave-size-nwse.cur'
  SizeNESW    = 'wave-size-nesw.cur'
  SizeAll     = 'wave-move.cur'
  UpArrow     = 'wave-alternate.cur'
  Hand        = 'wave-link.ani'
  Pin         = 'wave-pin.cur'
  Person      = 'wave-person.cur'
}

foreach ($file in $map.Values) {
  if (-not (Test-Path (Join-Path $source $file))) { throw "Missing $file next to this script. Run make_cursors.py first, or use the release zip." }
}

if (-not (Test-Path $dest)) { New-Item -ItemType Directory -Path $dest | Out-Null }

$backup = Join-Path $dest 'backup-before-wavecursor.reg'
if (-not (Test-Path $backup)) {
  & reg.exe export 'HKCU\Control Panel\Cursors' $backup /y | Out-Null
  Write-Host "Saved your previous pointer settings to $backup"
}

$exeName = 'WaveCursor.exe'
$sameFolder = (Resolve-Path $source).Path.TrimEnd('\') -eq (Resolve-Path $dest).Path.TrimEnd('\')
if (-not $sameFolder) {
  # an older overlay holds its exe open; ask it to exit cleanly (it restores the pointers)
  $installedExe = Join-Path $dest $exeName
  if ((Test-Path (Join-Path $source $exeName)) -and (Test-Path $installedExe) -and (Get-Process -Name WaveCursor -ErrorAction SilentlyContinue)) {
    & $installedExe --exit | Out-Null
    for ($i = 0; $i -lt 30 -and (Get-Process -Name WaveCursor -ErrorAction SilentlyContinue); $i++) { Start-Sleep -Milliseconds 100 }
  }
  foreach ($file in $map.Values) { Copy-Item -LiteralPath (Join-Path $source $file) -Destination $dest -Force }
  foreach ($extra in 'restore-cursors.ps1', 'install-wavecursor.ps1', 'uninstall-wavecursor.ps1', 'make_cursors.py',
                     'WaveCursor.cs', 'build-overlay.ps1', 'wavecursor.ico', 'README.md', 'LICENSE', $exeName) {
    $p = Join-Path $source $extra
    if (Test-Path $p) { Copy-Item -LiteralPath $p -Destination $dest -Force }
  }
}

$paths = @()
foreach ($role in $map.Keys) {
  $path = Join-Path $dest $map[$role]
  Set-ItemProperty -Path $key -Name $role -Value $path
  $paths += $path
}
Set-ItemProperty -Path $key -Name '(default)' -Value 'WaveCursor'
Set-ItemProperty -Path $key -Name 'Scheme Source' -Value 1

$schemes = Join-Path $key 'Schemes'
if (-not (Test-Path $schemes)) { New-Item -Path $schemes | Out-Null }
New-ItemProperty -Path $schemes -Name 'WaveCursor' -Value ($paths -join ',') -PropertyType ExpandString -Force | Out-Null

Add-Type -Namespace WaveCursor -Name Native -MemberDefinition '[DllImport("user32.dll", SetLastError = true)] public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, System.IntPtr pvParam, uint fWinIni);'
# SPI_SETCURSORS = 0x57, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE = 0x03
if (-not [WaveCursor.Native]::SystemParametersInfo(0x57, 0, [IntPtr]::Zero, 0x03)) {
  if (-not [WaveCursor.Native]::SystemParametersInfo(0x57, 0, [IntPtr]::Zero, 0)) {
    Write-Warning 'Windows did not reload the pointers yet. Sign out and back in, or pick WaveCursor in Mouse settings > Additional mouse settings > Pointers.'
  }
}
Write-Host "WaveCursor is now your pointer. Files live in $dest"

$exe = Join-Path $dest $exeName
if (Test-Path $exe) {
  $lnk = Join-Path ([Environment]::GetFolderPath('Programs')) 'WaveCursor.lnk'
  $shell = New-Object -ComObject WScript.Shell
  $s = $shell.CreateShortcut($lnk)
  $s.TargetPath = $exe
  $s.Arguments = '--settings'
  $s.WorkingDirectory = $dest
  $s.IconLocation = "$exe,0"
  $s.Description = 'Wave trail, spring ring, ripples and rulers for your pointer'
  $s.Save()
  Write-Host 'Added WaveCursor to the Start menu.'
  if (-not $NoOverlay) {
    Start-Process -FilePath $exe -WorkingDirectory $dest
    Write-Host 'Started the live overlay. Double-click its tray icon (or open WaveCursor from Start) for settings.'
  }
} else {
  Write-Host "For the live wave trail, ring, ripples and rulers, build the overlay: powershell -NoProfile -ExecutionPolicy Bypass -File `"$dest\build-overlay.ps1`" -Run -Shortcut"
}
