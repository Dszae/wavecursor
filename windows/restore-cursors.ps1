# Puts back the pointer settings you had before WaveCursor was installed.
# Run:  powershell -NoProfile -ExecutionPolicy Bypass -File "$env:LOCALAPPDATA\WaveCursor\restore-cursors.ps1"
# The WaveCursor scheme stays listed in Mouse settings > Pointers, so you can switch back any time.

$ErrorActionPreference = 'Stop'
$backup = Join-Path (Join-Path $env:LOCALAPPDATA 'WaveCursor') 'backup-before-wavecursor.reg'
if (-not (Test-Path $backup)) { throw "No backup found at $backup" }

# Close the live overlay first, or it would keep swapping the arrow for its dot.
$overlay = Join-Path (Join-Path $env:LOCALAPPDATA 'WaveCursor') 'WaveCursor.exe'
if ((Test-Path $overlay) -and (Get-Process -Name WaveCursor -ErrorAction SilentlyContinue)) {
  & $overlay --exit | Out-Null
  for ($i = 0; $i -lt 30 -and (Get-Process -Name WaveCursor -ErrorAction SilentlyContinue); $i++) { Start-Sleep -Milliseconds 100 }
}

$key = 'HKCU:\Control Panel\Cursors'
# Clear every role first so roles the old setup never set fall back to the Windows default.
foreach ($role in 'Arrow', 'Help', 'AppStarting', 'Wait', 'Crosshair', 'IBeam', 'NWPen', 'No', 'SizeNS', 'SizeWE',
                  'SizeNWSE', 'SizeNESW', 'SizeAll', 'UpArrow', 'Hand', 'Pin', 'Person') {
  Set-ItemProperty -Path $key -Name $role -Value ''
}
& reg.exe import $backup | Out-Null
if ($LASTEXITCODE -ne 0) { throw "reg import failed for $backup" }

Add-Type -Namespace WaveCursorRestore -Name Native -MemberDefinition '[DllImport("user32.dll", SetLastError = true)] public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, System.IntPtr pvParam, uint fWinIni);'
[void][WaveCursorRestore.Native]::SystemParametersInfo(0x57, 0, [IntPtr]::Zero, 0x03)
Write-Host 'Your previous pointers are back.'
