# Changelog

## 1.1.0

- **Windows:** a settings window with the playground's controls: theme swatches, trail picker, sliders
  for trail length, wave height, ring follow and ring size, the feature toggles, *Start with Windows* and
  *Pause*. Changes apply live and are saved to `wavecursor.ini`, which the window previews with changes
  from the defaults marked. Open it by double-clicking the tray icon, from the Start menu, from the tray
  menu, or with `WaveCursor.exe --settings`. Launching WaveCursor while it runs now opens the window.
- **Windows:** double-clicking the tray icon opens settings instead of pausing (Ctrl+Alt+P still pauses).

## 1.0.0

First release.

- **Web:** `wave-cursor.js` with wave, glyph and comet trails, a spring ring, button snapping and magnetism,
  a text caret, inspector, Ln:Col readout, rulers, a Shift measuring tape, keystroke echo, five themes and
  `prefers-reduced-motion` support. Includes the playground page.
- **Windows:** the WaveCursor pointer set (17 roles, static and animated), and `WaveCursor.exe`, a tray app
  that draws the trail, ring, ripples, idle sonar, readout, rulers and measuring tape over every app. It
  follows the Windows "Animation effects" setting.
