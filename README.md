# WaveCursor

A cursor with developer vibes: a sine-wave trail, a ring that follows on a spring,
click ripples, a live coordinate readout and pixel rulers. It runs in **web pages**
(one script, no dependencies) and on the **Windows desktop** (a small tray app that
draws the same effects over every app).

![WaveCursor demo: wave trail, click ripples, link and text states, themes, code-glyph trail, rulers and idle sonar](docs/demo.gif)

<sub>Rendered frame by frame by the Windows app's own drawing code (`WaveCursor.exe --demo`).
[MP4 version](docs/demo.mp4)</sub>

**[Try the playground](https://dszae.github.io/wavecursor/)** · [Windows download](https://github.com/Dszae/wavecursor/releases/latest) · [npm](https://www.npmjs.com/package/wave-cursor)

## What it does

| | Web (`wave-cursor.js`) | Windows (`WaveCursor.exe`) |
| --- | :---: | :---: |
| Sine-wave, code-glyph or comet trail | ✓ | ✓ |
| Ring on a damped spring, stretches with speed, orbiting ticks | ✓ | ✓ |
| Grows over links | ✓ | ✓ |
| Wavy click ripples and sparks, double-click ring | ✓ | ✓ |
| Idle breathing and sonar ping | ✓ | ✓ |
| Coordinate readout | ✓ (plus Ln:Col in code, selection, scroll) | ✓ (plus pointer state) |
| Pixel rulers and crosshair | ✓ | ✓ |
| Measuring tape | hold Shift | Ctrl+Alt+M |
| Wraps around buttons, magnetic buttons, text caret, inspector, keystroke echo | ✓ | |
| Five themes: ocean, synthwave, terminal, ember, mono | ✓ | ✓ |
| Live settings panel | the playground | settings window |
| Respects reduced motion | `prefers-reduced-motion` | Windows "Animation effects" |

## Web

```html
<script src="https://cdn.jsdelivr.net/npm/wave-cursor@1.0.0/wave-cursor.js"></script>
<script>
  const cursor = WaveCursor.init({ theme: 'ocean', trail: 'wave' });
</script>
```

Or `npm install wave-cursor`, then `const WaveCursor = require('wave-cursor')` (or
`import WaveCursor from 'wave-cursor'` with a bundler). It's one UMD file; copying
[`web/wave-cursor.js`](web/wave-cursor.js) into your site works just as well.

### Options

| Option | Default | |
| --- | --- | --- |
| `theme` | `'ocean'` | `ocean` · `synth` · `terminal` · `ember` · `mono` |
| `trail` | `'wave'` | `wave` · `glyphs` · `comet` · `none` |
| `trailLength` | `36` | points kept in the tail (4–120) |
| `waveAmplitude` | `1` | wave height multiplier (0–3) |
| `smoothing` | `0.2` | ring follow: 0.03 floaty … 0.6 tight |
| `ringSize` | `18` | ring radius in px |
| `hud` | `true` | readout pill: coordinates, Ln/Col, selection, scroll |
| `snap` | `true` | ring wraps around buttons |
| `magnetic` | `true` | buttons lean toward the pointer |
| `caret` | `true` | caret over text and inside fields |
| `ripple` | `true` | click ripples and sparks |
| `idle` | `true` | breathing ring and sonar ping when idle |
| `scrollMeter` | `true` | progress arc while scrolling |
| `measure` | `true` | hold Shift to measure distances |
| `easterEggs` | `true` | type `sudo` or `rm -rf` |
| `inspector` | `false` | outline and name the element under the pointer |
| `crosshair` | `false` | full-screen crosshair with pixel rulers |
| `keystrokes` | `false` | echo shortcuts (Ctrl + K, Enter, arrows…) |
| `hotkeys` | `false` | single keys: T theme · W trail · X rulers · H readout · I inspector · K keys · ? help |
| `force` | `false` | also run on touch-only devices and with reduced motion |

### API

```js
const cursor = WaveCursor.init(options);
cursor.set({ theme: 'synth' });        // change options live
cursor.toggle('crosshair');            // flip a boolean option
cursor.toast('Saved');                 // short message beside the pointer
cursor.on('state', (state) => {});     // default | link | snap | text | edit | code | disc | disabled | hidden | native
cursor.on('change', (options) => {});  // after set(), toggle() or a hotkey
cursor.info;                           // live { x, y, speed, state, target }
cursor.destroy();                      // remove everything, restore the system cursor
```

### Element attributes

| Attribute | Effect |
| --- | --- |
| `data-cursor="snap\|link\|code\|none\|native"` | force a state |
| `data-cursor-text="Play"` | the cursor becomes a labelled disc |
| `data-cursor-label="Drag"` | adds a note to the readout |
| `data-cursor-color="#ff6b81"` | tints the cursor over this element |
| `data-magnetic="0.4"` | pulls the element toward the pointer (0–1) |

The library switches itself off on touch-only devices. It is about 50 KB unminified.

## Windows

Download **WaveCursor-windows.zip** from the [latest release](https://github.com/Dszae/wavecursor/releases/latest),
unzip it, then run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install-wavecursor.ps1
```

This installs for your user only (no admin rights), backs up your current pointers,
switches to the WaveCursor pointer set, adds WaveCursor to the Start menu and starts the
overlay.

**Settings.** Double-click the tray icon, or open WaveCursor from the Start menu, for the
settings window: theme, trail, trail length, wave height, ring follow and size, and every
toggle, applied as you change them so you can try them right there. It also shows the
resulting `wavecursor.ini` with your changes marked. Right-click the tray icon for a quick
menu with the same options and **Exit**.

![WaveCursor settings window: theme swatches, trail picker, sliders, feature toggles and the live wavecursor.ini](docs/settings.png)

| Keys | Action |
| --- | --- |
| Ctrl+Alt+T | next theme |
| Ctrl+Alt+W | next trail |
| Ctrl+Alt+X | rulers and crosshair |
| Ctrl+Alt+H | coordinate readout |
| Ctrl+Alt+M | measure from the pointer |
| Ctrl+Alt+P | pause |

**Two parts.** The pointer set (`.cur`/`.ani` files: reticle, I-beam, resize, an
oscilloscope busy cursor…) works on its own, with no app running. The overlay adds the
live effects. While it runs, the arrow, link, help and working pointers become a small dot
and the ring is drawn around it. Pause or exit it, and the reticle pointers return.

**How the overlay works.** Everything is drawn into a few transparent, click-through,
always-on-top layered windows (`UpdateLayeredWindow`), sized to what is on screen and
paced to the display with `DwmFlush`. When the pointer is still it drops to about 30 fps,
which costs roughly 5% of one CPU core. It reads the pointer with `GetCursorInfo` and mouse buttons
with `GetAsyncKeyState`. It has no keyboard or mouse hooks, makes no network connections
and stores its settings in `%LOCALAPPDATA%\WaveCursor\wavecursor.ini`. It hides itself
while an exclusive full-screen game or presentation runs, and it is per-monitor DPI aware.

**Remove it** with `%LOCALAPPDATA%\WaveCursor\uninstall-wavecursor.ps1` (add `-DryRun`
to preview), or only put your old pointers back with `restore-cursors.ps1`.

The release `.exe` is not code-signed, so SmartScreen may show "unknown publisher".
It is built from this repository by [GitHub Actions](.github/workflows/windows.yml).
You can also build it yourself in seconds, see below.

### Build from source

Needs Windows 10/11 (the .NET Framework 4.8 C# compiler ships with it) and, for the
pointer files, Python 3 with `numpy` and `Pillow`.

```powershell
cd windows
python make_cursors.py                     # draws the pointer set and the app icon (--theme synth, ember, ...)
.\install-wavecursor.ps1 -NoOverlay        # installs the pointer set
.\build-overlay.ps1 -Run -Shortcut         # compiles WaveCursor.exe into %LOCALAPPDATA%\WaveCursor and starts it
```

`WaveCursor.exe --settings` opens the settings window (starting the app if needed),
`--exit` closes a running copy, and `--demo <folder>` renders the demo reel above to PNG frames.

## Repository layout

```
web/        wave-cursor.js, the playground (index.html, also on GitHub Pages) and a minimal example
windows/    the overlay (WaveCursor.cs), pointer-set generator (make_cursors.py) and install scripts
docs/       demo animation and images
```

## License

[MIT](LICENSE)
