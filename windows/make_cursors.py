#!/usr/bin/env python3
"""WaveCursor for Windows: draws a full .cur / .ani pointer set that matches
the web cursor (reticle ring, orbiting ticks, sine-wave busy cursor) plus a
preview sheet.

    python make_cursors.py                  # ocean theme, written next to this file
    python make_cursors.py --theme synth    # ocean | synth | terminal | ember | mono
    python make_cursors.py --out other_dir

Static cursors hold 32, 40, 48, 64, 96 and 128 px images and animated ones
32 to 64 px, so they stay sharp at any display scale or pointer size. Shapes are drawn as signed distance fields
on a 32-unit grid and anti-aliased analytically. Needs numpy; Pillow is only
used for the preview sheet.
"""
import argparse
import math
import os
import struct

import numpy as np

THEMES = {
    'ocean':    ((79, 227, 214), (91, 140, 255)),
    'synth':    ((255, 95, 210), (255, 180, 84)),
    'terminal': ((92, 255, 157), (201, 255, 92)),
    'ember':    ((255, 162, 76), (255, 90, 110)),
    'mono':     ((238, 242, 248), (142, 154, 176)),
}
INK = (4, 22, 26)
BAD = (255, 107, 129)
SIZES = (32, 40, 48, 64, 96, 128)
ANI_SIZES = (32, 40, 48, 64)   # Windows rejects .ani frames that also carry 96/128 px images
OUTLINE = 1.15          # dark outline around every shape, in design units
TAU = math.tau
R2 = math.sqrt(0.5)


# ---------- signed distance primitives (negative = inside) ----------
def circle(X, Y, cx, cy, r):
    return np.hypot(X - cx, Y - cy) - r


def ring(X, Y, cx, cy, r, w):
    return np.abs(np.hypot(X - cx, Y - cy) - r) - w / 2


def seg(X, Y, ax, ay, bx, by, w):
    px, py = X - ax, Y - ay
    dx, dy = bx - ax, by - ay
    h = np.clip((px * dx + py * dy) / (dx * dx + dy * dy), 0, 1)
    return np.hypot(px - dx * h, py - dy * h) - w / 2


def arc(X, Y, cx, cy, r, a0, sweep, w):
    """Round-capped arc from angle a0 sweeping clockwise (screen y points down)."""
    rel = np.mod(np.arctan2(Y - cy, X - cx) - a0, TAU)
    on_arc = np.abs(np.hypot(X - cx, Y - cy) - r)
    e0 = (cx + r * math.cos(a0), cy + r * math.sin(a0))
    e1 = (cx + r * math.cos(a0 + sweep), cy + r * math.sin(a0 + sweep))
    to_end = np.minimum(np.hypot(X - e0[0], Y - e0[1]), np.hypot(X - e1[0], Y - e1[1]))
    return np.where(rel <= sweep, on_arc, to_end) - w / 2


def poly(X, Y, pts):
    """Exact signed distance to a polygon (Inigo Quilez's formulation)."""
    d = (X - pts[0][0]) ** 2 + (Y - pts[0][1]) ** 2
    s = np.ones_like(X)
    j = len(pts) - 1
    for i in range(len(pts)):
        vi, vj = pts[i], pts[j]
        ex, ey = vj[0] - vi[0], vj[1] - vi[1]
        wx, wy = X - vi[0], Y - vi[1]
        h = np.clip((wx * ex + wy * ey) / (ex * ex + ey * ey), 0, 1)
        bx, by = wx - ex * h, wy - ey * h
        d = np.minimum(d, bx * bx + by * by)
        c1, c2, c3 = Y >= vi[1], Y < vj[1], ex * wy > ey * wx
        s = np.where((c1 & c2 & c3) | (~c1 & ~c2 & ~c3), -s, s)
        j = i
    return s * np.sqrt(d)


# ---------- cursor designs ----------
def make_set(A, B):
    def reticle(X, Y, r=6.5, ticks=True, angle=-math.pi / 2, t0=2.7, t1=6.0):
        layers = [(ring(X, Y, 16, 16, r, 2.0), A, 1, True), (circle(X, Y, 16, 16, 1.7), A, 1, True)]
        if ticks:
            for i in range(4):
                a = angle + i * math.pi / 2
                ca, sa = math.cos(a), math.sin(a)
                layers.append((seg(X, Y, 16 + ca * (r + t0), 16 + sa * (r + t0),
                                   16 + ca * (r + t1), 16 + sa * (r + t1), 2.0), A, 1, True))
        return layers

    def normal(X, Y, t):
        return reticle(X, Y)

    def help_select(X, Y, t):
        cx, cy, r = 25.4, 22.4, 2.2
        return reticle(X, Y) + [
            (arc(X, Y, cx, cy, r, math.pi, 1.5 * math.pi, 1.7), B, 1, True),
            (seg(X, Y, cx, cy + r, cx, cy + r + 1.4, 1.7), B, 1, True),
            (circle(X, Y, cx, cy + r + 4.0, 1.05), B, 1, True),
        ]

    def working(X, Y, t):
        a0 = t * TAU - math.pi / 2
        return reticle(X, Y, ticks=False) + [
            (arc(X, Y, 16, 16, 10.6, a0, 1.3, 2.0), A, 1, True),
            (arc(X, Y, 16, 16, 10.6, a0 + math.pi, 1.3, 2.0), B, 1, True),
        ]

    def busy(X, Y, t):
        # an oscilloscope: two sine strands half a period apart, travelling
        layers = [(circle(X, Y, 16, 16, 10.2), INK, 0.8, False), (ring(X, Y, 16, 16, 11, 2.0), A, 1, True)]
        for k, (col, w) in enumerate(((A, 1.9), (B, 1.6))):
            pts = []
            for i in range(25):
                u = i / 24
                env = math.sin(math.pi * u) ** 0.8
                pts.append((8.2 + 15.6 * u, 16 + 4.2 * env * math.sin(u * TAU * 1.25 - t * TAU + k * math.pi)))
            d = np.minimum.reduce([seg(X, Y, *pts[i], *pts[i + 1], w) for i in range(24)])
            layers.append((d, col, 1, False))
        return layers

    def link(X, Y, t):
        r = 7.5
        return [(circle(X, Y, 16, 16, r), A, 0.22, False)] + \
            reticle(X, Y, r=r, angle=-math.pi / 2 + t * math.pi / 2, t0=2.4, t1=5.2)

    def precision(X, Y, t):
        layers = [(seg(X, Y, ax, ay, bx, by, 1.7), A, 1, True) for ax, ay, bx, by in
                  ((16, 2.6, 16, 9.4), (16, 22.6, 16, 29.4), (2.6, 16, 9.4, 16), (22.6, 16, 29.4, 16))]
        for sx in (-1, 1):
            for sy in (-1, 1):
                cx, cy = 16 + sx * 5.2, 16 + sy * 5.2
                layers.append((seg(X, Y, cx, cy, cx - sx * 2.6, cy, 1.6), A, 1, True))
                layers.append((seg(X, Y, cx, cy, cx, cy - sy * 2.6, 1.6), A, 1, True))
        layers.append((circle(X, Y, 16, 16, 1.25), B, 1, True))
        return layers

    def text(X, Y, t):
        return [(seg(X, Y, 16, 7.5, 16, 24.5, 2.0), A, 1, True),
                (seg(X, Y, 12.9, 7.5, 19.1, 7.5, 2.0), A, 1, True),
                (seg(X, Y, 12.9, 24.5, 19.1, 24.5, 2.0), A, 1, True)]

    def unavailable(X, Y, t):
        q = 5.4
        return [(ring(X, Y, 16, 16, 8, 2.3), BAD, 1, True),
                (seg(X, Y, 16 - q, 16 - q, 16 + q, 16 + q, 2.3), BAD, 1, True)]

    def pen(X, Y, t):
        bx, by = 11.5, 20.5
        nx, ny = R2, R2
        tri = [(5.2, 26.8), (bx + nx * 2.4, by + ny * 2.4), (bx - nx * 2.4, by - ny * 2.4)]
        return [(seg(X, Y, bx, by, 25.5, 6.5, 4.8), A, 1, True),
                (seg(X, Y, 23.2, 8.8, 25.5, 6.5, 4.8), B, 1, False),
                (poly(X, Y, tri) - 0.3, B, 1, True)]

    def double_arrow(X, Y, ux, uy, hl=12.8, head=5.6, hw=4.6, sw=2.3):
        dx, dy = X - 16, Y - 16
        along = dx * ux + dy * uy
        across = -dx * uy + dy * ux
        shaft = seg(across, along, 0, -(hl - head), 0, hl - head, sw)
        h1 = poly(across, along, [(0, -hl), (hw, -hl + head), (-hw, -hl + head)]) - 0.4
        h2 = poly(across, along, [(0, hl), (-hw, hl - head), (hw, hl - head)]) - 0.4
        return np.minimum.reduce([shaft, h1, h2])

    def size_ns(X, Y, t):
        return [(double_arrow(X, Y, 0, 1), A, 1, True)]

    def size_we(X, Y, t):
        return [(double_arrow(X, Y, 1, 0), A, 1, True)]

    def size_nwse(X, Y, t):
        return [(double_arrow(X, Y, R2, R2, hl=12.2), A, 1, True)]

    def size_nesw(X, Y, t):
        return [(double_arrow(X, Y, R2, -R2, hl=12.2), A, 1, True)]

    def move(X, Y, t):
        d = np.minimum(double_arrow(X, Y, 0, 1, head=5, hw=4), double_arrow(X, Y, 1, 0, head=5, hw=4))
        return [(d, A, 1, True), (circle(X, Y, 16, 16, 2.4), B, 1, True)]

    def alternate(X, Y, t):
        head = poly(X, Y, [(16, 3.0), (21.4, 10.4), (10.6, 10.4)]) - 0.4
        return [(np.minimum(seg(X, Y, 16, 9.5, 16, 28.4, 2.4), head), A, 1, True)]

    def pin(X, Y, t):
        body = np.minimum(circle(X, Y, 16, 11.8, 7.0), poly(X, Y, [(10.0, 15.2), (22.0, 15.2), (16, 27.6)]) - 0.4)
        return [(body, A, 1, True), (circle(X, Y, 16, 11.8, 2.7), INK, 1, False)]

    def person(X, Y, t):
        shoulders = np.maximum(circle(X, Y, 16, 24.2, 6.4), Y - 22.6)
        return [(ring(X, Y, 16, 16, 11, 2.0), B, 1, True),
                (circle(X, Y, 16, 12.2, 3.3), A, 1, True),
                (shoulders, A, 1, True)]

    # registry role -> (file, drawing, hotspot in design units, frames, jiffies per frame)
    return [
        ('Arrow',       'wave-normal.cur',      normal,      (16, 16), 1, 0),
        ('Help',        'wave-help.cur',        help_select, (16, 16), 1, 0),
        ('AppStarting', 'wave-working.ani',     working,     (16, 16), 24, 3),
        ('Wait',        'wave-busy.ani',        busy,        (16, 16), 16, 3),
        ('Crosshair',   'wave-precision.cur',   precision,   (16, 16), 1, 0),
        ('IBeam',       'wave-text.cur',        text,        (16, 16), 1, 0),
        ('NWPen',       'wave-pen.cur',         pen,         (5, 27),  1, 0),
        ('No',          'wave-unavailable.cur', unavailable, (16, 16), 1, 0),
        ('SizeNS',      'wave-size-ns.cur',     size_ns,     (16, 16), 1, 0),
        ('SizeWE',      'wave-size-we.cur',     size_we,     (16, 16), 1, 0),
        ('SizeNWSE',    'wave-size-nwse.cur',   size_nwse,   (16, 16), 1, 0),
        ('SizeNESW',    'wave-size-nesw.cur',   size_nesw,   (16, 16), 1, 0),
        ('SizeAll',     'wave-move.cur',        move,        (16, 16), 1, 0),
        ('UpArrow',     'wave-alternate.cur',   alternate,   (16, 3),  1, 0),
        ('Hand',        'wave-link.ani',        link,        (16, 16), 12, 6),
        ('Pin',         'wave-pin.cur',         pin,         (16, 27), 1, 0),
        ('Person',      'wave-person.cur',      person,      (16, 16), 1, 0),
    ]


# ---------- rasterizer ----------
def render(size, draw, t=0.0):
    s = size / 32.0
    c = (np.arange(size) + 0.5) / s
    X, Y = np.meshgrid(c, c)
    layers = draw(X, Y, t)
    rgb = np.zeros((size, size, 3))
    alpha = np.zeros((size, size))

    def paint(d, color, opacity):
        nonlocal rgb, alpha
        cov = np.clip(0.5 - d * s, 0, 1) * opacity
        rgb = rgb * (1 - cov[..., None]) + (np.asarray(color, float) / 255) * cov[..., None]
        alpha = alpha * (1 - cov) + cov

    halo = [d for d, _, _, outlined in layers if outlined]
    if halo:
        paint(np.minimum.reduce(halo) - OUTLINE, INK, 0.9)
    for d, color, opacity, _ in layers:
        paint(d, color, opacity)
    straight = np.where(alpha[..., None] > 1e-6, rgb / np.maximum(alpha, 1e-6)[..., None], 0)
    return np.dstack([np.clip(straight, 0, 1) * 255, alpha * 255]).round().astype(np.uint8)


# ---------- file formats ----------
def dib(px):
    """32-bit BGRA DIB with an AND mask, as stored inside .cur/.ico files."""
    h, w = px.shape[:2]
    header = struct.pack('<IiiHHIIiiII', 40, w, h * 2, 1, 32, 0, 0, 0, 0, 0, 0)
    bgra = np.ascontiguousarray(px[::-1][:, :, [2, 1, 0, 3]]).tobytes()
    row_bytes = ((w + 31) // 32) * 4
    mask = bytearray()
    for row in px[::-1]:
        bits = np.packbits(row[:, 3] == 0).tobytes()
        mask += bits + b'\0' * (row_bytes - len(bits))
    return header + bgra + bytes(mask)


def cur_file(images):
    """images: list of (rgba array, (hotspot_x, hotspot_y))."""
    out = struct.pack('<HHH', 0, 2, len(images))
    blobs = [dib(px) for px, _ in images]
    offset = 6 + 16 * len(images)
    for (px, (hx, hy)), blob in zip(images, blobs):
        size = px.shape[0]
        dim = size if size < 256 else 0
        out += struct.pack('<BBBBHHII', dim, dim, 0, 0, hx, hy, len(blob), offset)
        offset += len(blob)
    return out + b''.join(blobs)


def ico_file(images):
    """images: list of rgba arrays; a plain .ico (type 1) for the overlay app."""
    out = struct.pack('<HHH', 0, 1, len(images))
    blobs = [dib(px) for px in images]
    offset = 6 + 16 * len(images)
    for px, blob in zip(images, blobs):
        size = px.shape[0]
        dim = size if size < 256 else 0
        out += struct.pack('<BBBBHHII', dim, dim, 0, 0, 1, 32, len(blob), offset)
        offset += len(blob)
    return out + b''.join(blobs)


def app_icon(A, B):
    """Ring with a sine wave running through it, drawn bolder so it reads at 16 px."""
    def draw(X, Y, t):
        pts = [(4.5 + i * 0.5, 16 + 4.6 * math.sin((i * 0.5) / 23 * TAU)) for i in range(47)]
        wave = np.minimum.reduce([seg(X, Y, *pts[i], *pts[i + 1], 2.8) for i in range(len(pts) - 1)])
        return [(ring(X, Y, 16, 16, 11.2, 3.0), A, 1, True), (wave, B, 1, True)]
    return draw


def chunk(fourcc, data):
    return fourcc + struct.pack('<I', len(data)) + data + (b'\0' if len(data) % 2 else b'')


def ani_file(frames, jiffies, name):
    anih = struct.pack('<9I', 36, len(frames), len(frames), 0, 0, 0, 0, jiffies, 1)  # AF_ICON
    info = chunk(b'LIST', b'INFO' + chunk(b'INAM', name.encode() + b'\0') + chunk(b'IART', b'WaveCursor\0'))
    fram = chunk(b'LIST', b'fram' + b''.join(chunk(b'icon', f) for f in frames))
    body = b'ACON' + info + chunk(b'anih', anih) + fram
    return b'RIFF' + struct.pack('<I', len(body)) + body


def build_frame(draw, hotspot, t, sizes=SIZES):
    images = []
    for size in sizes:
        s = size / 32.0
        hx = min(size - 1, int(math.floor(hotspot[0] * s)))
        hy = min(size - 1, int(math.floor(hotspot[1] * s)))
        images.append((render(size, draw, t), (hx, hy)))
    return images


# ---------- preview ----------
def preview_sheet(entries, path, theme):
    from PIL import Image, ImageDraw, ImageFont
    try:
        font = ImageFont.truetype('C:/Windows/Fonts/consola.ttf', 13)
    except OSError:
        font = ImageFont.load_default()
    cols, cell_w, cell_h, sq, pad = 3, 236, 128, 96, 16
    rows = math.ceil(len(entries) / cols)
    sheet = Image.new('RGB', (pad + cols * cell_w, pad + rows * cell_h + 28), (15, 22, 39))
    g = ImageDraw.Draw(sheet)
    g.text((pad, 8), 'WaveCursor for Windows · theme: ' + theme + ' · shown at 64 px', fill=(133, 146, 173), font=font)
    for i, (role, fname, draw, hotspot, frames, _) in enumerate(entries):
        x = pad + (i % cols) * cell_w
        y = 34 + (i // cols) * cell_h
        for j, bg in enumerate(((10, 15, 28), (244, 246, 250))):
            bx = x + j * (sq + 6)
            g.rectangle([bx, y, bx + sq - 1, y + sq - 1], fill=bg)
            img = Image.fromarray(render(64, draw, 0.15 if frames > 1 else 0.0), 'RGBA')
            sheet.paste(img, (bx + (sq - 64) // 2, y + (sq - 64) // 2), img)
        label = role + (' · animated' if frames > 1 else '')
        g.text((x, y + sq + 6), label, fill=(221, 228, 241), font=font)
    sheet.save(path)


def main():
    ap = argparse.ArgumentParser(description=__doc__.split('\n\n')[0])
    ap.add_argument('--theme', default='ocean', choices=sorted(THEMES))
    ap.add_argument('--out', default=os.path.dirname(os.path.abspath(__file__)))
    ap.add_argument('--icon-only', action='store_true', help='only write wavecursor.ico (the overlay app icon)')
    args = ap.parse_args()
    os.makedirs(args.out, exist_ok=True)
    A, B = THEMES[args.theme]
    icon = ico_file([render(s, app_icon(A, B)) for s in (16, 20, 24, 32, 40, 48, 64, 256)])
    with open(os.path.join(args.out, 'wavecursor.ico'), 'wb') as fh:
        fh.write(icon)
    print(f'{"App icon":<12} {"wavecursor.ico":<22} {len(icon) // 1024:>5} KB')
    if args.icon_only:
        return
    entries = make_set(A, B)
    for role, fname, draw, hotspot, frames, jiffies in entries:
        if frames == 1:
            data = cur_file(build_frame(draw, hotspot, 0.0))
        else:
            data = ani_file([cur_file(build_frame(draw, hotspot, f / frames, ANI_SIZES)) for f in range(frames)],
                            jiffies, role)
        with open(os.path.join(args.out, fname), 'wb') as fh:
            fh.write(data)
        print(f'{role:<12} {fname:<22} {len(data) // 1024:>5} KB' + (f'  {frames} frames' if frames > 1 else ''))
    preview_sheet(entries, os.path.join(args.out, 'preview.png'), args.theme)
    print('preview.png written')


if __name__ == '__main__':
    main()
