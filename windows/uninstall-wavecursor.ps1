# Removes WaveCursor for the current user: closes the overlay, puts back the pointers
# you had before, and deletes the startup entry, Start menu shortcut, pointer scheme
# entry and the %LOCALAPPDATA%\WaveCursor folder.
#
# Run:      powershell -NoProfile -ExecutionPolicy Bypass -File "$env:LOCALAPPDATA\WaveCursor\uninstall-wavecursor.ps1"
# Preview:  add -DryRun to only list what it would do

param([switch]$DryRun)

$ErrorActionPreference = 'Stop'
$dir = Join-Path $env:LOCALAPPDATA 'WaveCursor'
$exe = Join-Path $dir 'WaveCursor.exe'
$restore = Join-Path $dir 'restore-cursors.ps1'
$backup = Join-Path $dir 'backup-before-wavecursor.reg'
$cursors = 'HKCU:\Control Panel\Cursors'
$schemes = Join-Path $cursors 'Schemes'
$run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$lnk = Join-Path ([Environment]::GetFolderPath('Programs')) 'WaveCursor.lnk'

function Step([string]$text, [scriptblock]$action) {
  if ($DryRun) { Write-Host "would: $text" } else { & $action; Write-Host "done:  $text" }
}

if ((Test-Path $restore) -and (Test-Path $backup)) {
  # restore-cursors.ps1 also closes the overlay first
  Step 'close the overlay and put back your previous pointers' {
    & powershell -NoProfile -ExecutionPolicy Bypass -File $restore | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'restore-cursors.ps1 failed; nothing else was removed.' }
  }
} else {
  if (Get-Process -Name WaveCursor -ErrorAction SilentlyContinue) {
    Step 'close the overlay' {
      if (Test-Path $exe) { & $exe --exit | Out-Null }
      for ($i = 0; $i -lt 30 -and (Get-Process -Name WaveCursor -ErrorAction SilentlyContinue); $i++) { Start-Sleep -Milliseconds 100 }
    }
  }
  if ((Get-ItemProperty -Path $cursors).'(default)' -eq 'WaveCursor') {
    Step 'switch back to the Windows default pointers (no backup was found)' {
      foreach ($role in 'Arrow', 'Help', 'AppStarting', 'Wait', 'Crosshair', 'IBeam', 'NWPen', 'No', 'SizeNS', 'SizeWE',
                        'SizeNWSE', 'SizeNESW', 'SizeAll', 'UpArrow', 'Hand', 'Pin', 'Person') {
        Set-ItemProperty -Path $cursors -Name $role -Value ''
      }
      Set-ItemProperty -Path $cursors -Name '(default)' -Value ''
      Add-Type -Namespace WaveCursorUninstall -Name Native -MemberDefinition '[DllImport("user32.dll")] public static extern bool SystemParametersInfo(uint a, uint b, System.IntPtr c, uint d);'
      [void][WaveCursorUninstall.Native]::SystemParametersInfo(0x57, 0, [IntPtr]::Zero, 0x03)
    }
  }
}

if (Get-ItemProperty -Path $run -Name 'WaveCursor' -ErrorAction SilentlyContinue) {
  Step 'remove the "start with Windows" entry' { Remove-ItemProperty -Path $run -Name 'WaveCursor' }
}
if (Test-Path $lnk) {
  Step 'remove the Start menu shortcut' { Remove-Item -LiteralPath $lnk -Force }
}
if ((Test-Path $schemes) -and (Get-ItemProperty -Path $schemes -Name 'WaveCursor' -ErrorAction SilentlyContinue)) {
  Step 'remove the WaveCursor scheme from Mouse settings' { Remove-ItemProperty -Path $schemes -Name 'WaveCursor' }
}
if (Test-Path $dir) {
  Step "delete $dir" {
    Set-Location $env:TEMP
    try { Remove-Item -LiteralPath $dir -Recurse -Force }
    catch { Write-Warning "Could not delete every file in $dir (is one of them open?). Delete the folder by hand." }
  }
}
if ($DryRun) { Write-Host 'Dry run: nothing was changed.' } else { Write-Host 'WaveCursor is removed.' }
