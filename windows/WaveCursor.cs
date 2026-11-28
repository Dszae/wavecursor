// WaveCursor for the Windows desktop.
//
// Brings the playground cursor to every app: a ring that follows the pointer on a
// spring and stretches with speed, a sine-wave trail, click ripples and sparks,
// idle sonar, a coordinate readout, pixel rulers and a measuring tape. While it
// runs the real pointer becomes a small dot (as in the playground); when it is
// paused or closed, the WaveCursor pointer set comes back.
//
// Everything is drawn on transparent, click-through, always-on-top layers, so it
// never blocks clicks. Double-click the tray icon for the settings window (themes,
// trails, sliders and toggles that apply live); right-click it for the quick menu.
//
// Hotkeys: Ctrl+Alt+T theme · W trail · X rulers · H readout · M measure · P pause
//
// Build (no SDK needed, uses the .NET Framework compiler that ships with Windows):
//   %WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /optimize+
//     /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32icon:wavecursor.ico /out:WaveCursor.exe WaveCursor.cs //suiii cristiano goat

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("WaveCursor")]
[assembly: System.Reflection.AssemblyProduct("WaveCursor")]
[assembly: System.Reflection.AssemblyDescription("Wave trail, spring ring, ripples and rulers for your pointer")]
[assembly: System.Reflection.AssemblyVersion("1.1.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.1.0.0")]

namespace WaveCursorApp
{
    static class N
    {
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; public POINT(int x, int y) { X = x; Y = y; } }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int W, H; public SIZE(int w, int h) { W = w; H = h; } }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] public struct CURSORINFO { public int cbSize; public int flags; public IntPtr hCursor; public POINT pt; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)] public struct ICONINFO { public bool fIcon; public int xHotspot, yHotspot; public IntPtr hbmMask, hbmColor; }
        [StructLayout(LayoutKind.Sequential)] public struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public int dwFlags; }
        [StructLayout(LayoutKind.Sequential)] public struct BITMAPINFOHEADER { public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant; }
        [StructLayout(LayoutKind.Sequential)] public struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public POINT pt; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct WNDCLASSEX { public int cbSize; public uint style; public IntPtr lpfnWndProc; public int cbClsExtra, cbWndExtra; public IntPtr hInstance, hIcon, hCursor, hbrBackground; public string lpszMenuName, lpszClassName; public IntPtr hIconSm; }
        public delegate IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")] public static extern bool GetCursorInfo(ref CURSORINFO ci);
        [DllImport("user32.dll")] public static extern IntPtr LoadCursor(IntPtr hInstance, IntPtr id);
        [DllImport("user32.dll")] public static extern bool SetSystemCursor(IntPtr hcur, uint id);
        [DllImport("user32.dll")] public static extern IntPtr CopyIcon(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr CreateIconIndirect(ref ICONINFO ii);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32.dll")] public static extern bool SystemParametersInfo(uint action, uint param, IntPtr pv, uint flags);
        [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] public static extern bool SystemParametersInfoGet(uint action, uint param, out int value, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr LoadImage(IntPtr inst, string name, uint type, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern bool GetIconInfo(IntPtr h, out ICONINFO info);
        [DllImport("user32.dll")] public static extern bool DrawIconEx(IntPtr hdc, int x, int y, IntPtr icon, int w, int h, int step, IntPtr brush, int flags);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] public static extern uint GetDoubleClickTime();
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern ushort RegisterClassEx(ref WNDCLASSEX wc);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr CreateWindowEx(uint exStyle, string cls, string name, uint style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr inst, IntPtr param);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr DefWindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool DestroyWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int cmd);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int w, int h, uint flags);
        [DllImport("user32.dll")] public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION blend, int flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool PeekMessage(out MSG msg, IntPtr hWnd, uint min, uint max, uint remove);
        [DllImport("user32.dll")] public static extern bool TranslateMessage(ref MSG msg);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr DispatchMessage(ref MSG msg);
        [DllImport("shell32.dll")] public static extern int SHQueryUserNotificationState(out int state);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
        [DllImport("user32.dll")] public static extern bool GetMonitorInfo(IntPtr hMon, ref MONITORINFO mi);
        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr hmon, int type, out uint dpiX, out uint dpiY);
        [DllImport("dwmapi.dll")] public static extern int DwmFlush();
        [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] public static extern uint timeEndPeriod(uint ms);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFOHEADER bmi, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateBitmap(int w, int h, uint planes, uint bpp, byte[] bits);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int pid);

        public const uint SPI_SETCURSORS = 0x57;
        public const uint SPI_GETCLIENTAREAANIMATION = 0x1042;
        public const uint OCR_NORMAL = 32512, OCR_IBEAM = 32513, OCR_WAIT = 32514, OCR_HAND = 32649, OCR_APPSTARTING = 32650, OCR_HELP = 32651;
    }

    // ---------------------------------------------------------------- settings
    class Settings
    {
        public static readonly string[] Themes = { "ocean", "synth", "terminal", "ember", "mono" };
        public static readonly string[] ThemeLabels = { "Ocean", "Synthwave", "Terminal", "Ember", "Mono" };
        public static readonly Color[] ThemeA = { Color.FromArgb(79, 227, 214), Color.FromArgb(255, 95, 210), Color.FromArgb(92, 255, 157), Color.FromArgb(255, 162, 76), Color.FromArgb(238, 242, 248) };
        public static readonly Color[] ThemeB = { Color.FromArgb(91, 140, 255), Color.FromArgb(255, 180, 84), Color.FromArgb(201, 255, 92), Color.FromArgb(255, 90, 110), Color.FromArgb(142, 154, 176) };
        public static readonly Color[] ThemeInk = { Color.FromArgb(4, 22, 26), Color.FromArgb(31, 6, 25), Color.FromArgb(3, 22, 10), Color.FromArgb(31, 12, 2), Color.FromArgb(11, 14, 20) };
        public static readonly string[] Trails = { "wave", "glyphs", "comet", "none" };

        public volatile int Theme;
        public volatile int Trail;
        public volatile bool Hud = true, Rulers, Ripple = true, Idle = true, Stretch = true, FirstRun = true;
        // volatile: the settings window writes these while the render thread reads them
        public volatile int TrailMs = 600;          // how much motion history the trail keeps
        public volatile float RingSize = 16;        // ring radius at 100% scale
        public volatile float Smoothing = 0.2f;     // 0.06 floaty ... 0.6 tight
        public volatile float WaveAmplitude = 1f;

        public readonly string Dir, FilePath;

        public Settings()
        {
            Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WaveCursor");
            FilePath = Path.Combine(Dir, "wavecursor.ini");
        }

        public Color A { get { return ThemeA[Theme]; } }
        public Color B { get { return ThemeB[Theme]; } }
        public Color Ink { get { return ThemeInk[Theme]; } }

        public void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                foreach (string raw in File.ReadAllLines(FilePath))
                {
                    int eq = raw.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = raw.Substring(0, eq).Trim().ToLowerInvariant(), v = raw.Substring(eq + 1).Trim();
                    float f;
                    bool on = v == "1" || v.ToLowerInvariant() == "true";
                    switch (k)
                    {
                        case "theme": Theme = Math.Max(0, Array.IndexOf(Themes, v.ToLowerInvariant())); break;
                        case "trail": Trail = Math.Max(0, Array.IndexOf(Trails, v.ToLowerInvariant())); break;
                        case "readout": Hud = on; break;
                        case "rulers": Rulers = on; break;
                        case "ripples": Ripple = on; break;
                        case "idle": Idle = on; break;
                        case "stretch": Stretch = on; break;
                        case "firstrun": FirstRun = on; break;
                        case "trailms": if (float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) TrailMs = (int)Clamp(f, 100, 2000); break;
                        case "ringsize": if (float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) RingSize = Clamp(f, 6, 48); break;
                        case "smoothing": if (float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) Smoothing = Clamp(f, 0.03f, 0.6f); break;
                        case "waveamplitude": if (float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) WaveAmplitude = Clamp(f, 0, 3); break;
                    }
                }
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        // The user-facing settings as key=value pairs, in file order (the settings window shows these).
        public List<KeyValuePair<string, string>> Pairs()
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            var l = new List<KeyValuePair<string, string>>();
            Action<string, string> add = delegate (string k, string v) { l.Add(new KeyValuePair<string, string>(k, v)); };
            add("theme", Themes[Theme]);
            add("trail", Trails[Trail]);
            add("readout", Hud ? "1" : "0");
            add("rulers", Rulers ? "1" : "0");
            add("ripples", Ripple ? "1" : "0");
            add("idle", Idle ? "1" : "0");
            add("stretch", Stretch ? "1" : "0");
            add("trailms", TrailMs.ToString(ci));
            add("ringsize", RingSize.ToString("0.##", ci));
            add("smoothing", Smoothing.ToString("0.###", ci));
            add("waveamplitude", WaveAmplitude.ToString("0.###", ci));
            return l;
        }

        public void ResetToDefaults()
        {
            var d = new Settings();
            Theme = d.Theme; Trail = d.Trail; Hud = d.Hud; Rulers = d.Rulers; Ripple = d.Ripple; Idle = d.Idle; Stretch = d.Stretch;
            TrailMs = d.TrailMs; RingSize = d.RingSize; Smoothing = d.Smoothing; WaveAmplitude = d.WaveAmplitude;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                var lines = new List<string>();
                lines.Add("; WaveCursor settings. Use the settings window (double-click the tray icon), or edit while it is closed.");
                foreach (var kv in Pairs()) lines.Add(kv.Key + "=" + kv.Value);
                lines.Add("firstrun=" + (FirstRun ? 1 : 0));
                File.WriteAllLines(FilePath, lines.ToArray());
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        public static float Clamp(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }
    }

    // ------------------------------------------------- click-through layered window
    class Layer : IDisposable
    {
        static N.WndProc proc;
        static bool registered;
        const string ClassName = "WaveCursorLayer";
        const uint WS_POPUP = 0x80000000;
        const uint EX_STYLE = 0x00080000 | 0x00000020 | 0x00000008 | 0x00000080 | 0x08000000; // LAYERED|TRANSPARENT|TOPMOST|TOOLWINDOW|NOACTIVATE

        // Demo reel: no windows; Present/Move only remember where DWM would have put the layer.
        public static bool DemoMode;
        int lastX, lastY, lastW, lastH;

        public readonly IntPtr Hwnd;
        readonly IntPtr dc;
        IntPtr dib, oldBmp;
        int capW, capH, oversized;
        Bitmap surface;
        Graphics g;
        bool shown;
        readonly SolidBrush clear = new SolidBrush(Color.FromArgb(0, 0, 0, 0));

        public Layer()
        {
            IntPtr inst = N.GetModuleHandle(null);
            if (!registered)
            {
                proc = new N.WndProc(N.DefWindowProc);
                var wc = new N.WNDCLASSEX();
                wc.cbSize = Marshal.SizeOf(typeof(N.WNDCLASSEX));
                wc.lpfnWndProc = Marshal.GetFunctionPointerForDelegate(proc);
                wc.hInstance = inst;
                wc.lpszClassName = ClassName;
                N.RegisterClassEx(ref wc);
                registered = true;
            }
            if (!DemoMode) Hwnd = N.CreateWindowEx(EX_STYLE, ClassName, "WaveCursor", WS_POPUP, 0, 0, 1, 1, IntPtr.Zero, IntPtr.Zero, inst, IntPtr.Zero);
            dc = N.CreateCompatibleDC(IntPtr.Zero);
        }

        public Graphics Begin(int w, int h)
        {
            if (w > capW || h > capH) { Allocate(Math.Max(w, capW), Math.Max(h, capH)); oversized = 0; }
            else if ((long)capW * capH > 1024L * 1024 && (long)capW * capH > 4L * w * h)
            {
                // a fast flick can need a screen-sized buffer for a moment; give it back afterwards
                if (++oversized > 240) { Allocate(w, h); oversized = 0; }
            }
            else oversized = 0;
            g.ResetTransform();
            g.ResetClip();
            g.CompositingMode = CompositingMode.SourceCopy;
            g.FillRectangle(clear, 0, 0, w, h);
            g.CompositingMode = CompositingMode.SourceOver;
            return g;
        }

        void Allocate(int w, int h)
        {
            w = (w + 63) & ~63;
            h = (h + 63) & ~63;
            if (g != null) { g.Dispose(); surface.Dispose(); N.SelectObject(dc, oldBmp); N.DeleteObject(dib); }
            var bi = new N.BITMAPINFOHEADER();
            bi.biSize = 40; bi.biWidth = w; bi.biHeight = -h; bi.biPlanes = 1; bi.biBitCount = 32;
            IntPtr bits;
            dib = N.CreateDIBSection(dc, ref bi, 0, out bits, IntPtr.Zero, 0);
            oldBmp = N.SelectObject(dc, dib);
            surface = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits);
            g = Graphics.FromImage(surface);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            capW = w; capH = h;
        }

        public void Present(int x, int y, int w, int h)
        {
            g.Flush(FlushIntention.Sync);
            Move(x, y, w, h);
        }

        public void Move(int x, int y, int w, int h)
        {
            lastX = x; lastY = y; lastW = w; lastH = h;
            if (DemoMode) { shown = true; return; }
            var dst = new N.POINT(x, y);
            var size = new N.SIZE(w, h);
            var src = new N.POINT(0, 0);
            var bf = new N.BLENDFUNCTION();
            bf.SourceConstantAlpha = 255;
            bf.AlphaFormat = 1; // AC_SRC_ALPHA
            N.UpdateLayeredWindow(Hwnd, IntPtr.Zero, ref dst, ref size, dc, ref src, 0, ref bf, 2);
            if (!shown) { N.ShowWindow(Hwnd, 4); shown = true; }
        }

        public bool Shown { get { return shown; } }
        public void Hide() { if (shown) { if (Hwnd != IntPtr.Zero) N.ShowWindow(Hwnd, 0); shown = false; } }
        public void Raise() { if (shown && Hwnd != IntPtr.Zero) N.SetWindowPos(Hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); }

        // Demo reel: composite this layer the way DWM would.
        public void DrawTo(Graphics target)
        {
            if (!shown || surface == null || lastW < 1 || lastH < 1) return;
            target.DrawImage(surface, new Rectangle(lastX, lastY, lastW, lastH), 0, 0, lastW, lastH, GraphicsUnit.Pixel);
        }

        public void Dispose()
        {
            if (g != null) { g.Dispose(); surface.Dispose(); N.SelectObject(dc, oldBmp); N.DeleteObject(dib); g = null; }
            N.DeleteDC(dc);
            if (Hwnd != IntPtr.Zero) N.DestroyWindow(Hwnd);
        }
    }

    class Ripple { public float X, Y, Max, Lw, Alpha; public double T0, Dur; public bool Wavy, B, Sonar; }
    class Particle { public float X, Y, Vx, Vy, G, Rot, Vr, Size; public double Life, Max; public string Ch; public bool B, Spark; }

    class PillLayout
    {
        public RectangleF Rect;
        public readonly List<string> Parts = new List<string>();
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<float> Widths = new List<float>();
        public Color Bg, Border;
    }

    // ---------------------------------------------------------------- renderer
    class Overlay
    {
        static readonly string[] Glyphs = { "0", "1", "{", "}", "<", ">", "/", ";", "=", "(", ")", "[", "]", "#", "$", "*", "=>", "</>", "&&", "||", "::", "++", "!=", "fn", "0x", "λ" };
        static readonly Color PillBg = Color.FromArgb(224, 8, 12, 21);
        static readonly Color PillFg = Color.FromArgb(201, 211, 230);
        static readonly Color PillDim = Color.FromArgb(135, 148, 173);

        readonly Settings cfg;
        readonly Stopwatch clock = Stopwatch.StartNew();
        Thread thread;
        volatile bool running;
        public volatile bool Paused;
        public volatile bool MeasureToggleRequested;
        readonly object toastLock = new object();
        string toastText;
        double toastUntil;

        Layer main, rulerTop, rulerLeft, lineV, lineH;
        IntPtr hArrow, hHand, hIBeam, hWait, hApp, hHelp;

        float px, py, ppx, ppy, speed;
        bool has, showing, downL, downR, wasPaused, fullscreen;
        double lastMove, lastPressT = -1e9, lastSonar, lastRaise, lastRender = -1e9, lastFullscreenCheck = -1e9;
        float lastPressX, lastPressY;
        string state = "default";

        float sx, sy, svx, svy, sw = 32, sa, press = 1;

        readonly PointF[] trail = new PointF[400];
        int trailCount;
        readonly float[] nx = new float[400], ny = new float[400];
        float frameMs = 16.667f;
        readonly List<Ripple> ripples = new List<Ripple>();
        readonly List<Particle> particles = new List<Particle>();
        bool measuring;
        float mx, my, spawnAcc;

        float scale = 1;
        IntPtr lastMon;
        N.RECT mon;
        readonly Random rng = new Random();
        Font hudFont, glyphFont, rulerFont;
        float fontScale = -1;
        readonly Pen pen = new Pen(Color.White, 1);
        readonly SolidBrush brush = new SolidBrush(Color.White);
        readonly StringFormat typo, centered;
        Graphics measureG;
        string rulerKeyX = "", rulerKeyY = "", lineKey = "";

        public Overlay(Settings cfg)
        {
            this.cfg = cfg;
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            pen.LineJoin = LineJoin.Round;
            typo = (StringFormat)StringFormat.GenericTypographic.Clone();
            typo.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
            centered = (StringFormat)StringFormat.GenericTypographic.Clone();
            centered.Alignment = StringAlignment.Center;
            centered.LineAlignment = StringAlignment.Center;
            measureG = Graphics.FromImage(new Bitmap(4, 4));
            measureG.TextRenderingHint = TextRenderingHint.AntiAlias;
        }

        public void Start()
        {
            running = true;
            thread = new Thread(Loop);
            thread.IsBackground = true;
            thread.Name = "WaveCursor render";
            thread.Start();
        }

        public void Stop()
        {
            running = false;
            if (thread != null) thread.Join(1500);
        }

        public void Toast(string text)
        {
            lock (toastLock) { toastText = text; toastUntil = Now() + 1500; }
        }

        double Now() { return Demo != null ? demoNow : clock.Elapsed.TotalMilliseconds; }

        // Scripted pointer for the demo reel (WaveCursor.exe --demo <folder>).
        public DemoInput Demo;
        double demoNow;
        bool reduced;
        double lastMotionCheck = -1e9;

        // Windows "Animation effects" (Settings > Accessibility > Visual effects). When it is
        // off: no spring, wave, sparks, glyphs, stretch, spinning ticks or idle animation.
        static bool AnimationsEnabled()
        {
            int on;
            return !N.SystemParametersInfoGet(N.SPI_GETCLIENTAREAANIMATION, 0, out on, 0) || on != 0;
        }

        public void InitDemo()
        {
            main = new Layer(); rulerTop = new Layer(); rulerLeft = new Layer(); lineV = new Layer(); lineH = new Layer();
        }

        public void DemoStep(double now, float dt)
        {
            demoNow = now;
            frameMs = dt;
            Frame(now, dt);
        }

        public void Composite(Graphics g)
        {
            lineV.DrawTo(g); lineH.DrawTo(g); rulerTop.DrawTo(g); rulerLeft.DrawTo(g); main.DrawTo(g);
        }

        public void DisposeDemo()
        {
            main.Dispose(); rulerTop.Dispose(); rulerLeft.Dispose(); lineV.Dispose(); lineH.Dispose();
        }
        static float Ease(float k, float rate) { return 1f - (float)Math.Pow(1 - rate, k); }
        static Color A(Color c, float alpha) { int a = (int)Math.Round(Settings.Clamp(alpha, 0, 1) * 255); return Color.FromArgb(a, c.R, c.G, c.B); }
        static Color Mix(Color a, Color b, float t) { return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }

        void Loop()
        {
            main = new Layer(); rulerTop = new Layer(); rulerLeft = new Layer(); lineV = new Layer(); lineH = new Layer();
            hArrow = N.LoadCursor(IntPtr.Zero, new IntPtr(32512));
            hIBeam = N.LoadCursor(IntPtr.Zero, new IntPtr(32513));
            hWait = N.LoadCursor(IntPtr.Zero, new IntPtr(32514));
            hHand = N.LoadCursor(IntPtr.Zero, new IntPtr(32649));
            hApp = N.LoadCursor(IntPtr.Zero, new IntPtr(32650));
            hHelp = N.LoadCursor(IntPtr.Zero, new IntPtr(32651));
            N.timeBeginPeriod(1);   // precise short sleeps; on Windows 10 2004+ this only affects this process
            double last = Now();
            bool presented = false;
            while (running)
            {
                // After drawing, wait for the display (DwmFlush) so motion is paced to the
                // refresh rate. When this pass drew nothing, DWM may have nothing to compose
                // and DwmFlush could stall, so take a short nap and look at the pointer again.
                if (presented) { if (N.DwmFlush() != 0) Thread.Sleep(8); }
                else Thread.Sleep(Paused || fullscreen || !has || !showing ? 12 : 5);
                Pump();
                double now = Now();
                float dt = (float)Math.Min(50, Math.Max(1, now - last));
                last = now;
                frameMs += (dt - frameMs) * 0.05f;
                presented = false;
                try { presented = Frame(now, dt); }
                catch (Exception ex) { Program.Log(ex); Thread.Sleep(50); }
            }
            N.timeEndPeriod(1);
            main.Dispose(); rulerTop.Dispose(); rulerLeft.Dispose(); lineV.Dispose(); lineH.Dispose();
        }

        // Nothing is moving fast: the pointer has rested long enough for the trail and
        // spring to settle, and no click effects or toasts are playing.
        bool Calm(double now)
        {
            if (now - lastMove < Math.Max(cfg.TrailMs, 900) || downL || downR || particles.Count > 0) return false;
            foreach (var r in ripples) if (!r.Sonar) return false;
            lock (toastLock) { if (now < toastUntil) return false; }
            return true;
        }

        static void Pump()
        {
            N.MSG msg;
            while (N.PeekMessage(out msg, IntPtr.Zero, 0, 0, 1)) { N.TranslateMessage(ref msg); N.DispatchMessage(ref msg); }
        }

        void HideAll()
        {
            main.Hide(); rulerTop.Hide(); rulerLeft.Hide(); lineV.Hide(); lineH.Hide();
            rulerKeyX = rulerKeyY = "";
        }

        // Returns true when it drew something this pass.
        bool Frame(double now, float dt)
        {
            float k = dt / 16.667f;
            if (Demo == null && now - lastMotionCheck > 2000)
            {
                lastMotionCheck = now;
                try { reduced = !AnimationsEnabled(); } catch (Exception) { reduced = false; }
            }
            if (Demo == null && now - lastFullscreenCheck > 1000)
            {
                lastFullscreenCheck = now;
                int qs;
                // 3 = exclusive full-screen Direct3D app, 4 = presentation mode
                try { fullscreen = N.SHQueryUserNotificationState(out qs) == 0 && (qs == 3 || qs == 4); }
                catch (Exception) { fullscreen = false; }
            }
            if (Paused || fullscreen) { if (!wasPaused) { HideAll(); wasPaused = true; } return false; }
            if (wasPaused) { wasPaused = false; has = false; trailCount = 0; ripples.Clear(); particles.Clear(); }

            float x, y;
            IntPtr hCursor = IntPtr.Zero;
            if (Demo != null) { showing = Demo.Showing; x = Demo.X; y = Demo.Y; }
            else
            {
                var ci = new N.CURSORINFO();
                ci.cbSize = Marshal.SizeOf(typeof(N.CURSORINFO));
                if (!N.GetCursorInfo(ref ci)) { HideAll(); has = false; return false; }
                showing = (ci.flags & 1) != 0;
                x = ci.pt.X; y = ci.pt.Y; hCursor = ci.hCursor;
            }
            if (!has) { has = true; px = ppx = sx = x; py = ppy = sy = y; svx = svy = 0; lastMove = now; }
            if (x != px || y != py) lastMove = now;
            px = x; py = y;
            float dx = px - ppx, dy = py - ppy;
            ppx = px; ppy = py;
            float inst = (float)Math.Sqrt(dx * dx + dy * dy) / k;
            speed += (inst - speed) * Ease(k, 0.3f);

            UpdateMonitor();
            state = Demo != null ? Demo.State : Classify(hCursor);
            bool ringState = state == "default" || state == "link" || state == "working" || state == "help";
            bool idle = cfg.Idle && !reduced && showing && state == "default" && now - lastMove > 2600;

            Clicks(now);
            if (MeasureToggleRequested)
            {
                MeasureToggleRequested = false;
                measuring = !measuring;
                mx = px; my = py;
            }
            UpdateShape(now, k, idle, ringState);
            PushTrail();
            SpawnGlyphs(dx, dy);
            if (idle)
            {
                if (now - lastSonar > 1800) { lastSonar = now; AddRipple(sx, sy, 52 * scale, 1500, 0, false, false, 0.55f, 1f * scale).Sonar = true; }
            }
            else lastSonar = now - 900;

            if (Demo == null && now - lastRaise > 400)
            {
                lastRaise = now;
                lineV.Raise(); lineH.Raise(); rulerTop.Raise(); rulerLeft.Raise(); main.Raise();
            }

            // While calm, only slow things animate (orbiting ticks, idle breathing, sonar),
            // so ~30 fps is plenty; the pointer is still checked every few milliseconds.
            if (Calm(now) && now - lastRender < 33) return false;
            lastRender = now;
            bool drew = Render(now, dt, k, idle);
            drew |= Rulers();
            return drew;
        }

        void UpdateMonitor()
        {
            if (Demo != null) { mon = Demo.Bounds; scale = Demo.Scale; }
            else
            {
                IntPtr m = N.MonitorFromPoint(new N.POINT((int)px, (int)py), 2);
                if (m == lastMon) return;
                lastMon = m;
                var mi = new N.MONITORINFO();
                mi.cbSize = Marshal.SizeOf(typeof(N.MONITORINFO));
                N.GetMonitorInfo(m, ref mi);
                mon = mi.rcMonitor;
                uint dx, dy;
                try { if (N.GetDpiForMonitor(m, 0, out dx, out dy) == 0) scale = dx / 96f; }
                catch (Exception) { scale = 1; }
            }
            if (Math.Abs(fontScale - scale) > 0.01f)
            {
                fontScale = scale;
                if (hudFont != null) { hudFont.Dispose(); glyphFont.Dispose(); rulerFont.Dispose(); }
                FontFamily fam = PickFamily();
                hudFont = new Font(fam, 11.5f * scale, FontStyle.Regular, GraphicsUnit.Pixel);
                glyphFont = new Font(fam, 12.5f * scale, FontStyle.Bold, GraphicsUnit.Pixel);
                rulerFont = new Font(fam, 9f * scale, FontStyle.Regular, GraphicsUnit.Pixel);
                rulerKeyX = rulerKeyY = lineKey = "";
            }
        }

        public static FontFamily PickFamily()
        {
            foreach (string name in new[] { "Cascadia Mono", "Cascadia Code", "JetBrains Mono", "Consolas" })
            {
                try { return new FontFamily(name); } catch (ArgumentException) { }
            }
            return FontFamily.GenericMonospace;
        }

        string Classify(IntPtr h)
        {
            if (h == IntPtr.Zero) return "hidden";
            if (h == hArrow) return "default";
            if (h == hHand) return "link";
            if (h == hIBeam) return "text";
            if (h == hApp) return "working";
            if (h == hHelp) return "help";
            if (h == hWait) return "busy";
            return "other";
        }

        void Clicks(double now)
        {
            bool l = Demo != null ? Demo.Left : (N.GetAsyncKeyState(0x01) & 0x8000) != 0;
            bool r = Demo != null ? Demo.Right : (N.GetAsyncKeyState(0x02) & 0x8000) != 0;
            if (l && !downL) Press(now, false);
            if (r && !downR) Press(now, true);
            downL = l; downR = r;
        }

        void Press(double now, bool right)
        {
            if (!cfg.Ripple || !showing) return;
            float s = scale;
            bool dbl = !right && now - lastPressT < N.GetDoubleClickTime() && Math.Abs(px - lastPressX) < 6 * s && Math.Abs(py - lastPressY) < 6 * s;
            if (!right) { lastPressT = dbl ? -1e9 : now; lastPressX = px; lastPressY = py; }
            AddRipple(px, py, 44 * s, 640, 0, true, right, 1f, 1.8f * s);
            AddRipple(px, py, 72 * s, 820, 80, false, right, 0.45f, 1f * s);
            if (dbl) AddRipple(px, py, 96 * s, 900, 0, true, true, 1f, 1.4f * s);
            if (reduced) return;
            for (int i = 0; i < 8; i++)
            {
                double a = i / 8.0 * Math.PI * 2 + rng.NextDouble() * 0.3, sp = (2.6 + rng.NextDouble() * 1.8) * s;
                var p = new Particle();
                p.Spark = true; p.X = px; p.Y = py; p.Vx = (float)(Math.Cos(a) * sp); p.Vy = (float)(Math.Sin(a) * sp);
                p.Life = p.Max = 360; p.B = right;
                AddParticle(p);
            }
        }

        Ripple AddRipple(float x, float y, float max, double dur, double delay, bool wavy, bool b, float alpha, float lw)
        {
            var r = new Ripple();
            r.X = x; r.Y = y; r.Max = max; r.Dur = dur; r.T0 = Now() + delay; r.Wavy = wavy; r.B = b; r.Alpha = alpha; r.Lw = lw;
            ripples.Add(r);
            if (ripples.Count > 40) ripples.RemoveAt(0);
            return r;
        }

        void AddParticle(Particle p)
        {
            if (p.Ch == null) p.Ch = Glyphs[rng.Next(Glyphs.Length)];
            particles.Add(p);
            if (particles.Count > 180) particles.RemoveAt(0);
        }

        void UpdateShape(double now, float k, bool idle, bool ringState)
        {
            float s = scale, R = cfg.RingSize * s;
            float tw = R * 2, stiff = cfg.Smoothing;
            if (state == "link") tw = R * 2.6f;
            if (idle) tw += (float)Math.Sin(now / 380) * 4.8f * s;
            press += ((downL || downR ? 0.8f : 1f) - press) * Ease(k, 0.35f);
            tw *= press;
            float c = Math.Min(0.98f, 1.24f * (float)Math.Sqrt(stiff));
            int steps = Math.Max(1, (int)Math.Ceiling(k));
            float kk = k / steps;
            if (reduced) { sx = px; sy = py; svx = svy = 0; steps = 0; }
            for (int i = 0; i < steps; i++)
            {
                svx += ((px - sx) * stiff - c * svx) * kk;
                svy += ((py - sy) * stiff - c * svy) * kk;
                sx += svx * kk;
                sy += svy * kk;
            }
            sw += (tw - sw) * Ease(k, 0.26f);
            bool vis = has && showing && ringState;
            sa += ((vis ? 1f : 0f) - sa) * Ease(k, 0.25f);
        }

        int TrailLen() { return Math.Max(4, Math.Min(trail.Length, (int)(cfg.TrailMs / Math.Max(4f, frameMs)))); }

        void PushTrail()
        {
            int len = TrailLen();
            int n = Math.Min(trailCount + 1, len);
            for (int i = n - 1; i > 0; i--) trail[i] = trail[i - 1];
            trail[0] = new PointF(px, py);
            trailCount = n;
        }

        float TrailSpan()
        {
            float span = 0;
            for (int i = 1; i < trailCount; i++) span += Math.Abs(trail[i].X - trail[i - 1].X) + Math.Abs(trail[i].Y - trail[i - 1].Y);
            return span;
        }

        void SpawnGlyphs(float dx, float dy)
        {
            if (Settings.Trails[cfg.Trail] != "glyphs" || !showing || reduced) { spawnAcc = 0; return; }
            float s = scale;
            spawnAcc += (float)Math.Sqrt(dx * dx + dy * dy);
            while (spawnAcc > 18 * s)
            {
                spawnAcc -= 18 * s;
                var p = new Particle();
                p.X = px + (float)(rng.NextDouble() - 0.5) * 6 * s;
                p.Y = py + (float)(rng.NextDouble() - 0.5) * 6 * s;
                p.Vx = (float)(rng.NextDouble() - 0.5) * 0.8f * s - dx * 0.03f;
                p.Vy = (float)(rng.NextDouble() - 0.5) * 0.8f * s - dy * 0.03f - 0.2f * s;
                p.G = -0.01f * s;
                p.Life = p.Max = 700 + rng.NextDouble() * 500;
                p.B = rng.NextDouble() > 0.55;
                p.Size = 1;
                p.Vr = (float)(rng.NextDouble() - 0.5) * 3.4f;
                AddParticle(p);
            }
        }

        void UpdateParticles(float dt, float k)
        {
            float drag = (float)Math.Pow(0.97, k);
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var p = particles[i];
                p.Life -= dt;
                if (p.Life <= 0) { particles.RemoveAt(i); continue; }
                p.X += p.Vx * k; p.Y += p.Vy * k;
                p.Vx *= drag; p.Vy = p.Vy * drag + p.G * k;
                p.Rot += p.Vr * k;
            }
        }

        // ------------------------------------------------------------ main layer
        bool Render(double now, float dt, float k, bool idle)
        {
            UpdateParticles(dt, k);
            for (int i = ripples.Count - 1; i >= 0; i--) if (now - ripples[i].T0 >= ripples[i].Dur) ripples.RemoveAt(i);

            float s = scale;
            bool live = has && showing;
            string trailMode = Settings.Trails[cfg.Trail];
            bool drawTrail = live && !reduced && (trailMode == "wave" || trailMode == "comet") && TrailSpan() > 2;
            string toast = null;
            lock (toastLock) { if (now < toastUntil) toast = toastText; }

            PillLayout hud = null, toastPill = null, measurePill = null;
            if (live && cfg.Hud && (sa > 0.05f || state == "text" || state == "other" || state == "busy")) hud = HudLayout(now, idle);
            if (toast != null) toastPill = ToastLayout(toast, hud);
            if (live && measuring) measurePill = MeasureLayout();

            bool busy = sa > 0.005f || particles.Count > 0 || ripples.Count > 0 || drawTrail || hud != null || toastPill != null || measurePill != null;
            if (!busy) { main.Hide(); return false; }

            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            Action<float, float, float> inc = (ix, iy, pad) =>
            {
                if (ix - pad < minX) minX = ix - pad;
                if (iy - pad < minY) minY = iy - pad;
                if (ix + pad > maxX) maxX = ix + pad;
                if (iy + pad > maxY) maxY = iy + pad;
            };
            if (sa > 0.005f) inc(sx, sy, sw * 0.7f + 22 * s);
            if (drawTrail) { float pad = 16 * s * Math.Max(0.4f, cfg.WaveAmplitude) + 4; for (int i = 0; i < trailCount; i++) inc(trail[i].X, trail[i].Y, pad); }
            foreach (var r in ripples) inc(r.X, r.Y, r.Max + 10 * s);
            foreach (var p in particles) inc(p.X, p.Y, 18 * s);
            foreach (var pill in new[] { hud, toastPill, measurePill })
            {
                if (pill == null) continue;
                inc(pill.Rect.Left, pill.Rect.Top, 2);
                inc(pill.Rect.Right, pill.Rect.Bottom, 2);
            }
            if (measurePill != null) { inc(mx, my, 10 * s); inc(px, py, 10 * s); }

            int bx = (int)Math.Floor(minX), by = (int)Math.Floor(minY);
            int bw = Math.Min(8192, (int)Math.Ceiling(maxX) - bx + 1), bh = Math.Min(8192, (int)Math.Ceiling(maxY) - by + 1);
            if (bw < 1 || bh < 1) { main.Hide(); return false; }

            Graphics g = main.Begin(bw, bh);
            g.TranslateTransform(-bx, -by);
            Color a = cfg.A, b = cfg.B;

            if (drawTrail) { if (trailMode == "wave") DrawWave(g, now, a, b); else DrawComet(g, a, b); }
            DrawParticles(g, a, b);
            DrawRipples(g, now, a, b);
            if (measurePill != null) DrawMeasure(g, a, b, measurePill);
            DrawRing(g, now, a, b);
            if (hud != null) DrawPill(g, hud);
            if (toastPill != null) DrawPill(g, toastPill);
            main.Present(bx, by, bw, bh);
            return true;
        }

        PillLayout NewPill(Color bg, Color border)
        {
            var p = new PillLayout();
            p.Bg = bg; p.Border = border;
            return p;
        }

        void AddPart(PillLayout p, string text, Color color)
        {
            p.Parts.Add(text);
            p.Colors.Add(color);
            p.Widths.Add(TextWidth(text));
        }

        // The readout changes every frame but repeats the same few strings, so remember widths.
        readonly Dictionary<string, float> widths = new Dictionary<string, float>();
        Font widthsFont;

        float TextWidth(string text)
        {
            if (widthsFont != hudFont || widths.Count > 4000) { widths.Clear(); widthsFont = hudFont; }
            float w;
            if (!widths.TryGetValue(text, out w))
            {
                w = measureG.MeasureString(text, hudFont, 10000, typo).Width;
                widths[text] = w;
            }
            return w;
        }

        void FitPill(PillLayout p)
        {
            float w = 14 * scale, h = (float)Math.Ceiling(hudFont.Size * 1.75f);
            foreach (float pw in p.Widths) w += pw;
            p.Rect = new RectangleF(0, 0, (float)Math.Ceiling(w), h);
        }

        void Place(PillLayout p, float x, float y)
        {
            p.Rect.X = (float)Math.Round(x);
            p.Rect.Y = (float)Math.Round(y);
        }

        PillLayout HudLayout(double now, bool idle)
        {
            float s = scale;
            var p = NewPill(PillBg, A(cfg.A, 0.4f));
            Color a = cfg.A, sep = Color.FromArgb(71, 83, 107);
            AddPart(p, ((int)px).ToString(), a);
            AddPart(p, ",", PillDim);
            AddPart(p, ((int)py).ToString(), a);
            string extra = null;
            if (state == "link" || state == "text" || state == "help" || state == "working" || state == "busy") extra = state;
            if (extra != null) { AddPart(p, "  |  ", sep); AddPart(p, extra, PillFg); }
            if (measuring) { AddPart(p, "  |  ", sep); AddPart(p, "measuring", PillFg); }
            if (idle) { AddPart(p, "  |  ", sep); AddPart(p, ((long)(now / 530)) % 2 == 0 ? "idle_" : "idle ", PillFg); }
            FitPill(p);
            float x = px + 20 * s, y = py + 22 * s;
            if (x + p.Rect.Width > mon.Right - 6) x = px - 20 * s - p.Rect.Width;
            if (y + p.Rect.Height > mon.Bottom - 6) y = py - 22 * s - p.Rect.Height;
            Place(p, x, y);
            return p;
        }

        PillLayout ToastLayout(string text, PillLayout hud)
        {
            float s = scale;
            var p = NewPill(cfg.A, Color.Transparent);
            AddPart(p, text, cfg.Ink);
            FitPill(p);
            float x = px + 18 * s, y = py - 26 * s - p.Rect.Height;
            if (x + p.Rect.Width > mon.Right - 6) x = px - 18 * s - p.Rect.Width;
            if (y < mon.Top + 6) y = py + 28 * s + (hud != null ? hud.Rect.Height + 6 : 0);
            Place(p, Math.Max(mon.Left + 6, x), y);
            return p;
        }

        PillLayout MeasureLayout()
        {
            float dx = px - mx, dy = py - my, d = (float)Math.Sqrt(dx * dx + dy * dy);
            int deg = (int)Math.Round((Math.Atan2(-dy, dx) * 180 / Math.PI + 360) % 360);
            var p = NewPill(PillBg, A(cfg.A, 0.4f));
            AddPart(p, ((int)Math.Round(d)) + " px", cfg.A);
            AddPart(p, "   " + Math.Abs((int)Math.Round(dx)) + "×" + Math.Abs((int)Math.Round(dy)), PillFg);
            AddPart(p, "   " + deg + "°", PillDim);
            FitPill(p);
            Place(p, (mx + px) / 2 - p.Rect.Width / 2, (my + py) / 2 - 30 * scale);
            return p;
        }

        void DrawPill(Graphics g, PillLayout p)
        {
            RectangleF r = p.Rect;
            using (var path = RoundRect(r, 4 * scale))
            {
                brush.Color = p.Bg;
                g.FillPath(brush, path);
                if (p.Border.A > 0) { pen.Color = p.Border; pen.Width = 1; g.DrawPath(pen, path); }
            }
            float x = r.X + 7 * scale, cy = r.Y + r.Height / 2;
            float th = hudFont.GetHeight(g);
            for (int i = 0; i < p.Parts.Count; i++)
            {
                brush.Color = p.Colors[i];
                g.DrawString(p.Parts[i], hudFont, brush, x, cy - th / 2 + 0.5f, typo);
                x += p.Widths[i];
            }
        }

        static GraphicsPath RoundRect(RectangleF r, float rad)
        {
            var path = new GraphicsPath();
            float d = rad * 2;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        // Two strands half a period apart plus a faint centre line: a helix of sine
        // waves that travels down the tail and grows with pointer speed.
        void DrawWave(Graphics g, double now, Color a, Color b)
        {
            int n = trailCount;
            float s = scale, lx = 0, ly = -1;
            for (int i = 0; i < n; i++)
            {
                PointF p0 = trail[Math.Max(0, i - 1)], p1 = trail[Math.Min(n - 1, i + 1)];
                float dx = p1.X - p0.X, dy = p1.Y - p0.Y, L = (float)Math.Sqrt(dx * dx + dy * dy);
                if (L > 0.01f) { lx = -dy / L; ly = dx / L; }
                nx[i] = lx; ny[i] = ly;
            }
            float frameK = frameMs / 16.667f;
            float amp = 10 * s * cfg.WaveAmplitude * Settings.Clamp(0.3f + speed / (16 * s), 0.3f, 1.2f);
            double t = now * 0.011;
            float[] ph = { 0, (float)Math.PI, (float)Math.PI / 2 };
            float[] widths = { 2.2f, 1.7f, 1f };
            float[] alphas = { 0.95f, 0.85f, 0.35f };
            float[] amps = { 1f, 1f, 0.5f };
            for (int sIdx = 0; sIdx < 3; sIdx++)
            {
                Color col = sIdx == 1 ? b : a;
                float qx = trail[0].X, qy = trail[0].Y;
                for (int i = 1; i < n; i++)
                {
                    float u = i / (float)(n - 1);
                    float env = (float)Math.Sin(Math.PI * Math.Pow(u, 0.7));
                    float off = (float)Math.Sin(t - i * frameK * 0.45 + ph[sIdx]) * amp * env * amps[sIdx];
                    float x = trail[i].X + nx[i] * off, y = trail[i].Y + ny[i] * off;
                    pen.Color = A(col, alphas[sIdx] * (float)Math.Pow(1 - u, 1.1));
                    pen.Width = Math.Max(0.5f, widths[sIdx] * s * (1 - u * 0.75f));
                    g.DrawLine(pen, qx, qy, x, y);
                    qx = x; qy = y;
                }
            }
        }

        void DrawComet(Graphics g, Color a, Color b)
        {
            int n = trailCount;
            float s = scale;
            var pts = new PointF[n];
            Array.Copy(trail, pts, n);
            pen.Color = A(a, 0.12f);
            pen.Width = 9 * s;
            if (n > 1) g.DrawLines(pen, pts);
            for (int i = 1; i < n; i++)
            {
                float u = i / (float)(n - 1);
                pen.Color = A(Mix(a, b, u), (float)Math.Pow(1 - u, 1.2));
                pen.Width = (3.2f * (1 - u) + 0.4f) * s;
                g.DrawLine(pen, trail[i - 1], trail[i]);
            }
        }

        void DrawParticles(Graphics g, Color a, Color b)
        {
            foreach (var p in particles)
            {
                float al = (float)Math.Min(1, p.Life / p.Max * 1.6);
                Color col = p.B ? b : a;
                if (p.Spark)
                {
                    pen.Color = A(col, al);
                    pen.Width = 1.5f * scale;
                    g.DrawLine(pen, p.X, p.Y, p.X - p.Vx * 2.6f, p.Y - p.Vy * 2.6f);
                }
                else
                {
                    var st = g.Save();
                    g.TranslateTransform(p.X, p.Y);
                    g.RotateTransform(p.Rot);
                    brush.Color = A(col, al);
                    g.DrawString(p.Ch, glyphFont, brush, 0, 0, centered);
                    g.Restore(st);
                }
            }
        }

        void DrawRipples(Graphics g, double now, Color a, Color b)
        {
            foreach (var rp in ripples)
            {
                double p = (now - rp.T0) / rp.Dur;
                if (p < 0 || p >= 1) continue;
                float e = 1 - (float)Math.Pow(1 - p, 3);
                float rad = 3 * scale + e * rp.Max;
                float al = (float)Math.Pow(1 - p, 1.5) * rp.Alpha;
                pen.Color = A(rp.B ? b : a, al);
                pen.Width = Math.Max(0.5f, rp.Lw * (1 - (float)p * 0.6f));
                if (rp.Wavy && !reduced)
                {
                    const int steps = 72;
                    var pts = new PointF[steps + 1];
                    float amp = 3.2f * scale * (1 - (float)p);
                    for (int j = 0; j <= steps; j++)
                    {
                        double ang = j / (double)steps * Math.PI * 2;
                        double rr = rad + Math.Sin(ang * 9 + p * 16) * amp;
                        pts[j] = new PointF((float)(rp.X + Math.Cos(ang) * rr), (float)(rp.Y + Math.Sin(ang) * rr));
                    }
                    g.DrawLines(pen, pts);
                }
                else g.DrawEllipse(pen, rp.X - rad, rp.Y - rad, rad * 2, rad * 2);
            }
        }

        void DrawMeasure(Graphics g, Color a, Color b, PillLayout pill)
        {
            float s = scale, dx = px - mx, dy = py - my, d = (float)Math.Sqrt(dx * dx + dy * dy);
            pen.Color = A(b, 0.55f);
            pen.Width = 1;
            pen.DashStyle = DashStyle.Dash;
            g.DrawRectangle(pen, Math.Min(mx, px), Math.Min(my, py), Math.Abs(dx), Math.Abs(dy));
            pen.DashStyle = DashStyle.Solid;
            pen.Color = a;
            pen.Width = 1.4f * s;
            g.DrawLine(pen, mx, my, px, py);
            if (d > 1)
            {
                float tx = -dy / d * 6 * s, ty = dx / d * 6 * s;
                g.DrawLine(pen, mx - tx, my - ty, mx + tx, my + ty);
                g.DrawLine(pen, px - tx, py - ty, px + tx, py + ty);
            }
            brush.Color = a;
            g.FillEllipse(brush, mx - 3 * s, my - 3 * s, 6 * s, 6 * s);
            DrawPill(g, pill);
        }

        void DrawRing(Graphics g, double now, Color a, Color b)
        {
            if (sa < 0.01f) return;
            float s = scale, rad = Math.Max(1, sw / 2);
            var saved = g.Save();
            g.TranslateTransform(sx, sy);
            float sp = (float)Math.Sqrt(svx * svx + svy * svy);
            if (cfg.Stretch && !reduced && sp > 0.3f)
            {
                float ang = (float)(Math.Atan2(svy, svx) * 180 / Math.PI);
                float str = Math.Min(sp / (40 * s), 0.32f);
                g.RotateTransform(ang);
                g.ScaleTransform(1 + str, 1 - str * 0.55f);
                g.RotateTransform(-ang);
            }
            bool link = state == "link";
            brush.Color = A(a, sa * (link ? 0.16f : 0.05f));
            g.FillEllipse(brush, -rad, -rad, rad * 2, rad * 2);
            Color dark = Color.FromArgb((int)(sa * 110), 0, 0, 0);
            double rot = reduced ? 0 : now / 1800.0 * (link ? 2.2 : 1) * 180 / Math.PI;

            for (int pass = 0; pass < 2; pass++)
            {
                pen.Color = pass == 0 ? dark : A(a, sa * 0.95f);
                pen.Width = (pass == 0 ? 3.6f : 1.6f) * s;
                g.DrawEllipse(pen, -rad, -rad, rad * 2, rad * 2);
                for (int i = 0; i < 4; i++)
                {
                    double ang = (rot + i * 90) * Math.PI / 180;
                    float ca = (float)Math.Cos(ang), sn = (float)Math.Sin(ang);
                    g.DrawLine(pen, ca * (rad + 2.8f * s), sn * (rad + 2.8f * s), ca * (rad + 7f * s), sn * (rad + 7f * s));
                }
                if (state == "working")
                {
                    float or = rad + 11 * s;
                    float start = reduced ? 270f : (float)((now / 1200.0 * 360) % 360);
                    if (pass == 1) pen.Color = A(a, sa);
                    g.DrawArc(pen, -or, -or, or * 2, or * 2, start, 75);
                    if (pass == 1) pen.Color = A(b, sa);
                    g.DrawArc(pen, -or, -or, or * 2, or * 2, start + 180, 75);
                }
            }
            g.Restore(saved);
        }

        // ------------------------------------------------------------ rulers
        // Pixel rulers along the top and left edge of the monitor under the pointer,
        // plus dashed crosshair lines. Each is its own small layer, so moving the
        // pointer only redraws a 20 px strip instead of the whole screen.
        bool Rulers()
        {
            if (!cfg.Rulers || !has || !showing)
            {
                rulerTop.Hide(); rulerLeft.Hide(); lineV.Hide(); lineH.Hide();
                rulerKeyX = rulerKeyY = "";
                return false;
            }
            int RS = (int)Math.Round(20 * scale);
            int ml = mon.Left, mt = mon.Top, mw = mon.Right - mon.Left, mh = mon.Bottom - mon.Top;
            int ix = (int)px, iy = (int)py;
            string monKey = "," + cfg.Theme + "," + ml + "," + mt + "," + mw + "," + mh + "," + RS;

            string kx = ix + monKey;
            if (kx != rulerKeyX) { rulerKeyX = kx; DrawRuler(rulerTop, true, ml, mt, mw, mh, RS, ix); }
            string ky = iy + monKey;
            if (ky != rulerKeyY) { rulerKeyY = ky; DrawRuler(rulerLeft, false, ml, mt, mw, mh, RS, iy); }

            if (monKey != lineKey)
            {
                lineKey = monKey;
                brush.Color = A(cfg.A, 0.5f);
                int lv = mh - RS, lh = mw - RS;
                Graphics gv = lineV.Begin(1, lv);
                for (int y = 0; y < lv; y += 8) gv.FillRectangle(brush, 0, y, 1, Math.Min(3, lv - y));
                lineV.Present(-30000, -30000, 1, lv);
                Graphics gh = lineH.Begin(lh, 1);
                for (int x = 0; x < lh; x += 8) gh.FillRectangle(brush, x, 0, Math.Min(3, lh - x), 1);
                lineH.Present(-30000, -30000, lh, 1);
            }
            lineV.Move(ix, mt + RS, 1, mh - RS);
            lineH.Move(ml + RS, iy, mw - RS, 1);
            return true;
        }

        void DrawRuler(Layer layer, bool top, int ml, int mt, int mw, int mh, int RS, int screenPos)
        {
            int len = top ? mw : mh - RS;               // the left ruler starts below the top one
            int w = top ? mw : RS, h = top ? RS : mh - RS;
            int start = top ? ml : mt + RS;             // screen coordinate of pixel 0 along the ruler
            Color a = cfg.A, ink = cfg.Ink;
            Graphics g = layer.Begin(w, h);
            brush.Color = Color.FromArgb(222, 8, 12, 21);
            g.FillRectangle(brush, 0, 0, w, h);
            brush.Color = A(a, 0.35f);
            if (top) g.FillRectangle(brush, 0, RS - 1, w, 1); else g.FillRectangle(brush, RS - 1, 0, 1, h);

            brush.Color = Color.FromArgb(96, 190, 202, 226);
            int first = (int)Math.Ceiling(start / 10.0) * 10;
            for (int coord = first; coord < start + len; coord += 10)
            {
                int i = coord - start;
                int l = coord % 100 == 0 ? RS : coord % 50 == 0 ? (int)(RS * 0.45f) : (int)(RS * 0.22f);
                if (top) g.FillRectangle(brush, i, RS - l, 1, l); else g.FillRectangle(brush, RS - l, i, l, 1);
            }

            brush.Color = Color.FromArgb(160, 190, 202, 226);
            for (int coord = (int)Math.Ceiling(start / 100.0) * 100; coord < start + len; coord += 100)
            {
                int i = coord - start;
                if (top) g.DrawString(coord.ToString(), rulerFont, brush, i + 3, 1, typo);
                else
                {
                    var st = g.Save();
                    g.TranslateTransform(1, i - 3);
                    g.RotateTransform(-90);
                    g.DrawString(coord.ToString(), rulerFont, brush, 0, 0, typo);
                    g.Restore(st);
                }
            }

            // marker at the pointer, with a filled tag showing its coordinate
            int pos = screenPos - start;
            string label = screenPos.ToString();
            float lw = (float)Math.Ceiling(g.MeasureString(label, rulerFont, 1000, typo).Width + 8 * scale);
            float th = rulerFont.GetHeight(g), tagH = RS - 6;
            brush.Color = a;
            if (top)
            {
                g.FillRectangle(brush, pos, 0, 1, RS);
                float bx = pos + 4 + lw > w ? pos - 4 - lw : pos + 4;
                g.FillRectangle(brush, bx, 3, lw, tagH);
                brush.Color = ink;
                g.DrawString(label, rulerFont, brush, bx + 4 * scale, 3 + (tagH - th) / 2, typo);
            }
            else
            {
                g.FillRectangle(brush, 0, pos, RS, 1);
                float by = pos - 4 - lw < 0 ? pos + 4 + lw : pos - 4;   // bottom end of the tag
                var st = g.Save();
                g.TranslateTransform(3, by);
                g.RotateTransform(-90);
                g.FillRectangle(brush, 0, 0, lw, tagH);
                brush.Color = ink;
                g.DrawString(label, rulerFont, brush, 4 * scale, (tagH - th) / 2, typo);
                g.Restore(st);
            }
            layer.Present(ml, top ? mt : mt + RS, w, h);
        }
    }

    // ---------------------------------------------------------------- hotkeys
    class HotkeyWindow : NativeWindow, IDisposable
    {
        readonly Action<int> onHotkey;
        readonly Action onCursorsReloaded;
        readonly List<int> ids = new List<int>();
        public readonly List<string> Failed = new List<string>();

        // A hidden top-level window: it receives hotkeys and the WM_SETTINGCHANGE broadcast.
        public HotkeyWindow(Action<int> onHotkey, Action onCursorsReloaded)
        {
            this.onHotkey = onHotkey;
            this.onCursorsReloaded = onCursorsReloaded;
            CreateHandle(new CreateParams());
        }

        public void Register(int id, Keys key)
        {
            // MOD_ALT | MOD_CONTROL | MOD_NOREPEAT
            if (N.RegisterHotKey(Handle, id, 0x0001 | 0x0002 | 0x4000, (uint)key)) ids.Add(id);
            else Failed.Add("Ctrl+Alt+" + key);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312) onHotkey(m.WParam.ToInt32());
            // Someone reloaded the pointer set (Mouse settings, an installer): it replaced our dot.
            else if (m.Msg == 0x001A && m.WParam.ToInt64() == N.SPI_SETCURSORS) onCursorsReloaded();
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            foreach (int id in ids) N.UnregisterHotKey(Handle, id);
            DestroyHandle();
        }
    }

    // ---------------------------------------------------------------- tray app
    class TrayApp : ApplicationContext
    {
        public const string ExitEventName = @"Local\WaveCursorOverlayExit";
        public const string PingEventName = @"Local\WaveCursorOverlayPing";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        readonly Settings cfg;
        readonly Overlay overlay;
        readonly NotifyIcon tray;
        readonly HotkeyWindow hotkeys;
        readonly Control invoker;
        readonly EventWaitHandle exitEvent, pingEvent;
        readonly RegisteredWaitHandle exitWait, pingWait;
        readonly ToolStripMenuItem[] themeItems = new ToolStripMenuItem[Settings.Themes.Length];
        readonly ToolStripMenuItem[] trailItems = new ToolStripMenuItem[Settings.Trails.Length];
        ToolStripMenuItem hudItem, rulersItem, rippleItem, idleItem, stretchItem, pauseItem, startupItem;
        bool dotApplied, exiting;
        long dotSignature;
        SettingsWindow settingsWindow;
        readonly System.Windows.Forms.Timer dotGuard = new System.Windows.Forms.Timer();

        public TrayApp(bool openSettings)
        {
            cfg = new Settings();
            cfg.Load();
            overlay = new Overlay(cfg);

            invoker = new Control();
            invoker.CreateControl();
            IntPtr forceHandle = invoker.Handle;

            var menu = new ContextMenuStrip();
            var settingsItem = Item("Settings\u2026", null, delegate { ShowSettings(); });
            settingsItem.Font = new Font(settingsItem.Font, FontStyle.Bold);
            menu.Items.Add(settingsItem);
            menu.Items.Add(new ToolStripSeparator());

            var themeMenu = new ToolStripMenuItem("Theme");
            for (int i = 0; i < Settings.Themes.Length; i++)
            {
                int idx = i;
                themeItems[i] = new ToolStripMenuItem(Settings.ThemeLabels[i], Swatch(i), delegate { SetTheme(idx); });
                themeMenu.DropDownItems.Add(themeItems[i]);
            }
            themeMenu.DropDownItems.Add(new ToolStripSeparator());
            themeMenu.DropDownItems.Add(Item("Next theme", "Ctrl+Alt+T", delegate { SetTheme((cfg.Theme + 1) % Settings.Themes.Length); }));
            menu.Items.Add(themeMenu);

            var trailMenu = new ToolStripMenuItem("Trail");
            string[] trailLabels = { "Wave", "Code glyphs", "Comet", "None" };
            for (int i = 0; i < Settings.Trails.Length; i++)
            {
                int idx = i;
                trailItems[i] = new ToolStripMenuItem(trailLabels[i], null, delegate { SetTrail(idx); });
                trailMenu.DropDownItems.Add(trailItems[i]);
            }
            trailMenu.DropDownItems.Add(new ToolStripSeparator());
            trailMenu.DropDownItems.Add(Item("Next trail", "Ctrl+Alt+W", delegate { SetTrail((cfg.Trail + 1) % Settings.Trails.Length); }));
            menu.Items.Add(trailMenu);
            menu.Items.Add(new ToolStripSeparator());

            hudItem = Add(menu, Item("Coordinate readout", "Ctrl+Alt+H", delegate { cfg.Hud = !cfg.Hud; Changed("readout", cfg.Hud); }));
            rulersItem = Add(menu, Item("Rulers and crosshair", "Ctrl+Alt+X", delegate { cfg.Rulers = !cfg.Rulers; Changed("rulers", cfg.Rulers); }));
            rippleItem = Add(menu, Item("Click ripples", null, delegate { cfg.Ripple = !cfg.Ripple; Changed("ripples", cfg.Ripple); }));
            idleItem = Add(menu, Item("Idle sonar", null, delegate { cfg.Idle = !cfg.Idle; Changed("idle sonar", cfg.Idle); }));
            stretchItem = Add(menu, Item("Stretch with speed", null, delegate { cfg.Stretch = !cfg.Stretch; Changed("stretch", cfg.Stretch); }));
            menu.Items.Add(new ToolStripSeparator());
            Add(menu, Item("Measure from pointer", "Ctrl+Alt+M", delegate { overlay.MeasureToggleRequested = true; }));
            pauseItem = Add(menu, Item("Pause", "Ctrl+Alt+P", delegate { TogglePause(); }));
            startupItem = Add(menu, Item("Start with Windows", null, delegate { ToggleStartup(); }));
            Add(menu, Item("Open settings folder", null, delegate { OpenFolder(); }));
            menu.Items.Add(new ToolStripSeparator());
            Add(menu, Item("Exit", null, delegate { ExitApp(); }));

            tray = new NotifyIcon();
            tray.Icon = LoadAppIcon(SystemInformation.SmallIconSize);
            tray.Text = "WaveCursor";
            tray.ContextMenuStrip = menu;
            tray.Visible = true;
            tray.DoubleClick += delegate { ShowSettings(); };
            tray.BalloonTipClicked += delegate { ShowSettings(); };
            menu.Opening += delegate { SyncMenu(); };

            hotkeys = new HotkeyWindow(OnHotkey, delegate { if (dotApplied && !overlay.Paused && !exiting) ApplyDotCursors(); });
            hotkeys.Register(1, Keys.T);
            hotkeys.Register(2, Keys.W);
            hotkeys.Register(3, Keys.X);
            hotkeys.Register(4, Keys.H);
            hotkeys.Register(5, Keys.M);
            hotkeys.Register(6, Keys.P);

            // "WaveCursor.exe --exit" from a script, and a second launch, reach us through these.
            exitEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ExitEventName);
            pingEvent = new EventWaitHandle(false, EventResetMode.AutoReset, PingEventName);
            exitWait = ThreadPool.RegisterWaitForSingleObject(exitEvent, delegate { OnUi(ExitApp); }, null, -1, false);
            // a second launch (the Start menu shortcut, say) opens the settings window here
            pingWait = ThreadPool.RegisterWaitForSingleObject(pingEvent, delegate { OnUi(ShowSettings); }, null, -1, false);

            SystemEvents.SessionEnding += OnSessionEnding;
            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
            Application.ApplicationExit += OnApplicationExit;

            ApplyDotCursors();
            overlay.Start();
            SyncMenu();

            // Mouse settings, an installer or a theme change can reload the pointer set and
            // replace the dot. Notice that and put the dot back.
            dotGuard.Interval = 1500;
            dotGuard.Tick += delegate { if (dotApplied && !overlay.Paused && !exiting && ArrowSignature() != dotSignature) ApplyDotCursors(); };
            dotGuard.Start();

            if (cfg.FirstRun)
            {
                cfg.FirstRun = false;
                cfg.Save();
                string msg = "Double-click the tray icon for settings. Ctrl+Alt+P pauses, Ctrl+Alt+X shows rulers.";
                if (hotkeys.Failed.Count > 0) msg += " Taken by another app: " + string.Join(", ", hotkeys.Failed.ToArray()) + ".";
                tray.ShowBalloonTip(6000, "WaveCursor is running", msg, ToolTipIcon.None);
            }
            else if (hotkeys.Failed.Count > 0)
                tray.ShowBalloonTip(5000, "WaveCursor", "These shortcuts are taken by another app: " + string.Join(", ", hotkeys.Failed.ToArray()) + ".", ToolTipIcon.None);

            if (openSettings) OnUi(ShowSettings);
        }

        void ShowSettings()
        {
            if (exiting) return;
            try
            {
                if (settingsWindow == null || settingsWindow.IsDisposed)
                {
                    float s;
                    using (var g = Graphics.FromHwnd(IntPtr.Zero)) s = g.DpiX / 96f;
                    settingsWindow = new SettingsWindow(cfg, MakeHooks(), LoadAppIcon(new Size((int)(32 * s), (int)(32 * s))));
                    settingsWindow.FormClosed += delegate { settingsWindow = null; };
                    settingsWindow.Show();
                }
                else if (settingsWindow.WindowState == FormWindowState.Minimized) settingsWindow.WindowState = FormWindowState.Normal;
                settingsWindow.Activate();
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        SettingsHooks MakeHooks()
        {
            var h = new SettingsHooks();
            h.SetTheme = delegate (int i) { cfg.Theme = i; if (!overlay.Paused) ApplyDotCursors(); };
            h.Save = delegate { cfg.Save(); };
            h.TogglePause = TogglePause;
            h.OpenFolder = OpenFolder;
            h.IsPaused = delegate { return overlay.Paused; };
            h.StartsWithWindows = StartsWithWindows;
            h.SetStartup = delegate (bool on) { if (on != StartsWithWindows()) ToggleStartup(); };
            return h;
        }

        void OnSessionEnding(object s, SessionEndingEventArgs e) { RestoreCursors(); }
        void OnDisplayChanged(object s, EventArgs e) { if (!overlay.Paused && !exiting) ApplyDotCursors(); }
        void OnApplicationExit(object s, EventArgs e) { RestoreCursors(); }

        void OnUi(MethodInvoker action)
        {
            try { if (!exiting) invoker.BeginInvoke(action); }
            catch (Exception ex) { Program.Log(ex); }
        }

        static Icon LoadAppIcon(Size size)
        {
            try
            {
                Stream s = typeof(TrayApp).Assembly.GetManifestResourceStream("wavecursor.ico");
                if (s != null) using (s) return new Icon(s, size);
            }
            catch (Exception ex) { Program.Log(ex); }
            try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (Exception) { return SystemIcons.Application; }
        }

        static Bitmap Swatch(int theme)
        {
            var bmp = new Bitmap(16, 16, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(Settings.ThemeB[theme])) g.FillEllipse(b, 5, 3, 10, 10);
                using (var a = new SolidBrush(Settings.ThemeA[theme])) g.FillEllipse(a, 1, 3, 10, 10);
            }
            return bmp;
        }

        static ToolStripMenuItem Item(string text, string shortcut, EventHandler onClick)
        {
            var item = new ToolStripMenuItem(text, null, onClick);
            if (shortcut != null) item.ShortcutKeyDisplayString = shortcut;
            return item;
        }

        static ToolStripMenuItem Add(ContextMenuStrip menu, ToolStripMenuItem item)
        {
            menu.Items.Add(item);
            return item;
        }

        void SyncMenu()
        {
            for (int i = 0; i < themeItems.Length; i++) themeItems[i].Checked = i == cfg.Theme;
            for (int i = 0; i < trailItems.Length; i++) trailItems[i].Checked = i == cfg.Trail;
            hudItem.Checked = cfg.Hud;
            rulersItem.Checked = cfg.Rulers;
            rippleItem.Checked = cfg.Ripple;
            idleItem.Checked = cfg.Idle;
            stretchItem.Checked = cfg.Stretch;
            pauseItem.Checked = overlay.Paused;
            startupItem.Checked = StartsWithWindows();
        }

        void Changed(string name, bool on)
        {
            cfg.Save();
            overlay.Toast(name + ": " + (on ? "on" : "off"));
        }

        void SetTheme(int i)
        {
            cfg.Theme = i;
            cfg.Save();
            if (!overlay.Paused) ApplyDotCursors();
            overlay.Toast("theme: " + Settings.ThemeLabels[i].ToLowerInvariant());
        }

        void SetTrail(int i)
        {
            cfg.Trail = i;
            cfg.Save();
            overlay.Toast("trail: " + Settings.Trails[i]);
        }

        void OnHotkey(int id)
        {
            switch (id)
            {
                case 1: SetTheme((cfg.Theme + 1) % Settings.Themes.Length); break;
                case 2: SetTrail((cfg.Trail + 1) % Settings.Trails.Length); break;
                case 3: cfg.Rulers = !cfg.Rulers; Changed("rulers", cfg.Rulers); break;
                case 4: cfg.Hud = !cfg.Hud; Changed("readout", cfg.Hud); break;
                case 5: overlay.MeasureToggleRequested = true; break;
                case 6: TogglePause(); break;
            }
        }

        void TogglePause()
        {
            overlay.Paused = !overlay.Paused;
            if (overlay.Paused) RestoreCursors(); else { ApplyDotCursors(); overlay.Toast("WaveCursor on"); }
            tray.Text = overlay.Paused ? "WaveCursor (paused)" : "WaveCursor";
        }

        void OpenFolder()
        {
            try { Process.Start("explorer.exe", "\"" + cfg.Dir + "\""); }
            catch (Exception ex) { Program.Log(ex); }
        }

        static bool StartsWithWindows()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("WaveCursor") != null;
            }
            catch (Exception) { return false; }
        }

        // Only ever changed from the tray menu or the settings window, by the person using this PC.
        void ToggleStartup()
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (k.GetValue("WaveCursor") != null) { k.DeleteValue("WaveCursor", false); overlay.Toast("start with Windows: off"); }
                    else { k.SetValue("WaveCursor", "\"" + Application.ExecutablePath + "\""); overlay.Toast("start with Windows: on"); }
                }
            }
            catch (Exception ex) { Program.Log(ex); overlay.Toast("could not change startup setting"); }
        }

        // While running, the real pointer is a small dot in the theme colour and the
        // overlay draws the ring around it, as in the playground. The text, resize,
        // busy and other pointers keep the WaveCursor scheme shapes.
        void ApplyDotCursors()
        {
            try
            {
                float scale;
                using (var g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
                IntPtr dot = MakeDot(cfg.A, cfg.Ink, scale);
                if (dot == IntPtr.Zero) return;
                foreach (uint id in new[] { N.OCR_NORMAL, N.OCR_HAND, N.OCR_APPSTARTING, N.OCR_HELP })
                {
                    IntPtr copy = N.CopyIcon(dot);
                    if (copy != IntPtr.Zero && N.SetSystemCursor(copy, id)) dotApplied = true;
                }
                N.DestroyIcon(dot);
                dotSignature = ArrowSignature();
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        // Fingerprint of the current system arrow image, to tell our dot from anything else.
        static long ArrowSignature()
        {
            N.ICONINFO ii;
            if (!N.GetIconInfo(N.LoadCursor(IntPtr.Zero, new IntPtr(32512)), out ii)) return 0;
            try
            {
                IntPtr bm = ii.hbmColor != IntPtr.Zero ? ii.hbmColor : ii.hbmMask;
                using (Bitmap b = Image.FromHbitmap(bm))
                {
                    BitmapData data = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                    long hash = unchecked((long)14695981039346656037UL) ^ b.Width;
                    var row = new byte[b.Width * 4];
                    for (int y = 0; y < b.Height; y++)
                    {
                        Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, row.Length);
                        foreach (byte v in row) hash = unchecked((hash ^ v) * 1099511628211L);
                    }
                    b.UnlockBits(data);
                    return hash;
                }
            }
            catch (Exception) { return 0; }
            finally
            {
                if (ii.hbmColor != IntPtr.Zero) N.DeleteObject(ii.hbmColor);
                if (ii.hbmMask != IntPtr.Zero) N.DeleteObject(ii.hbmMask);
            }
        }

        void RestoreCursors()
        {
            if (!dotApplied) return;
            N.SystemParametersInfo(N.SPI_SETCURSORS, 0, IntPtr.Zero, 0);
            dotApplied = false;
        }

        public static void PaintDot(Graphics g, float cx, float cy, Color a, Color ink, float scale)
        {
            float r = 3.3f * scale, o = r + 1.5f * scale, gl = r + 4.5f * scale;
            using (var glow = new SolidBrush(Color.FromArgb(50, a))) g.FillEllipse(glow, cx - gl, cy - gl, gl * 2, gl * 2);
            using (var outline = new SolidBrush(Color.FromArgb(235, ink))) g.FillEllipse(outline, cx - o, cy - o, o * 2, o * 2);
            using (var fill = new SolidBrush(a)) g.FillEllipse(fill, cx - r, cy - r, r * 2, r * 2);
        }

        static IntPtr MakeDot(Color a, Color ink, float scale)
        {
            int size = Math.Max(32, (int)Math.Round(32 * scale));
            float c = size / 2f;
            byte[] px = new byte[size * size * 4];
            using (var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.Clear(Color.Transparent);
                    PaintDot(g, c, c, a, ink, scale);
                }
                BitmapData data = bmp.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                for (int y = 0; y < size; y++) Marshal.Copy(data.Scan0 + y * data.Stride, px, y * size * 4, size * 4);
                bmp.UnlockBits(data);
            }

            // 32-bit top-down DIB with straight alpha: the format Windows wants for cursors.
            var bi = new N.BITMAPINFOHEADER();
            bi.biSize = 40; bi.biWidth = size; bi.biHeight = -size; bi.biPlanes = 1; bi.biBitCount = 32;
            IntPtr bits;
            IntPtr color = N.CreateDIBSection(IntPtr.Zero, ref bi, 0, out bits, IntPtr.Zero, 0);
            if (color == IntPtr.Zero) return IntPtr.Zero;
            Marshal.Copy(px, 0, bits, px.Length);
            IntPtr mask = N.CreateBitmap(size, size, 1, 1, new byte[((size + 15) / 16) * 2 * size]);
            var ii = new N.ICONINFO();
            ii.fIcon = false;
            ii.xHotspot = (int)c;
            ii.yHotspot = (int)c;
            ii.hbmColor = color;
            ii.hbmMask = mask;
            IntPtr cur = N.CreateIconIndirect(ref ii);
            N.DeleteObject(color);
            N.DeleteObject(mask);
            return cur;
        }

        void ExitApp()
        {
            if (exiting) return;
            if (settingsWindow != null && !settingsWindow.IsDisposed) settingsWindow.Close();   // saves pending changes
            exiting = true;
            exitWait.Unregister(null);
            pingWait.Unregister(null);
            SystemEvents.SessionEnding -= OnSessionEnding;
            SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            dotGuard.Stop();
            overlay.Stop();
            RestoreCursors();
            hotkeys.Dispose();
            tray.Visible = false;
            tray.Dispose();
            ExitThread();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !exiting) ExitApp();
            base.Dispose(disposing);
        }
    }

    // ---------------------------------------------------------------- demo reel
    class DemoInput
    {
        public float X, Y, Scale = 1;
        public bool Left, Right, Showing = true;
        public string State = "default";
        public N.RECT Bounds;
    }

    // Renders the real overlay along a scripted pointer path into PNG frames, for the
    // README animation. Nothing is shown on screen and no settings are touched.
    //   WaveCursor.exe --demo frames
    //   ffmpeg -framerate 25 -i frames\f%04d.png demo.mp4
    static class DemoReel
    {
        const int W = 960, H = 540, Fps = 25, SimHz = 100;
        const float Scale = 1.25f;
        const double Length = 14400;

        class Seg { public double T0, T1; public PointF[] Pts; public bool Eight; }

        static readonly Color Bg = Color.FromArgb(10, 15, 28), Surface = Color.FromArgb(15, 22, 39), Surface2 = Color.FromArgb(20, 29, 51);
        static readonly Color Line = Color.FromArgb(30, 41, 66), Fg = Color.FromArgb(221, 228, 241), Soft = Color.FromArgb(188, 198, 216);
        static readonly Color Muted = Color.FromArgb(133, 146, 173), Dim = Color.FromArgb(90, 103, 132);

        public static int Render(string outDir)
        {
            Directory.CreateDirectory(outDir);
            foreach (string old in Directory.GetFiles(outDir, "f*.png")) File.Delete(old);
            Layer.DemoMode = true;
            var cfg = new Settings();            // built-in defaults; never loaded or saved
            var input = new DemoInput();
            input.Scale = Scale;
            input.Bounds = new N.RECT { Left = 0, Top = 0, Right = W, Bottom = H };
            var ov = new Overlay(cfg);
            ov.Demo = input;
            ov.InitDemo();

            Rectangle code, para, link;
            PointF linkAt;
            using (Bitmap backdrop = Backdrop(out code, out para, out link))
            using (var frame = new Bitmap(W, H, PixelFormat.Format24bppRgb))
            using (var g = Graphics.FromImage(frame))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                linkAt = new PointF(link.X + 54, link.Y + link.Height / 2f);
                List<Seg> path = Path(linkAt);
                var events = new List<KeyValuePair<double, Action>>();
                Action<double, Action> at = delegate (double t, Action a) { events.Add(new KeyValuePair<double, Action>(t, a)); };
                at(2150, delegate { input.Left = true; });          // click
                at(2230, delegate { input.Left = false; });
                at(2700, delegate { input.Left = true; });          // double click
                at(2760, delegate { input.Left = false; });
                at(2860, delegate { input.Left = true; });
                at(2920, delegate { input.Left = false; });
                at(5500, delegate { cfg.Theme = 1; ov.Toast("theme: synthwave"); });
                at(7300, delegate { cfg.Trail = 1; ov.Toast("trail: glyphs"); });
                at(8600, delegate { cfg.Trail = 0; cfg.Rulers = true; ov.Toast("rulers: on"); });
                at(9900, delegate { input.Right = true; });         // right click: second colour
                at(9980, delegate { input.Right = false; });

                IntPtr ibeam; Point hot; int ibeamSize = (int)Math.Round(32 * Scale);
                LoadIBeam(ibeamSize, out ibeam, out hot);
                double step = 1000.0 / SimHz;
                int perFrame = SimHz / Fps, n = 0, saved = 0;
                for (double t = 0; t <= Length + 0.5; t += step, n++)
                {
                    foreach (var e in events) if (e.Key > t - step && e.Key <= t) e.Value();
                    PointF p = Position(path, t);
                    input.X = p.X; input.Y = p.Y;
                    input.State = link.Contains((int)p.X, (int)p.Y) ? "link"
                                : code.Contains((int)p.X, (int)p.Y) || para.Contains((int)p.X, (int)p.Y) ? "text" : "default";
                    ov.DemoStep(t, (float)step);
                    if (n % perFrame != 0) continue;
                    g.DrawImageUnscaled(backdrop, 0, 0);
                    ov.Composite(g);
                    DrawPointer(g, input, cfg, ibeam, hot, ibeamSize);
                    frame.Save(System.IO.Path.Combine(outDir, string.Format("f{0:0000}.png", saved++)), ImageFormat.Png);
                }
                if (ibeam != IntPtr.Zero) N.DestroyIcon(ibeam);
                Console.WriteLine(saved + " frames at " + Fps + " fps in " + outDir);
            }
            ov.DisposeDemo();
            return 0;
        }

        // ---- the pointer's route: swoop, click, double click, link, text, figure eight, glyph swoop, rest
        static Seg S(double t0, double t1, params float[] xy)
        {
            var s = new Seg();
            s.T0 = t0; s.T1 = t1; s.Pts = new PointF[xy.Length / 2];
            for (int i = 0; i < s.Pts.Length; i++) s.Pts[i] = new PointF(xy[i * 2], xy[i * 2 + 1]);
            return s;
        }

        static List<Seg> Path(PointF l)
        {
            var eight = S(5900, 7300, 700, 430, 165, 58);
            eight.Eight = true;
            return new List<Seg> {
                S(0, 2000, 110, 95, 300, 60, 505, 120, 512, 300, 690, 420, 860, 400),
                S(2400, 2650, 860, 400, 760, 455),
                S(3000, 3700, 760, 455, 715, 365, l.X, l.Y),
                S(3700, 4300, l.X, l.Y, l.X + 34, l.Y + 1),
                S(4300, 4900, l.X + 34, l.Y + 1, 700, 176),
                S(4900, 5500, 700, 176, 742, 178),
                S(5500, 5900, 742, 178, 700, 430),
                eight,
                S(7300, 8600, 700, 430, 515, 300, 330, 110, 130, 120),
                S(8600, 9400, 130, 120, 260, 100, 300, 126),
            };
        }

        static PointF Position(List<Seg> path, double t)
        {
            PointF last = path[0].Pts[0];
            foreach (var s in path)
            {
                if (t >= s.T1) { last = s.Eight ? s.Pts[0] : s.Pts[s.Pts.Length - 1]; continue; }
                if (t < s.T0) break;
                double u = 0.5 - 0.5 * Math.Cos(Math.PI * (t - s.T0) / (s.T1 - s.T0));
                if (s.Eight)
                {
                    double a = u * Math.PI * 2;
                    return new PointF((float)(s.Pts[0].X + s.Pts[1].X * Math.Sin(a)), (float)(s.Pts[0].Y + s.Pts[1].Y * Math.Sin(2 * a)));
                }
                return CatmullRom(s.Pts, u);
            }
            return last;
        }

        static PointF CatmullRom(PointF[] p, double u)
        {
            int m = p.Length - 1;
            double s = u * m;
            int i = Math.Min((int)s, m - 1);
            double f = s - i;
            PointF p0 = p[Math.Max(i - 1, 0)], p1 = p[i], p2 = p[i + 1], p3 = p[Math.Min(i + 2, m)];
            Func<float, float, float, float, double> cr = delegate (float a, float b, float c, float d)
            {
                return 0.5 * (2 * b + (-a + c) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (-a + 3 * b - 3 * c + d) * f * f * f);
            };
            return new PointF((float)cr(p0.X, p1.X, p2.X, p3.X), (float)cr(p0.Y, p1.Y, p2.Y, p3.Y));
        }

        // ---- what the operating system would draw: the dot, or the WaveCursor I-beam over text
        static void LoadIBeam(int size, out IntPtr cursor, out Point hot)
        {
            cursor = IntPtr.Zero; hot = new Point(size / 2, size / 2);
            foreach (string dir in new[] { AppDomain.CurrentDomain.BaseDirectory, Environment.CurrentDirectory })
            {
                string file = System.IO.Path.Combine(dir, "wave-text.cur");
                if (!File.Exists(file)) continue;
                cursor = N.LoadImage(IntPtr.Zero, file, 2, size, size, 0x10);   // IMAGE_CURSOR, LR_LOADFROMFILE
                N.ICONINFO info;
                if (cursor != IntPtr.Zero && N.GetIconInfo(cursor, out info))
                {
                    hot = new Point(info.xHotspot, info.yHotspot);
                    if (info.hbmColor != IntPtr.Zero) N.DeleteObject(info.hbmColor);
                    if (info.hbmMask != IntPtr.Zero) N.DeleteObject(info.hbmMask);
                }
                return;
            }
        }

        static void DrawPointer(Graphics g, DemoInput input, Settings cfg, IntPtr ibeam, Point hot, int size)
        {
            if (input.State != "text") { TrayApp.PaintDot(g, input.X, input.Y, cfg.A, cfg.Ink, Scale); return; }
            if (ibeam != IntPtr.Zero)
            {
                IntPtr hdc = g.GetHdc();
                N.DrawIconEx(hdc, (int)input.X - hot.X, (int)input.Y - hot.Y, ibeam, size, size, 0, IntPtr.Zero, 3);
                g.ReleaseHdc(hdc);
                return;
            }
            using (var pen = new Pen(cfg.A, 2))
            {
                g.DrawLine(pen, input.X, input.Y - 10, input.X, input.Y + 10);
                g.DrawLine(pen, input.X - 4, input.Y - 10, input.X + 4, input.Y - 10);
                g.DrawLine(pen, input.X - 4, input.Y + 10, input.X + 4, input.Y + 10);
            }
        }

        // ---- a small desktop: graph-paper wallpaper, a code editor and a browser window
        static Bitmap Backdrop(out Rectangle code, out Rectangle para, out Rectangle link)
        {
            var bmp = new Bitmap(W, H, PixelFormat.Format24bppRgb);
            using (var g = Graphics.FromImage(bmp))
            using (var mono = new Font(Overlay.PickFamily(), 14.5f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var small = new Font(Overlay.PickFamily(), 12f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var ui = new Font("Segoe UI", 15f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var uiBold = new Font("Segoe UI Semibold", 15f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var head = new Font("Segoe UI Semibold", 30f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var brush = new SolidBrush(Bg))
            using (var pen = new Pen(Line, 1))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                var typo = StringFormat.GenericTypographic;
                g.Clear(Bg);
                using (var grid = new Pen(Color.FromArgb(14, 26, 40), 1))
                {
                    for (int x = 0; x < W; x += 24) g.DrawLine(grid, x + 0.5f, 0, x + 0.5f, H);
                    for (int y = 0; y < H; y += 24) g.DrawLine(grid, 0, y + 0.5f, W, y + 0.5f);
                }

                // code editor
                var ed = new Rectangle(40, 170, 430, 330);
                Window(g, ed, "app.js — editor", small);
                string[] src = {
                    "<script src=\"wave-cursor.js\"></script>",
                    "<script>",
                    "  const cursor = WaveCursor.init({",
                    "    theme: 'ocean',   // synth, ember",
                    "    trail: 'wave',    // glyphs, comet",
                    "    ringSize: 18,",
                    "    hud: true,        // x,y and Ln:Col",
                    "    crosshair: false, // pixel rulers",
                    "    hotkeys: true,",
                    "  });",
                    "",
                    "  cursor.on('state', s => log(s));",
                    "</script>",
                };
                float cw = g.MeasureString("MMMMMMMMMM", mono, 1000, typo).Width / 10f, lh = 21.5f;
                float x0 = ed.X + 46, y0 = ed.Y + 44;
                var rx = new System.Text.RegularExpressions.Regex(@"(//.*$)|('[^']*'|""[^""]*"")|\b(const|true|false)\b|\b(\d+)\b|(</?script>?)");
                for (int i = 0; i < src.Length; i++)
                {
                    float y = y0 + i * lh;
                    brush.Color = Dim;
                    string num = (i + 1).ToString();
                    g.DrawString(num, small, brush, ed.X + 30 - g.MeasureString(num, small, 100, typo).Width, y + 2, typo);
                    int pos = 0;
                    foreach (System.Text.RegularExpressions.Match m in rx.Matches(src[i]))
                    {
                        Token(g, mono, brush, src[i].Substring(pos, m.Index - pos), Soft, x0 + pos * cw, y, typo);
                        Color c = m.Groups[1].Success ? Dim : m.Groups[2].Success ? Color.FromArgb(124, 255, 178)
                                : m.Groups[3].Success ? Color.FromArgb(255, 122, 198) : m.Groups[4].Success ? Color.FromArgb(255, 184, 107)
                                : Color.FromArgb(91, 140, 255);
                        Token(g, mono, brush, m.Value, c, x0 + m.Index * cw, y, typo);
                        pos = m.Index + m.Length;
                    }
                    Token(g, mono, brush, src[i].Substring(pos), Soft, x0 + pos * cw, y, typo);
                }
                code = new Rectangle((int)x0 - 4, (int)y0 - 4, ed.Right - (int)x0 - 6, (int)(src.Length * lh) + 6);

                // browser preview
                var br = new Rectangle(540, 50, 380, 280);
                Window(g, br, "localhost:5173", small);
                brush.Color = Fg;
                g.DrawString("Ship it.", head, brush, br.X + 26, br.Y + 50, typo);
                brush.Color = Muted;
                string[] lines = { "Spring physics, a sine-wave trail and", "click ripples for every pointer on", "your page. One file, no dependencies." };
                for (int i = 0; i < lines.Length; i++) g.DrawString(lines[i], ui, brush, br.X + 26, br.Y + 102 + i * 22, typo);
                para = new Rectangle(br.X + 24, br.Y + 100, 300, 3 * 22 + 2);
                string linkText = "Read the docs →";
                SizeF ls = g.MeasureString(linkText, uiBold, 1000, typo);
                brush.Color = Color.FromArgb(79, 227, 214);
                g.DrawString(linkText, uiBold, brush, br.X + 26, br.Y + 180, typo);
                link = new Rectangle(br.X + 22, br.Y + 176, (int)ls.Width + 8, (int)ls.Height + 8);
                var btn = new RectangleF(br.X + 26, br.Y + 220, 96, 34);
                using (var path = RoundRect(btn, 6)) { brush.Color = Color.FromArgb(79, 227, 214); g.FillPath(brush, path); }
                brush.Color = Color.FromArgb(4, 22, 26);
                SizeF bs = g.MeasureString("Deploy", uiBold, 1000, typo);
                g.DrawString("Deploy", uiBold, brush, btn.X + (btn.Width - bs.Width) / 2, btn.Y + (btn.Height - bs.Height) / 2, typo);

                // caption, bottom right
                brush.Color = Dim;
                string cap = "WaveCursor · recorded from the real renderer";
                SizeF cs = g.MeasureString(cap, small, 1000, typo);
                g.DrawString(cap, small, brush, W - cs.Width - 18, H - cs.Height - 14, typo);
            }
            return bmp;
        }

        static void Token(Graphics g, Font f, SolidBrush b, string text, Color c, float x, float y, StringFormat fmt)
        {
            if (text.Length == 0) return;
            b.Color = c;
            g.DrawString(text, f, b, x, y, fmt);
        }

        static void Window(Graphics g, Rectangle r, string title, Font font)
        {
            using (var path = RoundRect(r, 8))
            using (var fill = new SolidBrush(Surface))
            using (var border = new Pen(Line, 1))
            {
                g.FillPath(fill, path);
                var bar = new Rectangle(r.X, r.Y, r.Width, 30);
                g.SetClip(path);
                fill.Color = Surface2;
                g.FillRectangle(fill, bar);
                g.ResetClip();
                g.DrawLine(border, r.X, bar.Bottom, r.Right, bar.Bottom);
                g.DrawPath(border, path);
                fill.Color = Color.FromArgb(43, 56, 88);
                for (int i = 0; i < 3; i++) g.FillEllipse(fill, r.X + 14 + i * 16, r.Y + 10, 10, 10);
                fill.Color = Muted;
                g.DrawString(title, font, fill, r.X + 70, r.Y + 8, StringFormat.GenericTypographic);
            }
        }

        static GraphicsPath RoundRect(RectangleF r, float rad)
        {
            var path = new GraphicsPath();
            float d = rad * 2;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // ---------------------------------------------------------------- settings window
    // What the settings window may do to the running app. TrayApp fills these in.
    class SettingsHooks
    {
        public Action<int> SetTheme;
        public Action Save, TogglePause, OpenFolder;
        public Func<bool> IsPaused, StartsWithWindows;
        public Action<bool> SetStartup;
    }

    // Colours and fonts shared by the settings window and its controls (the playground's palette).
    class UiKit : IDisposable
    {
        public static readonly Color Bg = Color.FromArgb(10, 15, 28), Surface = Color.FromArgb(15, 22, 39), Surface2 = Color.FromArgb(20, 29, 51),
            Line = Color.FromArgb(30, 41, 66), LineStrong = Color.FromArgb(43, 56, 88), Fg = Color.FromArgb(221, 228, 241),
            Soft = Color.FromArgb(188, 198, 216), Muted = Color.FromArgb(133, 146, 173), Dim = Color.FromArgb(90, 103, 132);

        public float S = 1;
        public Color Accent = Settings.ThemeA[0], Accent2 = Settings.ThemeB[0], AccentInk = Settings.ThemeInk[0];
        public Font Head, Ui, UiBold, Small, Tiny, Mono, MonoSmall, Key;

        public void SetScale(float s)
        {
            Dispose();
            S = s;
            FontFamily mono = Overlay.PickFamily();
            Head = new Font("Segoe UI Semibold", 21f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            Ui = new Font("Segoe UI", 13.5f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            UiBold = new Font("Segoe UI Semibold", 13.5f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            Small = new Font("Segoe UI", 12f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            Tiny = new Font("Segoe UI", 11.5f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            Mono = new Font(mono, 12.5f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            MonoSmall = new Font(mono, 11.5f * s, FontStyle.Regular, GraphicsUnit.Pixel);
            Key = new Font(mono, 10.5f * s, FontStyle.Regular, GraphicsUnit.Pixel);
        }

        public void SetTheme(int theme)
        {
            Accent = Settings.ThemeA[theme];
            Accent2 = Settings.ThemeB[theme];
            AccentInk = Settings.ThemeInk[theme];
        }

        public static Color Mix(Color a, Color b, float t)
        {
            t = Settings.Clamp(t, 0, 1);
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Fill(Graphics g, RectangleF r, float rad, Color c)
        {
            using (var p = Round(r, rad)) using (var b = new SolidBrush(c)) g.FillPath(b, p);
        }

        public static void Stroke(Graphics g, RectangleF r, float rad, Color c, float w)
        {
            using (var p = Round(r, rad)) using (var pen = new Pen(c, w)) g.DrawPath(pen, p);
        }

        public static void Text(Graphics g, string s, Font f, Color c, float x, float y)
        {
            TextRenderer.DrawText(g, s, f, new Point((int)Math.Round(x), (int)Math.Round(y)), c, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        public static void TextRight(Graphics g, string s, Font f, Color c, float right, float y)
        {
            Size sz = TextRenderer.MeasureText(g, s, f, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            Text(g, s, f, c, right - sz.Width, y);
        }

        public static void TextCenter(Graphics g, string s, Font f, Color c, RectangleF r)
        {
            TextRenderer.DrawText(g, s, f, Rectangle.Round(r), c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        public static int Width(Graphics g, string s, Font f)
        {
            return TextRenderer.MeasureText(g, s, f, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
        }

        // A small keycap label such as "Ctrl+Alt+H". Returns its width.
        public float KeyCap(Graphics g, string s, float x, float y, Color bg)
        {
            int w = Width(g, s, Key) + (int)(10 * S);
            var r = new RectangleF(x, y, w, 18 * S);
            Fill(g, r, 4 * S, Mix(bg, Line, 0.9f));
            TextCenter(g, s, Key, Muted, r);
            return w;
        }

        public void Dispose()
        {
            foreach (Font f in new[] { Head, Ui, UiBold, Small, Tiny, Mono, MonoSmall, Key }) if (f != null) f.Dispose();
            Head = Ui = UiBold = Small = Tiny = Mono = MonoSmall = Key = null;
        }
    }

    // Owner-drawn, keyboard-reachable control on the dark surface. The hand pointer makes
    // the overlay show its "link" ring over everything you can click.
    abstract class UiControl : Control
    {
        protected readonly UiKit Kit;
        protected bool Hot, Pressed;
        public RectangleF Logical;   // bounds at 96 DPI

        protected UiControl(UiKit kit, Color back)
        {
            Kit = kit;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.StandardClick, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);
            BackColor = back;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public void Place(float s)
        {
            Bounds = Rectangle.Round(new RectangleF(Logical.X * s, Logical.Y * s, Logical.Width * s, Logical.Height * s));
        }

        protected float S { get { return Kit.S; } }
        protected override void OnMouseEnter(EventArgs e) { Hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { Hot = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { Pressed = true; if (CanSelect) Focus(); Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { Pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Draw(g);
            if (Focused && ShowFocusCues)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                UiKit.Stroke(g, new RectangleF(1, 1, Width - 2, Height - 2), 7 * S, Color.FromArgb(200, Kit.Accent), 1.5f * S);
            }
        }

        protected abstract void Draw(Graphics g);
    }

    class Slider : UiControl
    {
        readonly string label, lowWord, highWord;
        readonly float min, max, step;
        readonly Func<float, string> format;
        float value;
        bool dragging;
        public event Action<float> ValueChanged;

        public Slider(UiKit kit, Color back, string label, float min, float max, float step, Func<float, string> format, string lowWord, string highWord)
            : base(kit, back)
        {
            this.label = label; this.min = min; this.max = max; this.step = step; this.format = format;
            this.lowWord = lowWord; this.highWord = highWord;
            AccessibleName = label;
            AccessibleRole = AccessibleRole.Slider;
        }

        public float Value
        {
            get { return value; }
            set { float v = Settings.Clamp(value, min, max); if (v != this.value) { this.value = v; Invalidate(); } }
        }

        RectangleF Track { get { return new RectangleF(10 * S, 31 * S, Width - 20 * S, 4 * S); } }

        void SetFromUser(float v)
        {
            v = min + (float)Math.Round((Settings.Clamp(v, min, max) - min) / step) * step;
            v = (float)Math.Round(Settings.Clamp(v, min, max), 4);
            if (v == value) return;
            value = v;
            Invalidate();
            if (ValueChanged != null) ValueChanged(v);
        }

        void SetFromX(int x)
        {
            RectangleF t = Track;
            SetFromUser(min + (x - t.X) / Math.Max(1f, t.Width) * (max - min));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            dragging = true;
            Capture = true;
            SetFromX(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging) SetFromX(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            dragging = false;
            Capture = false;
            base.OnMouseUp(e);
        }

        protected override bool IsInputKey(Keys k)
        {
            switch (k & Keys.KeyCode)
            {
                case Keys.Left: case Keys.Right: case Keys.Up: case Keys.Down: return true;
            }
            return base.IsInputKey(k);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Left: case Keys.Down: SetFromUser(value - step); e.Handled = true; break;
                case Keys.Right: case Keys.Up: SetFromUser(value + step); e.Handled = true; break;
                case Keys.PageDown: SetFromUser(value - step * 10); e.Handled = true; break;
                case Keys.PageUp: SetFromUser(value + step * 10); e.Handled = true; break;
                case Keys.Home: SetFromUser(min); e.Handled = true; break;
                case Keys.End: SetFromUser(max); e.Handled = true; break;
            }
            base.OnKeyDown(e);
        }

        protected override void Draw(Graphics g)
        {
            UiKit.Text(g, label, Kit.Ui, UiKit.Fg, 10 * S, 3 * S);
            UiKit.TextRight(g, format(value), Kit.Mono, Kit.Accent, Width - 10 * S, 4 * S);

            RectangleF t = Track;
            float f = (value - min) / (max - min), kx = t.X + t.Width * f;
            UiKit.Fill(g, t, t.Height / 2, UiKit.Line);
            if (kx - t.X > 1)
            {
                var filled = new RectangleF(t.X, t.Y, kx - t.X, t.Height);
                using (var p = UiKit.Round(filled, t.Height / 2))
                using (var b = new LinearGradientBrush(new RectangleF(t.X - 1, t.Y, t.Width + 2, t.Height), Kit.Accent2, Kit.Accent, LinearGradientMode.Horizontal))
                    g.FillPath(b, p);
            }

            float r = (dragging ? 8 : Hot ? 7.5f : 7) * S, cy = t.Y + t.Height / 2;
            if (dragging || Hot) using (var halo = new SolidBrush(Color.FromArgb(dragging ? 60 : 36, Kit.Accent))) g.FillEllipse(halo, kx - r - 4 * S, cy - r - 4 * S, (r + 4 * S) * 2, (r + 4 * S) * 2);
            using (var b = new SolidBrush(UiKit.Fg)) g.FillEllipse(b, kx - r, cy - r, r * 2, r * 2);
            using (var b = new SolidBrush(Kit.Accent)) g.FillEllipse(b, kx - r * 0.42f, cy - r * 0.42f, r * 0.84f, r * 0.84f);

            UiKit.Text(g, lowWord, Kit.Tiny, UiKit.Dim, 10 * S, 40 * S);
            UiKit.TextRight(g, highWord, Kit.Tiny, UiKit.Dim, Width - 10 * S, 40 * S);
        }
    }

    class Toggle : UiControl
    {
        readonly string name, hint, keys;
        bool on;
        public event Action<bool> Toggled;

        public Toggle(UiKit kit, Color back, string name, string hint, string keys) : base(kit, back)
        {
            this.name = name; this.hint = hint; this.keys = keys;
            AccessibleName = name;
            AccessibleDescription = hint;
            AccessibleRole = AccessibleRole.CheckButton;
        }

        public bool On
        {
            get { return on; }
            set { if (value != on) { on = value; Invalidate(); } }
        }

        void Flip()
        {
            on = !on;
            Invalidate();
            if (Toggled != null) Toggled(on);
        }

        protected override void OnClick(EventArgs e) { Flip(); base.OnClick(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { Flip(); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void Draw(Graphics g)
        {
            if (Hot) UiKit.Fill(g, new RectangleF(0, 0, Width, Height), 8 * S, UiKit.Mix(BackColor, UiKit.Surface2, 0.9f));
            UiKit.Text(g, name, Kit.UiBold, on ? UiKit.Fg : UiKit.Soft, 12 * S, 6 * S);
            if (keys != null)
            {
                float x = 12 * S + UiKit.Width(g, name, Kit.UiBold) + 8 * S;
                Kit.KeyCap(g, keys, x, 6.5f * S, Hot ? UiKit.Surface2 : BackColor);
            }
            UiKit.Text(g, hint, Kit.Small, UiKit.Muted, 12 * S, 26 * S);

            // the switch
            float w = 38 * S, h = 22 * S;
            var track = new RectangleF(Width - w - 12 * S, (Height - h) / 2, w, h);
            UiKit.Fill(g, track, h / 2, on ? Kit.Accent : UiKit.Line);
            if (!on) UiKit.Stroke(g, track, h / 2, UiKit.LineStrong, 1 * S);
            float r = h / 2 - 3 * S, cx = on ? track.Right - h / 2 : track.X + h / 2;
            using (var b = new SolidBrush(on ? Kit.AccentInk : UiKit.Muted)) g.FillEllipse(b, cx - r, track.Y + h / 2 - r, r * 2, r * 2);
        }
    }

    // Segmented picker: the trail kinds, or the theme chips with swatches.
    class Choice : UiControl
    {
        readonly string[] labels;
        readonly bool swatches;
        int selected, hover = -1;
        public event Action<int> Picked;

        public Choice(UiKit kit, Color back, string name, string[] labels, bool swatches) : base(kit, back)
        {
            this.labels = labels;
            this.swatches = swatches;
            AccessibleName = name;
            AccessibleRole = AccessibleRole.PageTabList;
        }

        public int Selected
        {
            get { return selected; }
            set { if (value != selected) { selected = value; Invalidate(); } }
        }

        float Gap { get { return (swatches ? 5 : 3) * S; } }

        RectangleF Cell(int i)
        {
            float pad = swatches ? 0 : 3 * S;
            float w = (Width - pad * 2 - Gap * (labels.Length - 1)) / labels.Length;
            return new RectangleF(pad + i * (w + Gap), pad, w, Height - pad * 2);
        }

        int Hit(Point p)
        {
            for (int i = 0; i < labels.Length; i++) if (Cell(i).Contains(p)) return i;
            return -1;
        }

        void Pick(int i)
        {
            i = Math.Max(0, Math.Min(labels.Length - 1, i));
            if (i == selected) return;
            selected = i;
            Invalidate();
            if (Picked != null) Picked(i);
        }

        protected override void OnMouseMove(MouseEventArgs e) { int h = Hit(e.Location); if (h != hover) { hover = h; Invalidate(); } base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = -1; base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); int h = Hit(e.Location); if (e.Button == MouseButtons.Left && h >= 0) Pick(h); }

        protected override bool IsInputKey(Keys k)
        {
            switch (k & Keys.KeyCode)
            {
                case Keys.Left: case Keys.Right: case Keys.Up: case Keys.Down: return true;
            }
            return base.IsInputKey(k);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Up) { Pick(selected - 1); e.Handled = true; }
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Down) { Pick(selected + 1); e.Handled = true; }
            else if (e.KeyCode == Keys.Home) { Pick(0); e.Handled = true; }
            else if (e.KeyCode == Keys.End) { Pick(labels.Length - 1); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void Draw(Graphics g)
        {
            if (!swatches)
            {
                var all = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
                UiKit.Fill(g, all, 8 * S, UiKit.Bg);
                UiKit.Stroke(g, all, 8 * S, UiKit.Line, 1);
            }
            for (int i = 0; i < labels.Length; i++)
            {
                RectangleF c = Cell(i);
                bool sel = i == selected, hot = i == hover;
                if (swatches)
                {
                    Color a = Settings.ThemeA[i], b = Settings.ThemeB[i];
                    UiKit.Fill(g, c, 9 * S, sel ? UiKit.Surface2 : hot ? UiKit.Mix(BackColor, UiKit.Surface2, 0.6f) : UiKit.Bg);
                    UiKit.Stroke(g, RectangleF.Inflate(c, -0.5f, -0.5f), 9 * S, sel ? a : hot ? UiKit.LineStrong : UiKit.Line, sel ? 1.6f * S : 1);
                    float d = 18 * S, cy = c.Y + 19 * S, cx = c.X + c.Width / 2;
                    using (var bb = new SolidBrush(b)) g.FillEllipse(bb, cx - d * 0.2f, cy - d / 2, d, d);
                    using (var ab = new SolidBrush(a)) g.FillEllipse(ab, cx - d * 0.8f, cy - d / 2, d, d);
                    UiKit.TextCenter(g, labels[i], Kit.Tiny, sel ? UiKit.Fg : UiKit.Muted, new RectangleF(c.X, c.Y + 34 * S, c.Width, 18 * S));
                }
                else
                {
                    if (sel) UiKit.Fill(g, c, 6 * S, UiKit.Surface2);
                    else if (hot) UiKit.Fill(g, c, 6 * S, UiKit.Mix(UiKit.Bg, UiKit.Surface2, 0.5f));
                    if (sel) using (var b = new SolidBrush(Kit.Accent)) g.FillRectangle(b, c.X + c.Width * 0.3f, c.Bottom - 2.5f * S, c.Width * 0.4f, 1.6f * S);
                    UiKit.TextCenter(g, labels[i], sel ? Kit.UiBold : Kit.Ui, sel ? UiKit.Fg : UiKit.Muted, new RectangleF(c.X, c.Y - 1 * S, c.Width, c.Height));
                }
            }
        }
    }

    class FlatButton : UiControl
    {
        public string Label;
        public readonly bool Primary;

        public FlatButton(UiKit kit, Color back, string label, bool primary) : base(kit, back)
        {
            Label = label;
            Primary = primary;
            AccessibleName = label;
            AccessibleRole = AccessibleRole.PushButton;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void Draw(Graphics g)
        {
            var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            if (Primary)
            {
                UiKit.Fill(g, r, 8 * S, Pressed ? UiKit.Mix(Kit.Accent, UiKit.Bg, 0.25f) : Hot ? UiKit.Mix(Kit.Accent, Color.White, 0.15f) : Kit.Accent);
                UiKit.TextCenter(g, Label, Kit.UiBold, Kit.AccentInk, r);
            }
            else
            {
                UiKit.Fill(g, r, 8 * S, Pressed ? UiKit.Line : Hot ? UiKit.Surface2 : UiKit.Mix(BackColor, UiKit.Surface2, 0.5f));
                UiKit.Stroke(g, r, 8 * S, Hot ? UiKit.LineStrong : UiKit.Line, 1);
                UiKit.TextCenter(g, Label, Kit.Ui, UiKit.Fg, r);
            }
        }
    }

    // The settings as they will be written to wavecursor.ini; lines that differ from the defaults are marked.
    class ConfigView : UiControl
    {
        List<KeyValuePair<string, string>> pairs = new List<KeyValuePair<string, string>>();
        HashSet<string> changed = new HashSet<string>();

        public ConfigView(UiKit kit, Color back) : base(kit, back)
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Cursor = Cursors.Default;
            AccessibleRole = AccessibleRole.Text;
            AccessibleName = "wavecursor.ini";
        }

        public void SetLines(List<KeyValuePair<string, string>> now, HashSet<string> diff)
        {
            pairs = now;
            changed = diff;
            AccessibleDescription = string.Join("; ", now.ConvertAll(delegate (KeyValuePair<string, string> kv) { return kv.Key + "=" + kv.Value; }).ToArray());
            Invalidate();
        }

        protected override void Draw(Graphics g)
        {
            var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            UiKit.Fill(g, r, 8 * S, UiKit.Bg);
            UiKit.Stroke(g, r, 8 * S, UiKit.Line, 1);
            float y = 12 * S, lh = 22 * S, x = 16 * S;
            UiKit.Text(g, "; WaveCursor settings", Kit.Mono, UiKit.Dim, x, y);
            y += lh * 1.3f;
            int keyW = 0;
            foreach (var kv in pairs) keyW = Math.Max(keyW, UiKit.Width(g, kv.Key, Kit.Mono));
            foreach (var kv in pairs)
            {
                bool diff = changed.Contains(kv.Key);
                if (diff)
                {
                    UiKit.Fill(g, new RectangleF(6 * S, y - 2 * S, Width - 12 * S, lh - 1 * S), 4 * S, Color.FromArgb(22, Kit.Accent));
                    using (var b = new SolidBrush(Kit.Accent)) g.FillRectangle(b, 6 * S, y - 1 * S, 2 * S, lh - 3 * S);
                }
                UiKit.Text(g, kv.Key, Kit.Mono, diff ? UiKit.Soft : UiKit.Muted, x, y);
                UiKit.Text(g, "=", Kit.Mono, UiKit.Dim, x + keyW + 6 * S, y);
                UiKit.Text(g, kv.Value, Kit.Mono, diff ? Kit.Accent : UiKit.Fg, x + keyW + 20 * S, y);
                y += lh;
            }
        }
    }

    class SettingsWindow : Form
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        public const string Version = "1.1.0";
        const float W = 1080, H = 560;
        static readonly string[] TrailLabels = { "Wave", "Glyphs", "Comet", "None" };
        static readonly Settings Defaults = new Settings();

        readonly Settings cfg;
        readonly SettingsHooks hooks;
        readonly UiKit kit = new UiKit();
        readonly List<UiControl> all = new List<UiControl>();
        readonly Choice themes, trails;
        readonly Slider trailMs, wave, follow, ring;
        readonly Toggle readout, rulers, ripples, sonar, stretch, startup, pause;
        readonly ConfigView ini;
        readonly FlatButton copy, folder, reset, done;
        readonly System.Windows.Forms.Timer saveTimer = new System.Windows.Forms.Timer(), syncTimer = new System.Windows.Forms.Timer(), copiedTimer = new System.Windows.Forms.Timer();
        string lastSnapshot = "";
        int changedCount;

        public SettingsWindow(Settings cfg, SettingsHooks hooks, Icon icon)
        {
            this.cfg = cfg;
            this.hooks = hooks;
            Text = "WaveCursor settings";
            if (icon != null) Icon = icon;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = UiKit.Bg;
            ForeColor = UiKit.Fg;
            DoubleBuffered = true;
            KeyPreview = true;

            Color p = UiKit.Surface;
            themes = Add(new Choice(kit, p, "Theme", Settings.ThemeLabels, true), 34, 120, 312, 58);
            trails = Add(new Choice(kit, p, "Trail", TrailLabels, false), 36, 210, 308, 34);
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            trailMs = Add(new Slider(kit, p, "Trail length", 100, 2000, 10, delegate (float v) { return v.ToString("0", ci) + " ms"; }, "short", "long"), 26, 252, 328, 58);
            wave = Add(new Slider(kit, p, "Wave height", 0, 3, 0.05f, delegate (float v) { return v.ToString("0.00", ci) + "×"; }, "flat", "tall"), 26, 310, 328, 58);
            follow = Add(new Slider(kit, p, "Ring follow", 0.03f, 0.6f, 0.01f, delegate (float v) { return v.ToString("0.00", ci); }, "floaty", "tight"), 26, 368, 328, 58);
            ring = Add(new Slider(kit, p, "Ring size", 6, 48, 1, delegate (float v) { return v.ToString("0", ci) + " px"; }, "small", "large"), 26, 426, 328, 58);

            float tx = 384, ty = 116, tw = 328, th = 48, tg = 52;
            readout = Add(new Toggle(kit, p, "Coordinate readout", "x, y and the pointer state beside the ring", "Ctrl+Alt+H"), tx, ty + tg * 0, tw, th);
            rulers = Add(new Toggle(kit, p, "Rulers and crosshair", "pixel rulers that follow the pointer", "Ctrl+Alt+X"), tx, ty + tg * 1, tw, th);
            ripples = Add(new Toggle(kit, p, "Click ripples", "wavy rings and sparks when you click", null), tx, ty + tg * 2, tw, th);
            sonar = Add(new Toggle(kit, p, "Idle sonar", "the ring breathes and pings when you stop", null), tx, ty + tg * 3, tw, th);
            stretch = Add(new Toggle(kit, p, "Stretch with speed", "the ring leans into fast moves", null), tx, ty + tg * 4, tw, th);
            startup = Add(new Toggle(kit, p, "Start with Windows", "run WaveCursor when you sign in", null), tx, ty + tg * 5, tw, th);
            pause = Add(new Toggle(kit, p, "Pause", "back to the normal pointers for now", "Ctrl+Alt+P"), tx, ty + tg * 6, tw, th);

            ini = Add(new ConfigView(kit, p), 752, 120, 292, 314);
            copy = Add(new FlatButton(kit, p, "Copy", false), 752, 446, 96, 32);
            folder = Add(new FlatButton(kit, p, "Open folder", false), 856, 446, 120, 32);
            reset = Add(new FlatButton(kit, UiKit.Bg, "Reset", false), 856, 510, 92, 34);
            done = Add(new FlatButton(kit, UiKit.Bg, "Done", true), 956, 510, 104, 34);

            themes.Picked += delegate (int i) { hooks.SetTheme(i); kit.SetTheme(i); Changed(true); };
            trails.Picked += delegate (int i) { cfg.Trail = i; Changed(false); };
            trailMs.ValueChanged += delegate (float v) { cfg.TrailMs = (int)Math.Round(v); Changed(false); };
            wave.ValueChanged += delegate (float v) { cfg.WaveAmplitude = v; Changed(false); };
            follow.ValueChanged += delegate (float v) { cfg.Smoothing = v; Changed(false); };
            ring.ValueChanged += delegate (float v) { cfg.RingSize = v; Changed(false); };
            readout.Toggled += delegate (bool on) { cfg.Hud = on; Changed(false); };
            rulers.Toggled += delegate (bool on) { cfg.Rulers = on; Changed(false); };
            ripples.Toggled += delegate (bool on) { cfg.Ripple = on; Changed(false); };
            sonar.Toggled += delegate (bool on) { cfg.Idle = on; Changed(false); };
            stretch.Toggled += delegate (bool on) { cfg.Stretch = on; Changed(false); };
            startup.Toggled += delegate (bool on) { hooks.SetStartup(on); startup.On = hooks.StartsWithWindows(); };
            pause.Toggled += delegate (bool on) { if (on != hooks.IsPaused()) hooks.TogglePause(); pause.On = hooks.IsPaused(); Invalidate(); };
            copy.Click += delegate { CopyIni(); };
            folder.Click += delegate { hooks.OpenFolder(); };
            reset.Click += delegate { ResetAll(); };
            done.Click += delegate { Close(); };

            saveTimer.Interval = 400;
            saveTimer.Tick += delegate { saveTimer.Stop(); hooks.Save(); };
            // the tray menu and the hotkeys change settings too; keep the window in step
            syncTimer.Interval = 300;
            syncTimer.Tick += delegate { if (Snapshot() != lastSnapshot) Pull(); };
            copiedTimer.Interval = 1400;
            copiedTimer.Tick += delegate { copiedTimer.Stop(); copy.Label = "Copy"; copy.Invalidate(); };

            ApplyScale(StartScale());
            Pull();
            PlaceOnScreen();
            Activated += delegate { startup.On = hooks.StartsWithWindows(); Pull(); };
            syncTimer.Start();
        }

        T Add<T>(T c, float x, float y, float w, float h) where T : UiControl
        {
            c.Logical = new RectangleF(x, y, w, h);
            c.TabIndex = all.Count;
            all.Add(c);
            Controls.Add(c);
            return c;
        }

        // ---- state

        string Snapshot()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var kv in cfg.Pairs()) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(';');
            sb.Append(hooks.IsPaused() ? "paused" : "on");
            return sb.ToString();
        }

        // settings -> controls (no events fire)
        void Pull()
        {
            kit.SetTheme(cfg.Theme);
            themes.Selected = cfg.Theme;
            trails.Selected = cfg.Trail;
            trailMs.Value = cfg.TrailMs;
            wave.Value = cfg.WaveAmplitude;
            follow.Value = cfg.Smoothing;
            ring.Value = cfg.RingSize;
            readout.On = cfg.Hud;
            rulers.On = cfg.Rulers;
            ripples.On = cfg.Ripple;
            sonar.On = cfg.Idle;
            stretch.On = cfg.Stretch;
            pause.On = hooks.IsPaused();
            RefreshIni();
            lastSnapshot = Snapshot();
            InvalidateAll();
        }

        void RefreshIni()
        {
            var now = cfg.Pairs();
            var defs = Defaults.Pairs();
            var diff = new HashSet<string>();
            for (int i = 0; i < now.Count; i++) if (now[i].Value != defs[i].Value) diff.Add(now[i].Key);
            changedCount = diff.Count;
            ini.SetLines(now, diff);
        }

        void Changed(bool themeChanged)
        {
            RefreshIni();
            lastSnapshot = Snapshot();
            saveTimer.Stop();
            saveTimer.Start();
            if (themeChanged) InvalidateAll();
            else Invalidate(new Rectangle((int)(736 * kit.S), (int)(84 * kit.S), (int)(324 * kit.S), (int)(40 * kit.S)));
        }

        void ResetAll()
        {
            cfg.ResetToDefaults();
            hooks.SetTheme(cfg.Theme);
            Pull();
            saveTimer.Stop();
            saveTimer.Start();
        }

        void CopyIni()
        {
            var lines = new List<string>();
            lines.Add("; WaveCursor settings (" + cfg.FilePath.Replace(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "%LOCALAPPDATA%") + ")");
            foreach (var kv in cfg.Pairs()) lines.Add(kv.Key + "=" + kv.Value);
            try
            {
                Clipboard.SetText(string.Join(Environment.NewLine, lines.ToArray()) + Environment.NewLine);
                copy.Label = "Copied";
            }
            catch (Exception ex) { Program.Log(ex); copy.Label = "Failed"; }
            copy.Invalidate();
            copiedTimer.Stop();
            copiedTimer.Start();
        }

        void InvalidateAll()
        {
            Invalidate();
            foreach (var c in all) c.Invalidate();
        }

        // ---- size, DPI and placement

        static float StartScale()
        {
            try
            {
                IntPtr mon = N.MonitorFromPoint(new N.POINT(Control.MousePosition.X, Control.MousePosition.Y), 2);
                uint dx, dy;
                if (N.GetDpiForMonitor(mon, 0, out dx, out dy) == 0 && dx > 0) return dx / 96f;
            }
            catch (Exception) { }
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96f;
        }

        void ApplyScale(float s)
        {
            kit.SetScale(s);
            SuspendLayout();
            foreach (var c in all) c.Place(s);
            ClientSize = new Size((int)Math.Round(W * s), (int)Math.Round(H * s));
            ResumeLayout();
            InvalidateAll();
        }

        void PlaceOnScreen()
        {
            Rectangle work = Screen.FromPoint(Control.MousePosition).WorkingArea;
            Location = new Point(work.X + Math.Max(0, (work.Width - Width) / 2), work.Y + Math.Max(0, (work.Height - Height) / 2));
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int on = 1, caption = UiKit.Bg.R | (UiKit.Bg.G << 8) | (UiKit.Bg.B << 16), border = UiKit.Line.R | (UiKit.Line.G << 8) | (UiKit.Line.B << 16);
                if (DwmSetWindowAttribute(Handle, 20, ref on, 4) != 0) DwmSetWindowAttribute(Handle, 19, ref on, 4);   // dark title bar
                DwmSetWindowAttribute(Handle, 35, ref caption, 4);   // Windows 11: caption colour
                DwmSetWindowAttribute(Handle, 34, ref border, 4);    // Windows 11: border colour
                int text = UiKit.Fg.R | (UiKit.Fg.G << 8) | (UiKit.Fg.B << 16);
                DwmSetWindowAttribute(Handle, 36, ref text, 4);      // Windows 11: title text colour
            }
            catch (Exception) { }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x02E0)   // WM_DPICHANGED: moved to a monitor with another scale
            {
                int dpi = (int)(m.WParam.ToInt64() & 0xFFFF);
                var r = (N.RECT)Marshal.PtrToStructure(m.LParam, typeof(N.RECT));
                if (dpi > 0) ApplyScale(dpi / 96f);
                Location = new Point(r.Left, r.Top);
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { Close(); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            syncTimer.Stop();
            copiedTimer.Stop();
            if (saveTimer.Enabled) { saveTimer.Stop(); hooks.Save(); }
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                saveTimer.Dispose();
                syncTimer.Dispose();
                copiedTimer.Dispose();
                kit.Dispose();
            }
            base.Dispose(disposing);
        }

        // ---- the form's own drawing: header, panels, footer

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = kit.S;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // header: the cursor mark, name, version and status
            float mx = 40 * s, my = 38 * s;
            using (var pen = new Pen(kit.Accent, 2.2f * s)) g.DrawEllipse(pen, mx - 13 * s, my - 13 * s, 26 * s, 26 * s);
            using (var pen = new Pen(Color.FromArgb(150, kit.Accent2), 1.6f * s))
            {
                var pts = new PointF[24];
                for (int i = 0; i < pts.Length; i++)
                {
                    float t = i / (float)(pts.Length - 1);
                    pts[i] = new PointF(mx - 32 * s + t * 18 * s, my + (float)Math.Sin(t * Math.PI * 2) * 3.5f * s);
                }
                g.DrawLines(pen, pts);
            }
            TrayApp.PaintDot(g, mx, my, kit.Accent, kit.AccentInk, s);

            UiKit.Text(g, "WaveCursor", kit.Head, UiKit.Fg, 64 * s, 16 * s);
            float vx = 64 * s + UiKit.Width(g, "WaveCursor", kit.Head) + 10 * s;
            UiKit.Text(g, "v" + Version, kit.MonoSmall, UiKit.Dim, vx, 25 * s);
            UiKit.Text(g, "Changes apply as you make them. Move the pointer around this window to try them.", kit.Small, UiKit.Muted, 65 * s, 46 * s);

            bool paused = hooks.IsPaused();
            string status = paused ? "paused" : "running";
            float sw = UiKit.Width(g, status, kit.MonoSmall) + 34 * s;
            var pill = new RectangleF(1060 * s - sw, 24 * s, sw, 26 * s);
            UiKit.Fill(g, pill, 13 * s, UiKit.Surface);
            UiKit.Stroke(g, pill, 13 * s, UiKit.Line, 1);
            using (var b = new SolidBrush(paused ? UiKit.Dim : kit.Accent)) g.FillEllipse(b, pill.X + 12 * s, pill.Y + 9 * s, 8 * s, 8 * s);
            UiKit.Text(g, status, kit.MonoSmall, paused ? UiKit.Muted : UiKit.Soft, pill.X + 26 * s, pill.Y + 5 * s);

            // the three panels
            DrawPanel(g, 20, 344);
            Caption(g, "theme", 36, 100);
            Caption(g, "trail", 36, 190);
            DrawPanel(g, 376, 344);
            Caption(g, "features", 392, 100);
            DrawPanel(g, 736, 324);
            UiKit.Text(g, "wavecursor.ini", kit.Mono, UiKit.Soft, 752 * s, 97 * s);
            UiKit.TextRight(g, changedCount == 0 ? "all defaults" : changedCount + " changed", kit.MonoSmall, changedCount == 0 ? UiKit.Dim : kit.Accent, 1044 * s, 98 * s);

            // footer
            UiKit.Text(g, "Ctrl+Alt+  T theme · W trail · X rulers · H readout · M measure · P pause", kit.MonoSmall, UiKit.Dim, 24 * s, 520 * s);
            UiKit.Text(g, "Double-click the tray icon to come back here.", kit.Small, UiKit.Dim, 24 * s, 538 * s);
        }

        void DrawPanel(Graphics g, float x, float w)
        {
            float s = kit.S;
            var r = new RectangleF(x * s, 84 * s, w * s, 410 * s);
            UiKit.Fill(g, r, 12 * s, UiKit.Surface);
            UiKit.Stroke(g, r, 12 * s, UiKit.Line, 1);
        }

        void Caption(Graphics g, string text, float x, float y)
        {
            UiKit.Text(g, text, kit.MonoSmall, UiKit.Dim, x * kit.S, y * kit.S);
        }
    }

    static class Program
    {
        static readonly object logLock = new object();

        public static void Log(Exception ex)
        {
            try
            {
                lock (logLock)
                {
                    string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WaveCursor");
                    Directory.CreateDirectory(dir);
                    string path = Path.Combine(dir, "wavecursor.log");
                    if (File.Exists(path) && new FileInfo(path).Length > 256 * 1024) File.Delete(path);
                    File.AppendAllText(path, DateTime.Now.ToString("s") + "  " + ex + Environment.NewLine);
                }
            }
            catch (Exception) { }
        }

        static bool Signal(string name)
        {
            EventWaitHandle ev;
            if (!EventWaitHandle.TryOpenExisting(name, out ev)) return false;
            using (ev) ev.Set();
            return true;
        }

        [STAThread]
        static int Main(string[] args)
        {
            bool openSettings = false;
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i].TrimStart('-', '/').ToLowerInvariant();
                if (arg == "exit" || arg == "quit") return Signal(TrayApp.ExitEventName) ? 0 : 1;
                if (arg == "settings") openSettings = true;
                if (arg == "demo") return DemoReel.Render(i + 1 < args.Length ? args[i + 1] : "demo-frames");
            }

            try { if (!N.SetProcessDpiAwarenessContext(new IntPtr(-4))) N.SetProcessDPIAware(); }
            catch (Exception) { try { N.SetProcessDPIAware(); } catch (Exception) { } }

            bool created;
            using (var mutex = new Mutex(true, @"Local\WaveCursorOverlay", out created))
            {
                if (!created)
                {
                    // already running: let that copy bring its settings window to the front
                    N.AllowSetForegroundWindow(-1);
                    Signal(TrayApp.PingEventName);
                    return 0;
                }
                AppDomain.CurrentDomain.UnhandledException += delegate (object s, UnhandledExceptionEventArgs e)
                {
                    Log(e.ExceptionObject as Exception ?? new Exception("unknown error"));
                    N.SystemParametersInfo(N.SPI_SETCURSORS, 0, IntPtr.Zero, 0);
                };
                Application.ThreadException += delegate (object s, ThreadExceptionEventArgs e) { Log(e.Exception); };
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayApp(openSettings));
            }
            return 0;
        }
    }
}
