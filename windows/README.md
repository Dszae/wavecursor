# WaveCursor for Windows

Two parts that work together:

| Part | What it does |
| --- | --- |
| **Pointer set** (`.cur` / `.ani` files) | Reticle arrow, I-beam, resize, pen, an oscilloscope busy cursor and the rest of the 17 Windows pointer roles. Always on, no app needed. |
| **WaveCursor.exe** (tray app) | The live playground effects on top of every app: wave trail, spring ring with orbiting ticks, click ripples and sparks, idle sonar, coordinate readout, rulers and a measuring tape. |

While WaveCursor.exe runs, the arrow, link, help and "working" pointers become a small
dot and the ring is drawn around it. The text, resize and busy pointers keep their
pointer-set shapes. Pause or exit, and the reticle pointers come back.

Everything is drawn on transparent, click-through windows, so clicks never land on it.
It hides itself when an exclusive full-screen game or presentation is running, and when
Windows "Animation effects" is off it keeps still (no spring, wave, sparks or spinning ticks).

## Install

From the release zip (includes the built pointer files and `WaveCursor.exe`):

```
powershell -NoProfile -ExecutionPolicy Bypass -File .\install-wavecursor.ps1
```

From source, in this folder: `python make_cursors.py`, then the line above with `-NoOverlay`,
then `.\build-overlay.ps1 -Run -Shortcut`.

## Shortcuts

| Keys | Action |
| --- | --- |
| Ctrl+Alt+T | next theme (ocean, synthwave, terminal, ember, mono) |
| Ctrl+Alt+W | next trail (wave, code glyphs, comet, none) |
| Ctrl+Alt+X | rulers and crosshair |
| Ctrl+Alt+H | coordinate readout |
| Ctrl+Alt+M | start / stop measuring from the pointer |
| Ctrl+Alt+P | pause |

## Settings

Double-click the tray icon, open WaveCursor from the Start menu, or pick *Settings…* from
the tray menu. The window has the playground's controls: theme, trail, trail length, wave
height, ring follow, ring size, the feature toggles, *Start with Windows* and *Pause*. Every
change applies immediately (the overlay draws over the window, so you see it as you go) and
is saved to `%LOCALAPPDATA%\WaveCursor\wavecursor.ini`, which the window previews with your
changes from the defaults marked. *Reset* goes back to the defaults.

Right-click the tray icon for a quick menu with the same options plus *Exit*. The ini file
can also be edited by hand while the app is closed.

## Files

| File | Purpose |
| --- | --- |
| `make_cursors.py` | draws the pointer set, `preview.png` and `wavecursor.ico` (`--theme`, `--icon-only`, `--out`) |
| `install-wavecursor.ps1` | installs for the current user, backs up the old pointers, starts the overlay if present |
| `restore-cursors.ps1` | closes the overlay and puts the previous pointers back |
| `uninstall-wavecursor.ps1` | removes everything WaveCursor added (`-DryRun` to preview) |
| `WaveCursor.cs` | the overlay source (C# 5, .NET Framework 4.x, WinForms tray + raw layered windows) |
| `build-overlay.ps1` | compiles it with the compiler built into Windows (`-Run`, `-Shortcut`, `-OutDir`) |

`WaveCursor.exe --settings` opens the settings window (the Start menu shortcut uses it).
`WaveCursor.exe --exit` closes a running copy cleanly. `WaveCursor.exe --demo <folder>`
renders the README animation to PNG frames with the real drawing code.

If the overlay is ever killed from Task Manager, the dot stays as the arrow until you
start and exit WaveCursor again, run `restore-cursors.ps1`, or sign out.
