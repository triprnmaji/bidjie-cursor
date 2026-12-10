using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CuteCursorLauncher
{
    internal static class Native
    {
        public const int WH_MOUSE_LL = 14;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_RBUTTONDOWN = 0x0204;

        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public const int SW_HIDE = 0;
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        public const byte AC_SRC_OVER = 0x00;
        public const byte AC_SRC_ALPHA = 0x01;
        public const int ULW_ALPHA = 0x00000002;

        public const uint SPI_SETCURSORS = 0x0057;
        public const uint SPI_SETCURSORSIZE = 0x2029;
        public const uint SPIF_UPDATEINIFILE = 0x01;
        public const uint SPIF_SENDCHANGE = 0x02;

        public const int WM_NCLBUTTONDOWN = 0xA1;
        public const int HT_CAPTION = 0x2;

        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int x; public int y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE { public int cx; public int cy; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        public static extern uint GetDoubleClickTime();

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UpdateLayeredWindow(
            IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
            IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetWindowPos(
            IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

        [DllImport("gdi32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DestroyIcon(IntPtr handle);

        public static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);
    }

    internal sealed class AppConfig
    {
        public string AppName = "Bidjie";
        public string Subtitle = "Cute Animated Desktop Cursor";
        public string BuildId = "1";
        public string Theme1Id = "pink";
        public string Theme1Label = "Pink Kawaii";
        public Color Theme1Bg = Color.FromArgb(255, 222, 232);
        public Color Theme1Accent = Color.FromArgb(244, 104, 158);
        public string Theme2Id = "white";
        public string Theme2Label = "White Cream";
        public Color Theme2Bg = Color.FromArgb(236, 244, 255);
        public Color Theme2Accent = Color.FromArgb(90, 165, 245);
        public string DefaultTheme = "pink";
        public int DefaultSize = 48;
        public Color WindowBg = Color.FromArgb(255, 248, 251);
        public Color CardBg = Color.White;
        public Color HeaderBg = Color.FromArgb(255, 232, 240);
        public Color BorderColor = Color.FromArgb(242, 210, 224);
        public Color TextPrimary = Color.FromArgb(56, 30, 42);
        public Color TextMuted = Color.FromArgb(132, 96, 112);
        public Color PrimaryBtn = Color.FromArgb(244, 104, 158);
        public Color PrimaryBtnHover = Color.FromArgb(228, 84, 142);

        private static Color ParseColor(string val, Color fallback)
        {
            if (string.IsNullOrEmpty(val)) return fallback;
            string[] parts = val.Split(',');
            if (parts.Length != 3) return fallback;
            int r, g, b;
            if (int.TryParse(parts[0].Trim(), out r) && int.TryParse(parts[1].Trim(), out g) && int.TryParse(parts[2].Trim(), out b))
            {
                return Color.FromArgb(
                    Math.Max(0, Math.Min(255, r)),
                    Math.Max(0, Math.Min(255, g)),
                    Math.Max(0, Math.Min(255, b)));
            }
            return fallback;
        }

        public static AppConfig LoadEmbedded()
        {
            var cfg = new AppConfig();
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream("app_config.txt"))
            {
                if (s == null) return cfg;
                using (var reader = new StreamReader(s, Encoding.UTF8))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        line = line.Trim();
                        if (line.Length == 0 || line.StartsWith("#")) continue;
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string k = line.Substring(0, eq).Trim();
                        string v = line.Substring(eq + 1).Trim();
                        switch (k)
                        {
                            case "AppName": cfg.AppName = v; break;
                            case "Subtitle": cfg.Subtitle = v; break;
                            case "BuildId": cfg.BuildId = v; break;
                            case "Theme1Id": cfg.Theme1Id = v; break;
                            case "Theme1Label": cfg.Theme1Label = v; break;
                            case "Theme1Bg": cfg.Theme1Bg = ParseColor(v, cfg.Theme1Bg); break;
                            case "Theme1Accent": cfg.Theme1Accent = ParseColor(v, cfg.Theme1Accent); break;
                            case "Theme2Id": cfg.Theme2Id = v; break;
                            case "Theme2Label": cfg.Theme2Label = v; break;
                            case "Theme2Bg": cfg.Theme2Bg = ParseColor(v, cfg.Theme2Bg); break;
                            case "Theme2Accent": cfg.Theme2Accent = ParseColor(v, cfg.Theme2Accent); break;
                            case "DefaultTheme": cfg.DefaultTheme = v; break;
                            case "DefaultSize":
                                int sz;
                                if (int.TryParse(v, out sz)) cfg.DefaultSize = sz;
                                break;
                            case "WindowBg": cfg.WindowBg = ParseColor(v, cfg.WindowBg); break;
                            case "CardBg": cfg.CardBg = ParseColor(v, cfg.CardBg); break;
                            case "HeaderBg": cfg.HeaderBg = ParseColor(v, cfg.HeaderBg); break;
                            case "BorderColor": cfg.BorderColor = ParseColor(v, cfg.BorderColor); break;
                            case "TextPrimary": cfg.TextPrimary = ParseColor(v, cfg.TextPrimary); break;
                            case "TextMuted": cfg.TextMuted = ParseColor(v, cfg.TextMuted); break;
                            case "PrimaryBtn": cfg.PrimaryBtn = ParseColor(v, cfg.PrimaryBtn); break;
                            case "PrimaryBtnHover": cfg.PrimaryBtnHover = ParseColor(v, cfg.PrimaryBtnHover); break;
                        }
                    }
                }
            }
            return cfg;
        }
    }

    internal static class CursorManager
    {
        public static readonly string[] CursorKeys =
        {
            "Arrow", "Hand", "Wait", "AppStarting", "IBeam", "No", "Help",
            "Crosshair", "SizeNS", "SizeWE", "SizeNWSE", "SizeNESW", "SizeAll"
        };

        public static string GetAppDataDir(AppConfig cfg)
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                cfg.AppName);
        }

        public static string EnsureAssetsExtracted(AppConfig cfg)
        {
            string baseDir = GetAppDataDir(cfg);
            string assetsDir = Path.Combine(baseDir, "assets");
            string stampPath = Path.Combine(baseDir, "version.stamp");

            bool needExtract = !Directory.Exists(assetsDir)
                || !File.Exists(stampPath)
                || File.ReadAllText(stampPath, Encoding.UTF8).Trim() != cfg.BuildId
                || !File.Exists(Path.Combine(assetsDir, cfg.Theme1Id, "Arrow.ani"))
                || !File.Exists(Path.Combine(assetsDir, cfg.Theme2Id, "Arrow.ani"));

            if (!needExtract) return assetsDir;

            Directory.CreateDirectory(assetsDir);
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream res = asm.GetManifestResourceStream("assets.zip"))
            {
                if (res == null)
                    throw new InvalidOperationException("Embedded assets.zip tidak ditemukan.");
                using (var zip = new ZipArchive(res, ZipArchiveMode.Read))
                {
                    foreach (ZipArchiveEntry entry in zip.Entries)
                    {
                        if (string.IsNullOrEmpty(entry.Name)) continue;
                        string rel = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                        string dest = Path.GetFullPath(Path.Combine(assetsDir, rel));
                        if (!dest.StartsWith(Path.GetFullPath(assetsDir), StringComparison.OrdinalIgnoreCase))
                            continue;
                        Directory.CreateDirectory(Path.GetDirectoryName(dest));
                        using (Stream es = entry.Open())
                        using (FileStream fs = File.Create(dest))
                        {
                            es.CopyTo(fs);
                        }
                    }
                }
            }

            File.WriteAllText(stampPath, cfg.BuildId, Encoding.UTF8);
            return assetsDir;
        }

        private static bool IsCustomPackPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            return path.IndexOf(@"\Bidjie\", StringComparison.OrdinalIgnoreCase) >= 0
                || path.IndexOf(@"\Spermie\", StringComparison.OrdinalIgnoreCase) >= 0
                || path.IndexOf(@"\CuteTestis\", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static Dictionary<string, string> GetWindowsDefaultMap()
        {
            string winCursors = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                "Cursors");
            var candidates = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Arrow", "aero_arrow.cur" },
                { "Hand", "aero_link.cur" },
                { "Wait", "aero_busy.ani" },
                { "AppStarting", "aero_working.ani" },
                { "IBeam", "" },
                { "No", "aero_unavail.cur" },
                { "Help", "aero_helpsel.cur" },
                { "Crosshair", "" },
                { "SizeNS", "aero_ns.cur" },
                { "SizeWE", "aero_ew.cur" },
                { "SizeNWSE", "aero_nwse.cur" },
                { "SizeNESW", "aero_nesw.cur" },
                { "SizeAll", "aero_move.cur" }
            };
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string k in CursorKeys)
            {
                string file;
                if (candidates.TryGetValue(k, out file) && !string.IsNullOrEmpty(file))
                {
                    string full = Path.Combine(winCursors, file);
                    result[k] = File.Exists(full) ? full : "";
                }
                else
                {
                    result[k] = "";
                }
            }
            return result;
        }

        public static void EnsureBackupSaved(AppConfig cfg)
        {
            string baseDir = GetAppDataDir(cfg);
            Directory.CreateDirectory(baseDir);
            string backupPath = Path.Combine(baseDir, "backup_cursors.txt");

            // Jika backup sudah ada dan valid (bukan path Bidjie/Spermie), pertahankan
            if (File.Exists(backupPath))
            {
                bool poisoned = false;
                foreach (string line in File.ReadAllLines(backupPath, Encoding.UTF8))
                {
                    if (IsCustomPackPath(line)) { poisoned = true; break; }
                }
                if (!poisoned) return;
            }

            bool currentIsCustom = false;
            var currentMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            int currentSize = 32;
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", false))
            {
                if (key != null)
                {
                    foreach (string k in CursorKeys)
                    {
                        string val = key.GetValue(k) as string ?? "";
                        if (IsCustomPackPath(val)) currentIsCustom = true;
                        currentMap[k] = val;
                    }
                    object sz = key.GetValue("CursorBaseSize");
                    int parsed;
                    if (sz != null && int.TryParse(sz.ToString(), out parsed) && parsed >= 32 && parsed <= 128)
                        currentSize = parsed;
                }
            }

            Dictionary<string, string> toSave = currentIsCustom ? GetWindowsDefaultMap() : currentMap;
            int sizeToSave = currentIsCustom ? 32 : currentSize;

            var lines = new List<string>();
            foreach (string k in CursorKeys)
            {
                string v;
                if (!toSave.TryGetValue(k, out v)) v = "";
                lines.Add(k + "=" + v);
            }
            lines.Add("CursorBaseSize=" + sizeToSave);
            File.WriteAllLines(backupPath, lines.ToArray(), Encoding.UTF8);
        }

        public static void ApplyTheme(AppConfig cfg, string themeId, int cursorSize)
        {
            string assetsDir = EnsureAssetsExtracted(cfg);
            string themeDir = Path.Combine(assetsDir, themeId);
            foreach (string k in CursorKeys)
            {
                string ani = Path.Combine(themeDir, k + ".ani");
                if (!File.Exists(ani))
                    throw new FileNotFoundException("File kursor tidak ditemukan: " + ani);
            }

            EnsureBackupSaved(cfg);

            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", true))
            {
                if (key == null) throw new InvalidOperationException("Gagal membuka Registry Cursors.");
                foreach (string k in CursorKeys)
                {
                    key.SetValue(k, Path.Combine(themeDir, k + ".ani"), RegistryValueKind.String);
                }
                key.SetValue("CursorBaseSize", cursorSize, RegistryValueKind.DWord);
            }

            RefreshWindowsCursors(cursorSize);
        }

        public static void ResetToBackup(AppConfig cfg)
        {
            string backupPath = Path.Combine(GetAppDataDir(cfg), "backup_cursors.txt");
            var defaults = GetWindowsDefaultMap();
            var map = new Dictionary<string, string>(defaults, StringComparer.OrdinalIgnoreCase);
            int restoreSize = 32;
            bool poisoned = false;

            if (File.Exists(backupPath))
            {
                foreach (string line in File.ReadAllLines(backupPath, Encoding.UTF8))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1);
                    if (string.Equals(k, "CursorBaseSize", StringComparison.OrdinalIgnoreCase))
                    {
                        int parsed;
                        if (int.TryParse(v.Trim(), out parsed) && parsed >= 32 && parsed <= 128)
                            restoreSize = parsed;
                    }
                    else if (IsCustomPackPath(v))
                    {
                        poisoned = true;
                    }
                    else
                    {
                        map[k] = v;
                    }
                }
            }

            if (poisoned)
            {
                map = defaults;
                restoreSize = 32;
                try { File.Delete(backupPath); } catch { }
            }

            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", true))
            {
                if (key == null) throw new InvalidOperationException("Gagal membuka Registry Cursors.");
                foreach (string k in CursorKeys)
                {
                    string v;
                    if (!map.TryGetValue(k, out v)) v = "";
                    key.SetValue(k, v, RegistryValueKind.String);
                }
                key.SetValue("", "Windows Default", RegistryValueKind.String);
                key.SetValue("Scheme Source", 2, RegistryValueKind.DWord);
                key.SetValue("CursorBaseSize", restoreSize, RegistryValueKind.DWord);
            }

            RefreshWindowsCursors(restoreSize);
        }

        private static void RefreshWindowsCursors(int cursorSize)
        {
            if (!Native.SystemParametersInfo(
                    Native.SPI_SETCURSORSIZE, 0, new IntPtr(cursorSize),
                    Native.SPIF_UPDATEINIFILE | Native.SPIF_SENDCHANGE))
            {
                throw new InvalidOperationException("Gagal mengatur ukuran cursor (" + cursorSize + " px).");
            }
            if (!Native.SystemParametersInfo(
                    Native.SPI_SETCURSORS, 0, IntPtr.Zero, Native.SPIF_SENDCHANGE))
            {
                throw new InvalidOperationException("Gagal merefresh cursor Windows.");
            }
        }
    }

    internal sealed class RippleEffect
    {
        public int X, Y, DelayMs, DurationMs;
        public long StartTick;
        public float StartRadius, EndRadius, StartStroke, EndStroke;
        public Color CoreColor, HaloColor;
    }

    internal sealed class BubbleEffect
    {
        public float OriginX, OriginY, Vx, Vy, Gravity, Radius;
        public long StartTick;
        public int DurationMs;
        public Color FillColor, OutlineColor;
    }

    internal sealed class ClickOverlayForm : Form
    {
        private readonly List<RippleEffect> _ripples = new List<RippleEffect>();
        private readonly List<BubbleEffect> _bubbles = new List<BubbleEffect>();
        private readonly System.Windows.Forms.Timer _timer;
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly Random _rng = new Random();
        private IntPtr _hookId = IntPtr.Zero;
        private readonly Native.LowLevelMouseProc _hookProc;
        private long _lastLeftClickTick = -10000;
        private int _lastLeftClickX, _lastLeftClickY;
        private bool _isVisible;

        public bool Active { get; private set; }
        public Color PrimaryRipple { get; set; }
        public Color AccentRipple { get; set; }
        public Color HaloRipple { get; set; }
        public bool LastLayeredUpdateOk { get; private set; }
        public int LastWin32Error { get; private set; }

        public ClickOverlayForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Bounds = new Rectangle(0, 0, 1, 1);

            PrimaryRipple = Color.FromArgb(248, 252, 255);
            AccentRipple = Color.FromArgb(244, 114, 168);
            HaloRipple = Color.FromArgb(46, 22, 34);

            _timer = new System.Windows.Forms.Timer { Interval = 15 };
            _timer.Tick += (s, e) => RenderFrame();
            _hookProc = HookCallback;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT
                            | Native.WS_EX_TOPMOST | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        public bool StartClickFX()
        {
            if (Active) return true;
            if (!IsHandleCreated) { IntPtr _ = Handle; }
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                IntPtr hMod = Native.GetModuleHandle(curModule != null ? curModule.ModuleName : null);
                _hookId = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, _hookProc, hMod, 0);
            }
            if (_hookId == IntPtr.Zero)
                _hookId = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, _hookProc, IntPtr.Zero, 0);
            Active = (_hookId != IntPtr.Zero);
            return Active;
        }

        public void StopClickFX()
        {
            Active = false;
            if (_hookId != IntPtr.Zero)
            {
                Native.UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }
            _ripples.Clear();
            _bubbles.Clear();
            _timer.Stop();
            if (_isVisible && IsHandleCreated)
            {
                Native.ShowWindow(Handle, Native.SW_HIDE);
                _isVisible = false;
            }
        }

        public void TriggerDemoRightClick(int x, int y)
        {
            if (!IsHandleCreated) { IntPtr _ = Handle; }
            HandleRightClick(x, y);
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && Active)
            {
                int msg = wParam.ToInt32();
                if (msg == Native.WM_LBUTTONDOWN || msg == Native.WM_RBUTTONDOWN)
                {
                    var info = (Native.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.MSLLHOOKSTRUCT));
                    int px = info.pt.x;
                    int py = info.pt.y;
                    try
                    {
                        if (IsHandleCreated && !IsDisposed)
                        {
                            BeginInvoke((Action)(() =>
                            {
                                if (!Active) return;
                                if (msg == Native.WM_LBUTTONDOWN) HandleLeftClick(px, py);
                                else HandleRightClick(px, py);
                            }));
                        }
                    }
                    catch { }
                }
            }
            return Native.CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        private void HandleLeftClick(int x, int y)
        {
            long now = _clock.ElapsedMilliseconds;
            uint dblMs = Math.Min(550u, Math.Max(200u, Native.GetDoubleClickTime()));
            Size dblSize = SystemInformation.DoubleClickSize;
            bool isDouble = (now - _lastLeftClickTick) <= dblMs
                         && Math.Abs(x - _lastLeftClickX) <= Math.Max(12, dblSize.Width * 2)
                         && Math.Abs(y - _lastLeftClickY) <= Math.Max(12, dblSize.Height * 2);

            if (isDouble)
            {
                _lastLeftClickTick = -10000;
                SpawnBurst(x, y, 2, 7, 36f, 44f);
            }
            else
            {
                _lastLeftClickTick = now;
                _lastLeftClickX = x;
                _lastLeftClickY = y;
                SpawnSingle(x, y);
            }
        }

        private void HandleRightClick(int x, int y)
        {
            SpawnBurst(x, y, 2, 10, 34f, 46f);
        }

        private void SpawnSingle(int x, int y)
        {
            long now = _clock.ElapsedMilliseconds;
            _ripples.Add(new RippleEffect
            {
                X = x, Y = y, StartTick = now, DelayMs = 0, DurationMs = 250,
                StartRadius = 4f, EndRadius = 28f, StartStroke = 2.4f, EndStroke = 0.7f,
                CoreColor = PrimaryRipple, HaloColor = HaloRipple
            });
            SpawnBubbles(x, y, now, 3, 12f, 22f, 1.6f, 2.6f, 4f, 4f, 240);
            EnsureAnimating();
        }

        private void SpawnBurst(int x, int y, int rings, int bubbleCount, float r1, float r2)
        {
            long now = _clock.ElapsedMilliseconds;
            _ripples.Add(new RippleEffect
            {
                X = x, Y = y, StartTick = now, DelayMs = 0, DurationMs = 320,
                StartRadius = 4f, EndRadius = r1, StartStroke = 2.8f, EndStroke = 0.8f,
                CoreColor = AccentRipple, HaloColor = HaloRipple
            });
            if (rings > 1)
            {
                _ripples.Add(new RippleEffect
                {
                    X = x, Y = y, StartTick = now, DelayMs = 60, DurationMs = 350,
                    StartRadius = 5f, EndRadius = r2, StartStroke = 2.1f, EndStroke = 0.6f,
                    CoreColor = PrimaryRipple, HaloColor = HaloRipple
                });
            }
            SpawnBubbles(x, y, now, bubbleCount, 22f, 48f, 2.2f, 4.4f, 10f, 14f, 370);
            EnsureAnimating();
        }

        private void SpawnBubbles(int x, int y, long now, int count, float minD, float maxD, float minR, float maxR, float up, float grav, int dur)
        {
            double baseAng = _rng.NextDouble() * Math.PI * 2.0;
            for (int i = 0; i < count; i++)
            {
                double ang = baseAng + i * (Math.PI * 2.0 / count) + (_rng.NextDouble() - 0.5) * 0.45;
                float dist = minD + (float)_rng.NextDouble() * (maxD - minD);
                _bubbles.Add(new BubbleEffect
                {
                    OriginX = x, OriginY = y,
                    Vx = (float)Math.Cos(ang) * dist,
                    Vy = (float)Math.Sin(ang) * dist - up,
                    Gravity = grav,
                    Radius = minR + (float)_rng.NextDouble() * (maxR - minR),
                    StartTick = now,
                    DurationMs = dur + _rng.Next(90),
                    FillColor = (i % 2 == 0) ? PrimaryRipple : AccentRipple,
                    OutlineColor = HaloRipple
                });
            }
        }

        private void EnsureAnimating()
        {
            if (!_timer.Enabled) _timer.Start();
            RenderFrame();
        }

        private void RenderFrame()
        {
            long now = _clock.ElapsedMilliseconds;
            _ripples.RemoveAll(r => (now - r.StartTick) >= (r.DelayMs + r.DurationMs));
            _bubbles.RemoveAll(b => (now - b.StartTick) >= b.DurationMs);

            if (_ripples.Count == 0 && _bubbles.Count == 0)
            {
                _timer.Stop();
                if (_isVisible)
                {
                    Native.ShowWindow(Handle, Native.SW_HIDE);
                    _isVisible = false;
                }
                return;
            }

            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var r in _ripples)
            {
                float pad = r.EndRadius + 10f;
                minX = Math.Min(minX, r.X - pad); minY = Math.Min(minY, r.Y - pad);
                maxX = Math.Max(maxX, r.X + pad); maxY = Math.Max(maxY, r.Y + pad);
            }
            foreach (var b in _bubbles)
            {
                float pad = 68f;
                minX = Math.Min(minX, b.OriginX - pad); minY = Math.Min(minY, b.OriginY - pad);
                maxX = Math.Max(maxX, b.OriginX + pad); maxY = Math.Max(maxY, b.OriginY + pad);
            }

            int left = (int)Math.Floor(minX), top = (int)Math.Floor(minY);
            int width = Math.Max(2, (int)Math.Ceiling(maxX - minX));
            int height = Math.Max(2, (int)Math.Ceiling(maxY - minY));

            using (var bmp = new Bitmap(width, height, PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                foreach (var r in _ripples)
                {
                    long elapsed = now - r.StartTick - r.DelayMs;
                    if (elapsed < 0) continue;
                    float t = Math.Min(1f, (float)elapsed / r.DurationMs);
                    float ease = 1f - (float)Math.Pow(1f - t, 3.0);
                    float radius = r.StartRadius + (r.EndRadius - r.StartRadius) * ease;
                    float stroke = r.StartStroke + (r.EndStroke - r.StartStroke) * ease;
                    int alpha = Math.Max(0, Math.Min(255, (int)(230f * (1f - t) * (1f - t * 0.4f))));
                    float lx = r.X - left, ly = r.Y - top;

                    using (var haloPen = new Pen(Color.FromArgb((int)(alpha * 0.45f), r.HaloColor), stroke + 1.8f))
                        g.DrawEllipse(haloPen, lx - radius, ly - radius, radius * 2f, radius * 2f);
                    using (var corePen = new Pen(Color.FromArgb(alpha, r.CoreColor), stroke))
                        g.DrawEllipse(corePen, lx - radius, ly - radius, radius * 2f, radius * 2f);
                }

                foreach (var b in _bubbles)
                {
                    long elapsed = now - b.StartTick;
                    if (elapsed < 0) continue;
                    float t = Math.Min(1f, (float)elapsed / b.DurationMs);
                    float ease = 1f - (float)Math.Pow(1f - t, 2.4);
                    float bx = b.OriginX - left + b.Vx * ease;
                    float by = b.OriginY - top + b.Vy * ease + (b.Gravity * t * t);
                    float br = b.Radius * (1f - 0.45f * t);
                    int alpha = Math.Max(0, Math.Min(255, (int)(240f * (1f - t * t))));

                    using (var pen = new Pen(Color.FromArgb((int)(alpha * 0.72f), b.OutlineColor), 1.1f))
                    using (var brush = new SolidBrush(Color.FromArgb(alpha, b.FillColor)))
                    {
                        g.FillEllipse(brush, bx - br, by - br, br * 2f, br * 2f);
                        g.DrawEllipse(pen, bx - br, by - br, br * 2f, br * 2f);
                    }
                }

                PushBitmap(bmp, left, top);
            }
        }

        private void PushBitmap(Bitmap bmp, int screenX, int screenY)
        {
            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            IntPtr memDc = Native.CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero, oldBitmap = IntPtr.Zero;
            try
            {
                hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
                oldBitmap = Native.SelectObject(memDc, hBitmap);
                var pt = new Native.POINT { x = screenX, y = screenY };
                var sz = new Native.SIZE { cx = bmp.Width, cy = bmp.Height };
                var src = new Native.POINT();
                var blend = new Native.BLENDFUNCTION { BlendOp = Native.AC_SRC_OVER, SourceConstantAlpha = 255, AlphaFormat = Native.AC_SRC_ALPHA };

                LastLayeredUpdateOk = Native.UpdateLayeredWindow(Handle, screenDc, ref pt, ref sz, memDc, ref src, 0, ref blend, Native.ULW_ALPHA);
                LastWin32Error = LastLayeredUpdateOk ? 0 : Marshal.GetLastWin32Error();

                if (!_isVisible)
                {
                    Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
                    _isVisible = true;
                }
            }
            finally
            {
                Native.ReleaseDC(IntPtr.Zero, screenDc);
                if (hBitmap != IntPtr.Zero) { Native.SelectObject(memDc, oldBitmap); Native.DeleteObject(hBitmap); }
                Native.DeleteDC(memDc);
            }
        }
    }

    internal static class DrawUtils
    {
        public static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int d = Math.Max(2, radius * 2);
            var path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class PillButton : Control
    {
        private bool _hover;
        private bool _pressed;
        public int CornerRadius { get; set; }
        public Color FillColor { get; set; }
        public Color HoverColor { get; set; }
        public Color BorderColor { get; set; }
        public Color ActiveBorderColor { get; set; }
        public Color DotColor { get; set; }
        public bool ShowDot { get; set; }
        public bool Selected { get; set; }
        public float BorderWidth { get; set; }
        public string VectorGlyph { get; set; }

        public PillButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            CornerRadius = 14;
            BorderWidth = 1.6f;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Rectangle rect = new Rectangle(1, 1, Width - 3, Height - 3);
            if (_pressed) rect.Offset(0, 1);

            Color bg = _hover ? HoverColor : FillColor;
            Color bCol = Selected ? ActiveBorderColor : BorderColor;
            float bW = Selected ? 2.4f : BorderWidth;

            using (GraphicsPath path = DrawUtils.RoundedRect(rect, Math.Min(CornerRadius, (Height - 4) / 2)))
            using (var brush = new SolidBrush(bg))
            using (var pen = new Pen(bCol, bW))
            {
                g.FillPath(brush, path);
                if (bCol.A > 0) g.DrawPath(pen, path);
            }

            if (!string.IsNullOrEmpty(VectorGlyph))
            {
                float cx = rect.X + rect.Width * 0.5f;
                float cy = rect.Y + rect.Height * 0.5f;
                float arm = Math.Max(4f, Math.Min(rect.Width, rect.Height) * 0.17f);
                using (var gp = new Pen(ForeColor, Math.Max(1.8f, rect.Height * 0.065f))
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                })
                {
                    if (VectorGlyph == "min")
                    {
                        g.DrawLine(gp, cx - arm, cy, cx + arm, cy);
                    }
                    else if (VectorGlyph == "close")
                    {
                        g.DrawLine(gp, cx - arm, cy - arm, cx + arm, cy + arm);
                        g.DrawLine(gp, cx + arm, cy - arm, cx - arm, cy + arm);
                    }
                }
                return;
            }

            Rectangle textRect = rect;
            if (ShowDot)
            {
                int dotD = 12;
                int dotX = rect.X + 14;
                int dotY = rect.Y + (rect.Height - dotD) / 2;
                using (var db = new SolidBrush(DotColor))
                using (var dp = new Pen(Color.FromArgb(65, 0, 0, 0), 1.2f))
                {
                    g.FillEllipse(db, dotX, dotY, dotD, dotD);
                    g.DrawEllipse(dp, dotX, dotY, dotD, dotD);
                }
                textRect = new Rectangle(dotX + dotD + 8, rect.Y, rect.Width - (dotX + dotD + 14), rect.Height);
            }

            TextFormatFlags flags = ShowDot
                ? (TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis)
                : (TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, Text, Font, textRect, ForeColor, flags);
        }
    }

    internal sealed class CuteSwitch : Control
    {
        private bool _checked;
        public bool Checked
        {
            get { return _checked; }
            set { if (_checked != value) { _checked = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } }
        }
        public Color OnColor { get; set; }
        public Color OffColor { get; set; }
        public event EventHandler CheckedChanged;

        public CuteSwitch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(48, 26);
            Cursor = Cursors.Hand;
            OnColor = Color.FromArgb(244, 104, 158);
            OffColor = Color.FromArgb(215, 205, 212);
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle track = new Rectangle(1, 1, Width - 3, Height - 3);
            int r = (Height - 4) / 2;
            using (GraphicsPath path = DrawUtils.RoundedRect(track, r))
            using (var bg = new SolidBrush(_checked ? OnColor : OffColor))
            {
                g.FillPath(bg, path);
            }
            int knob = Height - 8;
            int kx = _checked ? (Width - knob - 5) : 4;
            using (var kb = new SolidBrush(Color.White))
            {
                g.FillEllipse(kb, kx, 4, knob, knob);
            }
        }
    }

    internal sealed class LauncherForm : Form
    {
        private readonly AppConfig _cfg;
        private readonly ClickOverlayForm _overlay;
        private readonly NotifyIcon _tray;
        private readonly Icon _appIcon;

        private string _selectedTheme;
        private int _selectedSize;
        private PillButton _btnTheme1;
        private PillButton _btnTheme2;
        private readonly List<PillButton> _sizeBtns = new List<PillButton>();
        private CuteSwitch _fxSwitch;
        private Label _statusLbl;
        private PictureBox _previewBox;
        private Image _previewGif;
        private float _uiScale = 1f;

        private int S(int v) { return (int)Math.Round(v * _uiScale); }
        private Rectangle SR(int x, int y, int w, int h) { return new Rectangle(S(x), S(y), S(w), S(h)); }

        public LauncherForm(AppConfig cfg, ClickOverlayForm overlay, Icon appIcon)
        {
            _cfg = cfg;
            _overlay = overlay;
            _appIcon = appIcon;
            _selectedTheme = cfg.DefaultTheme;
            _selectedSize = cfg.DefaultSize;

            using (Graphics g = CreateGraphics())
            {
                _uiScale = Math.Max(1f, g.DpiX / 96f);
            }

            Text = cfg.AppName + " - Custom Cursor";
            Icon = appIcon;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(S(430), S(560));
            BackColor = cfg.WindowBg;
            DoubleBuffered = true;

            using (GraphicsPath path = DrawUtils.RoundedRect(new Rectangle(0, 0, ClientSize.Width, ClientSize.Height), S(24)))
            {
                Region = new Region(path);
            }

            BuildUI();
            _tray = BuildTray();
            SyncSelectionUI();
            SyncOverlayColors();
        }

        private void BuildUI()
        {
            // Header bar (draggable)
            var header = new Panel { Bounds = SR(0, 0, 430, 74), BackColor = _cfg.HeaderBg };
            header.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { Native.ReleaseCapture(); Native.SendMessage(Handle, Native.WM_NCLBUTTONDOWN, Native.HT_CAPTION, 0); } };

            var title = new Label
            {
                Text = _cfg.AppName + " Cursor",
                Font = new Font("Segoe UI", 15f, FontStyle.Bold),
                ForeColor = _cfg.TextPrimary,
                Bounds = SR(22, 14, 280, 28),
                BackColor = Color.Transparent,
            };
            title.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { Native.ReleaseCapture(); Native.SendMessage(Handle, Native.WM_NCLBUTTONDOWN, Native.HT_CAPTION, 0); } };

            var sub = new Label
            {
                Text = _cfg.Subtitle,
                Font = new Font("Segoe UI", 9f),
                ForeColor = _cfg.TextMuted,
                Bounds = SR(23, 43, 290, 20),
                BackColor = Color.Transparent,
            };
            sub.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { Native.ReleaseCapture(); Native.SendMessage(Handle, Native.WM_NCLBUTTONDOWN, Native.HT_CAPTION, 0); } };

            var btnMin = new PillButton
            {
                Text = "",
                VectorGlyph = "min",
                ForeColor = _cfg.TextPrimary,
                FillColor = Color.FromArgb(140, 255, 255, 255),
                HoverColor = Color.White,
                BorderColor = _cfg.BorderColor,
                Bounds = SR(344, 21, 32, 32),
                CornerRadius = S(16),
            };
            btnMin.Click += (s, e) => MinimizeToTray();

            var btnClose = new PillButton
            {
                Text = "",
                VectorGlyph = "close",
                ForeColor = _cfg.TextPrimary,
                FillColor = Color.FromArgb(140, 255, 255, 255),
                HoverColor = Color.FromArgb(255, 224, 230),
                BorderColor = _cfg.BorderColor,
                Bounds = SR(382, 21, 32, 32),
                CornerRadius = S(16),
            };
            btnClose.Click += (s, e) => CloseApp();

            header.Controls.AddRange(new Control[] { title, sub, btnMin, btnClose });
            Controls.Add(header);

            // Preview card
            var previewCard = new Panel { Bounds = SR(22, 88, 386, 134), BackColor = _cfg.CardBg };
            previewCard.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = DrawUtils.RoundedRect(new Rectangle(0, 0, previewCard.Width - 1, previewCard.Height - 1), S(16)))
                using (var pen = new Pen(_cfg.BorderColor, 1.4f))
                    e.Graphics.DrawPath(pen, p);
            };

            _previewBox = new PictureBox
            {
                Bounds = SR(10, 10, 366, 114),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent,
            };
            using (Stream gs = Assembly.GetExecutingAssembly().GetManifestResourceStream("preview.gif"))
            {
                if (gs != null)
                {
                    var ms = new MemoryStream();
                    gs.CopyTo(ms);
                    ms.Position = 0;
                    _previewGif = Image.FromStream(ms);
                    _previewBox.Image = _previewGif;
                }
            }
            previewCard.Controls.Add(_previewBox);
            Controls.Add(previewCard);

            // Theme section
            var lblTheme = new Label
            {
                Text = "Pilih Tema (13 Action Pack)",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = _cfg.TextPrimary,
                Bounds = SR(24, 236, 260, 22),
            };
            Controls.Add(lblTheme);

            _btnTheme1 = new PillButton
            {
                Text = _cfg.Theme1Label,
                ShowDot = true,
                DotColor = _cfg.Theme1Accent,
                FillColor = _cfg.CardBg,
                HoverColor = _cfg.Theme1Bg,
                BorderColor = _cfg.BorderColor,
                ActiveBorderColor = _cfg.Theme1Accent,
                ForeColor = _cfg.TextPrimary,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Bounds = SR(22, 262, 186, 46),
                CornerRadius = S(14),
            };
            _btnTheme1.Click += (s, e) => { _selectedTheme = _cfg.Theme1Id; SyncSelectionUI(); };

            _btnTheme2 = new PillButton
            {
                Text = _cfg.Theme2Label,
                ShowDot = true,
                DotColor = _cfg.Theme2Accent,
                FillColor = _cfg.CardBg,
                HoverColor = _cfg.Theme2Bg,
                BorderColor = _cfg.BorderColor,
                ActiveBorderColor = _cfg.Theme2Accent,
                ForeColor = _cfg.TextPrimary,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Bounds = SR(222, 262, 186, 46),
                CornerRadius = S(14),
            };
            _btnTheme2.Click += (s, e) => { _selectedTheme = _cfg.Theme2Id; SyncSelectionUI(); };
            Controls.AddRange(new Control[] { _btnTheme1, _btnTheme2 });

            // Size section
            var lblSize = new Label
            {
                Text = "Ukuran Kursor",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = _cfg.TextPrimary,
                Bounds = SR(24, 322, 200, 22),
            };
            Controls.Add(lblSize);

            int[] sizes = { 32, 40, 48, 56 };
            string[] sizeLabels = { "32 px", "40 px", "48 px", "56 px" };
            for (int i = 0; i < sizes.Length; i++)
            {
                int szVal = sizes[i];
                var sb = new PillButton
                {
                    Text = sizeLabels[i],
                    Tag = szVal,
                    FillColor = _cfg.CardBg,
                    HoverColor = _cfg.HeaderBg,
                    BorderColor = _cfg.BorderColor,
                    ActiveBorderColor = _cfg.PrimaryBtn,
                    ForeColor = _cfg.TextPrimary,
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                    Bounds = SR(22 + i * 99, 348, 90, 38),
                    CornerRadius = S(12),
                };
                sb.Click += (s, e) => { _selectedSize = szVal; SyncSelectionUI(); };
                _sizeBtns.Add(sb);
                Controls.Add(sb);
            }

            // ClickFX card
            var fxCard = new Panel { Bounds = SR(22, 400, 386, 56), BackColor = _cfg.CardBg };
            fxCard.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = DrawUtils.RoundedRect(new Rectangle(0, 0, fxCard.Width - 1, fxCard.Height - 1), S(14)))
                using (var pen = new Pen(_cfg.BorderColor, 1.4f))
                    e.Graphics.DrawPath(pen, p);
            };
            var fxTitle = new Label
            {
                Text = "ClickFX: Efek Klik & Muncrat",
                UseMnemonic = false,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = _cfg.TextPrimary,
                Bounds = SR(14, 9, 280, 20),
            };
            var fxSub = new Label
            {
                Text = "Ripple klik kiri, double-click & klik kanan",
                UseMnemonic = false,
                Font = new Font("Segoe UI", 8.2f),
                ForeColor = _cfg.TextMuted,
                Bounds = SR(14, 29, 290, 18),
            };
            _fxSwitch = new CuteSwitch
            {
                Bounds = SR(322, 15, 48, 26),
                OnColor = _cfg.PrimaryBtn,
            };
            _fxSwitch.CheckedChanged += (s, e) =>
            {
                if (_fxSwitch.Checked)
                {
                    SyncOverlayColors();
                    if (_overlay.StartClickFX()) SetStatus("ClickFX aktif! Coba klik kiri / kanan di layar.");
                    else { _fxSwitch.Checked = false; SetStatus("Gagal memasang ClickFX hook."); }
                }
                else
                {
                    _overlay.StopClickFX();
                    SetStatus("ClickFX dimatikan.");
                }
            };
            fxCard.Controls.AddRange(new Control[] { fxTitle, fxSub, _fxSwitch });
            Controls.Add(fxCard);

            // Apply & Reset buttons
            var btnApply = new PillButton
            {
                Text = "Pasang Kursor Sekarang",
                FillColor = _cfg.PrimaryBtn,
                HoverColor = _cfg.PrimaryBtnHover,
                BorderColor = Color.Transparent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Bounds = SR(22, 470, 246, 46),
                CornerRadius = S(16),
            };
            btnApply.Click += (s, e) => ApplySelected();

            var btnReset = new PillButton
            {
                Text = "Reset Default",
                FillColor = _cfg.CardBg,
                HoverColor = Color.FromArgb(255, 234, 238),
                BorderColor = _cfg.BorderColor,
                ForeColor = _cfg.TextPrimary,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Bounds = SR(278, 470, 130, 46),
                CornerRadius = S(16),
            };
            btnReset.Click += (s, e) => ResetAll();

            Controls.AddRange(new Control[] { btnApply, btnReset });

            _statusLbl = new Label
            {
                Text = "Siap! Pilih tema lalu klik Pasang Kursor Sekarang.",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = _cfg.TextMuted,
                TextAlign = ContentAlignment.MiddleCenter,
                Bounds = SR(22, 524, 386, 22),
            };
            Controls.Add(_statusLbl);
        }

        private NotifyIcon BuildTray()
        {
            var menu = new ContextMenuStrip();
            var openItem = new ToolStripMenuItem("Buka " + _cfg.AppName);
            var apply1 = new ToolStripMenuItem("Pasang " + _cfg.Theme1Label);
            var apply2 = new ToolStripMenuItem("Pasang " + _cfg.Theme2Label);
            var fxItem = new ToolStripMenuItem("Toggle ClickFX");
            var resetItem = new ToolStripMenuItem("Reset ke Default");
            var exitItem = new ToolStripMenuItem("Keluar");

            openItem.Click += (s, e) => RestoreFromTray();
            apply1.Click += (s, e) => { _selectedTheme = _cfg.Theme1Id; SyncSelectionUI(); ApplySelected(); };
            apply2.Click += (s, e) => { _selectedTheme = _cfg.Theme2Id; SyncSelectionUI(); ApplySelected(); };
            fxItem.Click += (s, e) => { _fxSwitch.Checked = !_fxSwitch.Checked; };
            resetItem.Click += (s, e) => ResetAll();
            exitItem.Click += (s, e) => CloseApp();

            menu.Items.AddRange(new ToolStripItem[]
            {
                openItem, new ToolStripSeparator(),
                apply1, apply2, fxItem, resetItem,
                new ToolStripSeparator(), exitItem
            });

            var tray = new NotifyIcon
            {
                Icon = _appIcon,
                Text = _cfg.AppName + " Cursor",
                ContextMenuStrip = menu,
                Visible = true,
            };
            tray.DoubleClick += (s, e) => RestoreFromTray();
            return tray;
        }

        private void SyncSelectionUI()
        {
            _btnTheme1.Selected = (_selectedTheme == _cfg.Theme1Id);
            _btnTheme1.FillColor = _btnTheme1.Selected ? _cfg.Theme1Bg : _cfg.CardBg;
            _btnTheme1.Invalidate();

            _btnTheme2.Selected = (_selectedTheme == _cfg.Theme2Id);
            _btnTheme2.FillColor = _btnTheme2.Selected ? _cfg.Theme2Bg : _cfg.CardBg;
            _btnTheme2.Invalidate();

            foreach (PillButton sb in _sizeBtns)
            {
                sb.Selected = ((int)sb.Tag == _selectedSize);
                sb.FillColor = sb.Selected ? _cfg.HeaderBg : _cfg.CardBg;
                sb.Invalidate();
            }
            SyncOverlayColors();
        }

        private void SyncOverlayColors()
        {
            bool isFirst = (_selectedTheme == _cfg.Theme1Id);
            _overlay.PrimaryRipple = Color.FromArgb(248, 252, 255);
            _overlay.AccentRipple = isFirst ? _cfg.Theme1Accent : _cfg.Theme2Accent;
            _overlay.HaloRipple = _cfg.TextPrimary;
        }

        private void ApplySelected()
        {
            try
            {
                CursorManager.ApplyTheme(_cfg, _selectedTheme, _selectedSize);
                SyncOverlayColors();
                string label = (_selectedTheme == _cfg.Theme1Id) ? _cfg.Theme1Label : _cfg.Theme2Label;
                SetStatus("Terpasang: " + label + " (" + _selectedSize + " px, 13 action)!");
            }
            catch (Exception ex)
            {
                SetStatus("Error: " + ex.Message);
            }
        }

        private void ResetAll()
        {
            try
            {
                _fxSwitch.Checked = false;
                CursorManager.ResetToBackup(_cfg);
                SetStatus("Kursor berhasil dikembalikan ke setelan awal.");
            }
            catch (Exception ex)
            {
                SetStatus("Error: " + ex.Message);
            }
        }

        private void SetStatus(string text)
        {
            _statusLbl.Text = text;
        }

        public void MinimizeToTray()
        {
            Hide();
            ShowInTaskbar = false;
        }

        public void RestoreFromTray()
        {
            ShowInTaskbar = true;
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        public void CloseApp()
        {
            _overlay.StopClickFX();
            _tray.Visible = false;
            Application.Exit();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = DrawUtils.RoundedRect(new Rectangle(1, 1, ClientSize.Width - 3, ClientSize.Height - 3), S(23)))
            using (var pen = new Pen(_cfg.BorderColor, 1.8f))
            {
                e.Graphics.DrawPath(pen, p);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_tray != null) _tray.Dispose();
                if (_previewGif != null) _previewGif.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal static class Program
    {
        private static bool HasArg(string[] args, string flag)
        {
            foreach (string a in args)
                if (string.Equals(a, flag, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static Icon CreateDefaultIcon(AppConfig cfg)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream("app.ico"))
            {
                if (s != null) return new Icon(s);
            }
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(cfg.PrimaryBtn)) g.FillEllipse(b, 2, 2, 28, 28);
                IntPtr h = bmp.GetHicon();
                try { using (Icon t = Icon.FromHandle(h)) return (Icon)t.Clone(); }
                finally { Native.DestroyIcon(h); }
            }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            try { Native.SetProcessDpiAwarenessContext(Native.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2); }
            catch { try { Native.SetProcessDPIAware(); } catch { } }

            AppConfig cfg = AppConfig.LoadEmbedded();

            if (HasArg(args, "--self-test"))
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                string dir = CursorManager.EnsureAssetsExtracted(cfg);
                using (var ov = new ClickOverlayForm())
                {
                    bool hookOk = ov.StartClickFX();
                    Point p = Cursor.Position;
                    ov.TriggerDemoRightClick(p.X, p.Y);
                    bool drawOk = ov.LastLayeredUpdateOk;
                    ov.StopClickFX();
                    Console.WriteLine("SELF_TEST app={0} extracted={1} hookOk={2} drawOk={3}", cfg.AppName, Directory.Exists(dir), hookOk, drawOk);
                    return (Directory.Exists(dir) && hookOk && drawOk) ? 0 : 1;
                }
            }

            if (HasArg(args, "--render-ui") && args.Length >= 2)
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                string outPng = args[args.Length - 1];
                using (var ov = new ClickOverlayForm())
                using (Icon appIcon = CreateDefaultIcon(cfg))
                using (var form = new LauncherForm(cfg, ov, appIcon))
                {
                    form.ShowInTaskbar = false;
                    form.Location = new Point(-32000, -32000);
                    form.Show();
                    Application.DoEvents();
                    using (var bmp = new Bitmap(form.Width, form.Height))
                    {
                        form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
                        bmp.Save(outPng, ImageFormat.Png);
                    }
                    form.Hide();
                }
                return 0;
            }

            string mutexName = @"Local\" + cfg.AppName + "OneFileCursor";
            string showEventName = @"Local\" + cfg.AppName + "OneFileShow";

            bool createdNew;
            using (var mutex = new Mutex(true, mutexName, out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        using (EventWaitHandle ev = EventWaitHandle.OpenExisting(showEventName))
                            ev.Set();
                    }
                    catch { }
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                using (var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, showEventName))
                using (var overlay = new ClickOverlayForm())
                using (Icon appIcon = CreateDefaultIcon(cfg))
                using (var form = new LauncherForm(cfg, overlay, appIcon))
                {
                    RegisteredWaitHandle waitHandle = ThreadPool.RegisterWaitForSingleObject(
                        showEvent,
                        (state, timedOut) =>
                        {
                            try
                            {
                                if (form.IsHandleCreated && !form.IsDisposed)
                                    form.BeginInvoke((Action)(() => form.RestoreFromTray()));
                            }
                            catch { }
                        },
                        null, -1, false);

                    try
                    {
                        Application.Run(form);
                    }
                    finally
                    {
                        waitHandle.Unregister(null);
                        overlay.StopClickFX();
                    }
                }
            }

            return 0;
        }
    }
}
