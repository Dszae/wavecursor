# wave-cursor

A cursor with developer vibes for web pages: a sine-wave trail, a ring on a spring,
click ripples, a coordinate and Ln:Col readout, pixel rulers and a measuring tape.
One file, no dependencies, about 50 KB unminified.

```html
<script src="https://cdn.jsdelivr.net/gh/Dszae/wavecursor@v1.1.0/web/wave-cursor.js"></script>
<script>
  const cursor = WaveCursor.init({ theme: 'ocean', trail: 'wave' });
</script>
```

```js
import WaveCursor from './wave-cursor.js'; // copy the file into your project
const cursor = WaveCursor.init({ theme: 'synth', crosshair: true });
cursor.set({ trail: 'glyphs' });
cursor.on('state', (state) => console.log(state));
```

It switches itself off on touch-only devices and follows `prefers-reduced-motion`
unless you pass `{ force: true }`.

Options, API, element attributes, the live playground and the Windows desktop version:
**https://github.com/Dszae/wavecursor**

MIT License
