using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.CSharp;

namespace AutoWorkout
{
    internal static class NativeMethods
    {
        public const int SM_XVIRTUALSCREEN = 76;
        public const int SM_YVIRTUALSCREEN = 77;
        public const int SM_CXVIRTUALSCREEN = 78;
        public const int SM_CYVIRTUALSCREEN = 79;
        public const int SM_CXSCREEN = 0;
        public const int SM_CYSCREEN = 1;

        public const int SRCCOPY = 0x00CC0020;
        public const int BI_RGB = 0;
        public const int DIB_RGB_COLORS = 0;

        public const int INPUT_MOUSE = 0;
        public const int INPUT_KEYBOARD = 1;

        public const uint MOUSEEVENTF_MOVE = 0x0001;
        public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        public const uint MOUSEEVENTF_LEFTUP = 0x0004;

        public const uint KEYEVENTF_SCANCODE = 0x0008;
        public const uint KEYEVENTF_KEYUP = 0x0002;

        public const int VK_F5 = 0x74;
        public const int VK_F6 = 0x75;
        public const int VK_F7 = 0x76;
        public const int VK_F8 = 0x77;
        public const int VK_F9 = 0x78;
        public const int VK_F10 = 0x79;
        public const int VK_OEM_4 = 0xDB; // '['
        public const int VK_OEM_6 = 0xDD; // ']'
        public const ushort VK_W = 0x57;
        public const ushort VK_S = 0x53;
        public const ushort VK_A = 0x41;
        public const ushort VK_D = 0x44;
        public const ushort VK_E = 0x45;
        public const ushort VK_F = 0x46;

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int nIndex);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        public static extern uint MapVirtualKey(uint uCode, uint uMapType);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        public static extern bool BitBlt(
            IntPtr hdcDest, int nXDest, int nYDest, int nWidth, int nHeight,
            IntPtr hdcSrc, int nXSrc, int nYSrc, int dwRop);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateDIBSection(
            IntPtr hdc, ref BITMAPINFO pbmi, uint iUsage,
            out IntPtr ppvBits, IntPtr hSection, uint dwOffset);

        [DllImport("winmm.dll")]
        public static extern uint timeBeginPeriod(uint uPeriod);

        [DllImport("winmm.dll")]
        public static extern uint timeEndPeriod(uint uPeriod);

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public uint biSize;
            public int biWidth;
            public int biHeight;
            public ushort biPlanes;
            public ushort biBitCount;
            public uint biCompression;
            public uint biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public uint biClrUsed;
            public uint biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFO
        {
            public BITMAPINFOHEADER bmiHeader;
            public uint bmiColors;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public int type;
            public InputUnion U;
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        public static void EnableDpiAwareness()
        {
            try
            {
                // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = -4
                if (!SetProcessDpiAwarenessContext(new IntPtr(-4)))
                {
                    SetProcessDPIAware();
                }
            }
            catch
            {
                try { SetProcessDPIAware(); } catch { }
            }
        }

        public static void ClickLeftMouse(int holdMs)
        {
            INPUT[] down = new INPUT[1];
            down[0].type = INPUT_MOUSE;
            down[0].U.mi.dwFlags = MOUSEEVENTF_LEFTDOWN;
            SendInput(1, down, Marshal.SizeOf(typeof(INPUT)));

            if (holdMs > 0) Thread.Sleep(holdMs);

            INPUT[] up = new INPUT[1];
            up[0].type = INPUT_MOUSE;
            up[0].U.mi.dwFlags = MOUSEEVENTF_LEFTUP;
            SendInput(1, up, Marshal.SizeOf(typeof(INPUT)));
        }

        public static void MouseLeftDown()
        {
            INPUT[] down = new INPUT[1];
            down[0].type = INPUT_MOUSE;
            down[0].U.mi.dwFlags = MOUSEEVENTF_LEFTDOWN;
            SendInput(1, down, Marshal.SizeOf(typeof(INPUT)));
        }

        public static void MouseLeftUp()
        {
            INPUT[] up = new INPUT[1];
            up[0].type = INPUT_MOUSE;
            up[0].U.mi.dwFlags = MOUSEEVENTF_LEFTUP;
            SendInput(1, up, Marshal.SizeOf(typeof(INPUT)));
        }

        public static void MoveMouseRelative(int dx, int dy)
        {
            INPUT[] mv = new INPUT[1];
            mv[0].type = INPUT_MOUSE;
            mv[0].U.mi.dx = dx;
            mv[0].U.mi.dy = dy;
            mv[0].U.mi.dwFlags = MOUSEEVENTF_MOVE;
            SendInput(1, mv, Marshal.SizeOf(typeof(INPUT)));
        }

        public static void KeyDownScan(ushort virtualKey)
        {
            ushort scan = (ushort)MapVirtualKey(virtualKey, 0);
            INPUT[] down = new INPUT[1];
            down[0].type = INPUT_KEYBOARD;
            down[0].U.ki.wVk = 0;
            down[0].U.ki.wScan = scan;
            down[0].U.ki.dwFlags = KEYEVENTF_SCANCODE;
            SendInput(1, down, Marshal.SizeOf(typeof(INPUT)));
        }

        public static void KeyUpScan(ushort virtualKey)
        {
            ushort scan = (ushort)MapVirtualKey(virtualKey, 0);
            INPUT[] up = new INPUT[1];
            up[0].type = INPUT_KEYBOARD;
            up[0].U.ki.wVk = 0;
            up[0].U.ki.wScan = scan;
            up[0].U.ki.dwFlags = KEYEVENTF_SCANCODE | KEYEVENTF_KEYUP;
            SendInput(1, up, Marshal.SizeOf(typeof(INPUT)));
        }

        public static void ClickLeftMouseAsync(int holdMs)
        {
            MouseLeftDown();
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { if (holdMs > 0) Thread.Sleep(holdMs); }
                finally { MouseLeftUp(); }
            });
        }

        public static void PressScanKey(ushort virtualKey, int holdMs)
        {
            KeyDownScan(virtualKey);
            if (holdMs > 0) Thread.Sleep(holdMs);
            KeyUpScan(virtualKey);
        }

        public static void PressScanKeyAsync(ushort virtualKey, int holdMs)
        {
            KeyDownScan(virtualKey);
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { if (holdMs > 0) Thread.Sleep(holdMs); }
                finally { KeyUpScan(virtualKey); }
            });
        }
    }

    internal sealed class FastScreenCapture : IDisposable
    {
        private IntPtr _screenDc;
        private IntPtr _memDc;
        private IntPtr _dibBitmap;
        private IntPtr _oldObj;
        private IntPtr _bitsPtr;
        private int _width;
        private int _height;
        private byte[] _buffer;

        public int Width { get { return _width; } }
        public int Height { get { return _height; } }
        public int Stride { get { return _width * 4; } }

        public byte[] CaptureRect(Rectangle rect)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return null;
            EnsureSize(rect.Width, rect.Height);

            NativeMethods.BitBlt(
                _memDc, 0, 0, _width, _height,
                _screenDc, rect.X, rect.Y,
                NativeMethods.SRCCOPY);

            Marshal.Copy(_bitsPtr, _buffer, 0, _buffer.Length);
            return _buffer;
        }

        private void EnsureSize(int w, int h)
        {
            if (_screenDc == IntPtr.Zero)
            {
                _screenDc = NativeMethods.GetDC(IntPtr.Zero);
                _memDc = NativeMethods.CreateCompatibleDC(_screenDc);
            }
            if (_width == w && _height == h && _dibBitmap != IntPtr.Zero)
            {
                return;
            }

            ReleaseBitmap();

            NativeMethods.BITMAPINFO bmi = new NativeMethods.BITMAPINFO();
            bmi.bmiHeader.biSize = (uint)Marshal.SizeOf(typeof(NativeMethods.BITMAPINFOHEADER));
            bmi.bmiHeader.biWidth = w;
            bmi.bmiHeader.biHeight = -h; // top-down DIB
            bmi.bmiHeader.biPlanes = 1;
            bmi.bmiHeader.biBitCount = 32;
            bmi.bmiHeader.biCompression = NativeMethods.BI_RGB;

            _dibBitmap = NativeMethods.CreateDIBSection(
                _memDc, ref bmi, NativeMethods.DIB_RGB_COLORS,
                out _bitsPtr, IntPtr.Zero, 0);

            _oldObj = NativeMethods.SelectObject(_memDc, _dibBitmap);
            _width = w;
            _height = h;
            _buffer = new byte[w * h * 4];
        }

        private void ReleaseBitmap()
        {
            if (_oldObj != IntPtr.Zero && _memDc != IntPtr.Zero)
            {
                NativeMethods.SelectObject(_memDc, _oldObj);
                _oldObj = IntPtr.Zero;
            }
            if (_dibBitmap != IntPtr.Zero)
            {
                NativeMethods.DeleteObject(_dibBitmap);
                _dibBitmap = IntPtr.Zero;
            }
            _bitsPtr = IntPtr.Zero;
        }

        public void Dispose()
        {
            ReleaseBitmap();
            if (_memDc != IntPtr.Zero)
            {
                NativeMethods.DeleteDC(_memDc);
                _memDc = IntPtr.Zero;
            }
            if (_screenDc != IntPtr.Zero)
            {
                NativeMethods.ReleaseDC(IntPtr.Zero, _screenDc);
                _screenDc = IntPtr.Zero;
            }
        }
    }

    internal struct FrameDetection
    {
        public bool BarVisible;
        public bool PointerFound;
        public double PointerX;      // relative to track left
        public double PointerHalfW;

        public bool WhiteZoneFound;
        public double WhiteLeft;     // relative to track left
        public double WhiteRight;
        public double WhiteCenter;

        public bool GoldZoneFound;
        public double GoldLeft;      // relative to track left
        public double GoldRight;
        public double GoldCenter;

        public double DarkRatio;
    }

    internal struct PanningDetection
    {
        public bool BarVisible;
        public bool WaterFound;
        public double WaterX;        // center relative to track left
        public double WaterLeft;
        public double WaterRight;
        public double DarkRatio;
        public int WaterPixels;
        public int LeftZoneR;        // avg R of left target square (gold ~190 vs dim ~97)
        public int RightZoneR;       // avg R of right target square (gold ~190 vs dim ~97)
    }

    public sealed class HotConfig
    {
        public volatile int BarLeadMs = 33;
        public volatile int BarCooldownMs = 220;
        public volatile int BarHoldMs = 25;
        public volatile int BarMinStableFrames = 2;
        public double BarMinWhitePct = 1.9;
        public volatile int BarVelWindowFrames = 5;

        public volatile int PanLeadMs = 30;
        public volatile int PanEdgePct = 7;
        public volatile int PanCooldownMs = 200;
        public volatile int PanHoldMs = 45;
        public volatile int PanVelWindowFrames = 5;

        public volatile int TapIntervalMs = 45;
        public volatile int TapHoldMs = 18;
        public volatile int ScrubHalfMs = 45;
        public volatile int ScrubAmpPx = 220;

        public bool LoadFromIni(string path)
        {
            if (!File.Exists(path)) return false;
            try
            {
                string[] lines;
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                {
                    lines = sr.ReadToEnd().Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                }

                for (int i = 0; i < lines.Length; i++)
                {
                    string s = lines[i].Trim();
                    if (s.Length == 0 || s[0] == '#' || s[0] == ';') continue;
                    int eq = s.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = s.Substring(0, eq).Trim();
                    string v = s.Substring(eq + 1).Trim();

                    int iv;
                    double dv;
                    if (string.Equals(k, "barLeadMs", StringComparison.OrdinalIgnoreCase) && int.TryParse(v, out iv)) BarLeadMs = ClampInt(iv, -50, 200);
                    else if (string.Equals(k, "barCooldownMs", StringComparison.OrdinalIgnoreCase) && int.TryParse(v, out iv)) BarCooldownMs = ClampInt(iv, 80, 1000);
                    else if (string.Equals(k, "barHoldMs", StringComparison.OrdinalIgnoreCase) && int.TryParse(v, out iv)) BarHoldMs = ClampInt(iv, 8, 80);
                    else if (string.Equals(k, "barMinStableFrames", StringComparison.OrdinalIgnoreCase) && int.TryParse(v, out iv)) BarMinStableFrames = ClampInt(iv, 1, 10);
                    else if (string.Equals(k, "barMinWhitePct", StringComparison.OrdinalIgnoreCase) && double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out dv)) BarMinWhitePct = Math.Max(0.5, Math.Min(15.0, dv));
                    else if (string.Equals(k, "barVelWindowFrames", StringComparison.OrdinalIgnoreCase) && int.TryParse(v, out iv)) BarVelWindowFrames = ClampInt(iv, 2, 10);
                    else if (string.Equals(k, "panLeadMs", StringComparison.OrdinalIgnoreCase) && int.TryParse(v, out iv)) PanLeadMs = ClampInt(iv, -50, 200);
                    else if (string.Equals(k, "panEdgePct", StringComparison.OrdinalIgnoreCase) && int.TryParse(v, out iv)) PanEdgePct = ClampInt(iv, 5, 26);
                    else if (string.Equals(k, "panCooldownMs", StringComparison.OrdinalIgnoreCase) && int.TryParse(v, out iv)) PanCooldownMs = ClampInt(iv, 80, 1000);
                    else if (string.Equals(k, "panHoldMs", StringComparison.OrdinalIgnoreCase) && int.TryParse(v, out iv)) PanHoldMs = ClampInt(iv, 8, 80);
                    else if (string.Equals(k, "panVelWindowFrames", StringComparison.OrdinalIgnoreCase) && int.TryParse(v, out iv)) PanVelWindowFrames = ClampInt(iv, 2, 10);
                    else if (string.Equals(k, "tapIntervalMs", StringComparison.OrdinalIgnoreCase) && int.TryParse(v, out iv)) TapIntervalMs = ClampInt(iv, 15, 5000);
                    else if (string.Equals(k, "tapHoldMs", StringComparison.OrdinalIgnoreCase) && int.TryParse(v, out iv)) TapHoldMs = ClampInt(iv, 8, 60);
                    else if (string.Equals(k, "scrubHalfMs", StringComparison.OrdinalIgnoreCase) && int.TryParse(v, out iv)) ScrubHalfMs = ClampInt(iv, 16, 200);
                    else if (string.Equals(k, "scrubAmpPx", StringComparison.OrdinalIgnoreCase) && int.TryParse(v, out iv)) ScrubAmpPx = ClampInt(iv, 40, 600);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static int ClampInt(int v, int lo, int hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }
    }

    public struct BarFrameInput
    {
        public double NowSec;
        public int TrackWidth;
        public bool BarVisible;
        public bool PointerFound;
        public double PointerX;
        public bool WhiteZoneFound;
        public double WhiteLeft;
        public double WhiteRight;
        public double WhiteCenter;
        public bool GoldZoneFound;
        public double GoldLeft;
        public double GoldRight;
        public double GoldCenter;
        public int TargetMode; // 0 = white core, 1 = full gold
        public bool CanFire;
    }

    public struct BarDecision
    {
        public bool Fire;
        public double Velocity;
        public double PredX;
        public bool WaitingRearm;
        public string DebugNote;
    }

    public struct PanFrameInput
    {
        public double NowSec;
        public int TrackWidth;
        public bool BarVisible;
        public bool WaterFound;
        public double WaterX;
        public double WaterLeft;
        public double WaterRight;
        public int WaterPixels;
        public int LeftZoneR;
        public int RightZoneR;
        public bool CanFire;
    }

    public struct PanDecision
    {
        public int FireKey; // 0 = none, -1 = A, +1 = D
        public double Velocity;
        public double PredX;
        public int SideLock;
        public string DebugNote;
    }

    public interface ITuningStrategy
    {
        string Version { get; }
        void Reset();
        BarDecision StepBar(BarFrameInput input, HotConfig cfg);
        PanDecision StepPan(PanFrameInput input, HotConfig cfg);
    }

    internal sealed class BuiltinFallbackStrategy : ITuningStrategy
    {
        public string Version { get { return "v2026.12.21 (白条33-43ms + 淘金PLL锁相+金框方向锁+零黑屏异步按键)"; } }

        private const int BUF_LEN = 12;
        private readonly double[] _barT = new double[BUF_LEN];
        private readonly double[] _barX = new double[BUF_LEN];
        private int _barCount = 0;
        private double _barVel = 0.0;
        private bool _barHasVel = false;
        private double _lastBounceTime = -10.0;
        private double _lastStutterTime = -10.0;

        private double _prevTargetCenter = -1000.0;
        private int _stableTargetFrames = 0;

        private bool _waitingRearm = false;
        private double _lastBarClickTime = -10.0;
        private double _lastBarClickTarget = -1000.0;
        private int _lastBarClickDir = 0;

        private readonly double[] _panT = new double[BUF_LEN];
        private readonly double[] _panX = new double[BUF_LEN];
        private int _panCount = 0;
        private double _panVel = 0.0;
        private bool _panHasVel = false;
        private double _panLastStutterTime = -10.0;
        private int _panSideLock = 0;
        private double _lastPanClickTime = -10.0;
        private double _panIdleSince = -1.0;
        private double _lastPanKickTime = -10.0;
        private int _panKickToggle = -1; // -1 = A, +1 = D
        private double _panPeakNegVel = 0.0;
        private double _panPeakPosVel = 0.0;

        private double _panLastTurnT = -10.0;
        private double _panHalfPeriod = 0.400;
        private int _panTurnCount = 0;
        private bool _panPhaseLocked = false;
        private int _panLastTurnSide = 0;

        public void Reset()
        {
            _barCount = 0;
            _barVel = 0.0;
            _barHasVel = false;
            _lastBounceTime = -10.0;
            _lastStutterTime = -10.0;
            _prevTargetCenter = -1000.0;
            _stableTargetFrames = 0;
            _waitingRearm = false;
            _lastBarClickTime = -10.0;
            _lastBarClickTarget = -1000.0;
            _lastBarClickDir = 0;

            _panCount = 0;
            _panVel = 0.0;
            _panHasVel = false;
            _panLastStutterTime = -10.0;
            _panSideLock = 0;
            _lastPanClickTime = -10.0;
            _panIdleSince = -1.0;
            _lastPanKickTime = -10.0;
            _panKickToggle = -1;
            _panPeakNegVel = 0.0;
            _panPeakPosVel = 0.0;

            _panLastTurnT = -10.0;
            _panHalfPeriod = 0.400;
            _panTurnCount = 0;
            _panPhaseLocked = false;
            _panLastTurnSide = 0;
        }

        public BarDecision StepBar(BarFrameInput inp, HotConfig cfg)
        {
            BarDecision dec = new BarDecision();

            if (!inp.BarVisible || !inp.PointerFound || inp.TrackWidth <= 0)
            {
                _barCount = 0;
                _barHasVel = false;
                _barVel = 0.0;
                _stableTargetFrames = 0;
                _waitingRearm = false;
                dec.PredX = -1.0;
                return dec;
            }

            double now = inp.NowSec;
            double ptrX = inp.PointerX;

            if (_barCount == 0)
            {
                PushSample(_barT, _barX, ref _barCount, now, ptrX);
                _barVel = 0.0;
                _barHasVel = false;
            }
            else
            {
                double lastX = _barX[_barCount - 1];
                double lastT = _barT[_barCount - 1];
                double dx = ptrX - lastX;
                double dt = now - lastT;

                if (Math.Abs(dx) >= 0.35)
                {
                    if (dt >= 0.001 && dt <= 0.22)
                    {
                        double vInst = dx / dt;
                        if (Math.Abs(vInst) <= inp.TrackWidth * 6.0)
                        {
                            if (_barHasVel && Math.Sign(vInst) != Math.Sign(_barVel))
                            {
                                double preservedMag = (Math.Abs(_barVel) >= inp.TrackWidth * 0.8)
                                    ? Math.Abs(_barVel)
                                    : Math.Abs(vInst);
                                _barVel = Math.Sign(vInst) * preservedMag;
                                _lastBounceTime = now;
                                _barT[0] = now;
                                _barX[0] = ptrX;
                                _barCount = 1;
                                _barHasVel = true;
                            }
                            else if (_barHasVel && dt > 0.026)
                            {
                                _lastStutterTime = now;
                                _barT[0] = now;
                                _barX[0] = ptrX;
                                _barCount = 1;
                            }
                            else
                            {
                                PushSample(_barT, _barX, ref _barCount, now, ptrX);
                                bool postDisturbanceSettled = ((now - _lastBounceTime) > 0.045) && ((now - _lastStutterTime) > 0.045);
                                if (_barCount >= 3 && postDisturbanceSettled)
                                {
                                    int win = Math.Max(3, Math.Min(cfg.BarVelWindowFrames, _barCount));
                                    int oldIdx = _barCount - win;
                                    double wDt = _barT[_barCount - 1] - _barT[oldIdx];
                                    double wDx = _barX[_barCount - 1] - _barX[oldIdx];
                                    if (wDt >= 0.020)
                                    {
                                        _barVel = wDx / wDt;
                                        _barHasVel = true;
                                    }
                                }
                                else if (!_barHasVel && _barCount >= 2)
                                {
                                    double wDt = _barT[_barCount - 1] - _barT[0];
                                    double wDx = _barX[_barCount - 1] - _barX[0];
                                    if (wDt >= 0.008)
                                    {
                                        _barVel = wDx / wDt;
                                        _barHasVel = true;
                                    }
                                }
                            }
                        }
                    }
                    else if (dt > 0.22)
                    {
                        _barCount = 0;
                        PushSample(_barT, _barX, ref _barCount, now, ptrX);
                        _barVel = 0.0;
                        _barHasVel = false;
                    }
                }
                else if (dt > 0.16)
                {
                    _barVel = 0.0;
                    _barHasVel = false;
                }
            }

            double lastMovedT = _barT[_barCount - 1];
            double lastMovedX = _barX[_barCount - 1];
            double intraSec = Math.Min(Math.Max(0.0, now - lastMovedT), 0.0105);
            double leadSec = intraSec + (cfg.BarLeadMs / 1000.0);
            double predX = _barHasVel ? (lastMovedX + _barVel * leadSec) : ptrX;

            dec.Velocity = _barVel;
            dec.PredX = predX;

            bool hasTarget = false;
            double tL = 0, tR = 0, tC = 0;
            if (inp.TargetMode == 0 && inp.WhiteZoneFound)
            {
                hasTarget = true;
                tL = inp.WhiteLeft;
                tR = inp.WhiteRight;
                tC = inp.WhiteCenter;
            }
            else if (inp.GoldZoneFound)
            {
                hasTarget = true;
                tL = inp.GoldLeft;
                tR = inp.GoldRight;
                tC = inp.GoldCenter;
            }

            double targetWidthPct = hasTarget ? ((tR - tL) * 100.0 / inp.TrackWidth) : 0.0;
            double goldWidthPct = inp.GoldZoneFound ? ((inp.GoldRight - inp.GoldLeft) * 100.0 / inp.TrackWidth) : 0.0;

            bool targetValidSize = hasTarget && (targetWidthPct >= cfg.BarMinWhitePct || goldWidthPct >= 5.5);
            if (targetValidSize)
            {
                double jumpPct = Math.Abs(tC - _prevTargetCenter) * 100.0 / inp.TrackWidth;
                if (jumpPct <= 1.8)
                {
                    _stableTargetFrames++;
                }
                else
                {
                    _stableTargetFrames = 1;
                    _prevTargetCenter = tC;
                }
            }
            else
            {
                _stableTargetFrames = 0;
                _prevTargetCenter = -1000.0;
            }

            bool targetReady = targetValidSize && (_stableTargetFrames >= cfg.BarMinStableFrames);

            if (_waitingRearm)
            {
                double sinceClickMs = (now - _lastBarClickTime) * 1000.0;
                if (sinceClickMs >= cfg.BarCooldownMs)
                {
                    bool targetShifted = targetReady && Math.Abs(tC - _lastBarClickTarget) > Math.Max(6.0, (tR - tL) * 0.65);
                    bool dirReversed = _barHasVel && _lastBarClickDir != 0 && Math.Sign(_barVel) != _lastBarClickDir;
                    bool exitedZone = targetReady && (ptrX < tL - 8.0 || ptrX > tR + 8.0);
                    if (targetShifted || dirReversed || exitedZone || sinceClickMs >= cfg.BarCooldownMs * 2.5)
                    {
                        _waitingRearm = false;
                    }
                }
            }

            dec.WaitingRearm = _waitingRearm;

            if (inp.CanFire && !_waitingRearm && targetReady)
            {
                bool shouldFire = false;
                double tHalfW = (tR - tL) * 0.5;
                double maxLandingErr = Math.Max(inp.TrackWidth * 0.0155, tHalfW * 1.15);
                double landingErr = Math.Abs(predX - tC);

                if (_barHasVel && _barVel > 20.0)
                {
                    if (lastMovedX < tC && predX >= tC && landingErr <= maxLandingErr)
                    {
                        shouldFire = true;
                    }
                }
                else if (_barHasVel && _barVel < -20.0)
                {
                    if (lastMovedX > tC && predX <= tC && landingErr <= maxLandingErr)
                    {
                        shouldFire = true;
                    }
                }
                else if (ptrX >= tL && ptrX <= tR)
                {
                    shouldFire = true;
                }

                if (shouldFire)
                {
                    dec.Fire = true;
                    dec.DebugNote = string.Format("st={0};wPct={1:F2};err={2:F2}",
                        _stableTargetFrames, targetWidthPct, (predX - tC) * 100.0 / inp.TrackWidth);
                    _lastBarClickTime = now;
                    _lastBarClickTarget = tC;
                    _lastBarClickDir = _barHasVel ? Math.Sign(_barVel) : 0;
                    _waitingRearm = true;
                }
            }

            return dec;
        }

        public PanDecision StepPan(PanFrameInput inp, HotConfig cfg)
        {
            PanDecision dec = new PanDecision();
            double now = inp.NowSec;

            if (!inp.BarVisible || inp.TrackWidth <= 0)
            {
                _panCount = 0;
                _panHasVel = false;
                _panVel = 0.0;
                _panSideLock = 0;
                _panIdleSince = -1.0;
                _panPeakNegVel = 0.0;
                _panPeakPosVel = 0.0;
                _panPhaseLocked = false;
                _panTurnCount = 0;
                _panLastTurnSide = 0;
                dec.PredX = -1.0;
                return dec;
            }

            int minWaterPx = Math.Max(40, (inp.TrackWidth * inp.TrackWidth) / 1200);
            double waterWidthPct = (inp.WaterRight - inp.WaterLeft) * 100.0 / inp.TrackWidth;
            bool validWater = inp.WaterFound && inp.WaterPixels >= minWaterPx && waterWidthPct >= 6.0;

            if (!validWater)
            {
                _panCount = 0;
                _panHasVel = false;
                _panVel = 0.0;
                _panSideLock = 0;
                _panPeakNegVel = 0.0;
                _panPeakPosVel = 0.0;
                _panPhaseLocked = false;
                _panTurnCount = 0;
                _panLastTurnSide = 0;
                dec.PredX = -1.0;

                bool bothBoxesDim = (inp.LeftZoneR < 118 && inp.RightZoneR < 118);
                if (inp.CanFire && bothBoxesDim)
                {
                    if (_panIdleSince < 0.0) _panIdleSince = now;
                    if ((now - _panIdleSince) >= 0.55 && (now - _lastPanKickTime) >= 0.90 && (now - _lastPanClickTime) >= 0.60)
                    {
                        dec.FireKey = _panKickToggle;
                        dec.DebugNote = "kick_idle";
                        _panKickToggle = -_panKickToggle;
                        _lastPanKickTime = now;
                        _lastPanClickTime = now;
                    }
                }
                else
                {
                    _panIdleSince = -1.0;
                }
                return dec;
            }

            double wx = inp.WaterX;
            double wL = inp.WaterLeft;
            double wR = inp.WaterRight;
            double invW = 100.0 / inp.TrackWidth;
            double waterCenterPct = wx * invW;

            if (_panCount == 0)
            {
                PushSample(_panT, _panX, ref _panCount, now, wx);
                _panVel = 0.0;
                _panHasVel = false;
            }
            else
            {
                double lastX = _panX[_panCount - 1];
                double lastT = _panT[_panCount - 1];
                double dx = wx - lastX;
                double dt = now - lastT;

                if (Math.Abs(dx) >= 0.35)
                {
                    if (dt >= 0.001 && dt <= 0.25)
                    {
                        double vInst = dx / dt;
                        if (Math.Abs(vInst) <= inp.TrackWidth * 4.5)
                        {
                            if (_panHasVel && Math.Sign(vInst) != Math.Sign(_panVel))
                            {
                                int turnSide = (waterCenterPct < 32.0) ? -1 : ((waterCenterPct > 68.0) ? 1 : 0);
                                if (turnSide != 0 && turnSide != _panLastTurnSide)
                                {
                                    double sinceTurn = now - _panLastTurnT;
                                    if (_panTurnCount == 0 || sinceTurn > 0.75)
                                    {
                                        _panLastTurnT = now;
                                        _panTurnCount = 1;
                                        _panPhaseLocked = false;
                                    }
                                    else if (sinceTurn >= 0.28 && sinceTurn <= 0.62)
                                    {
                                        if (!_panPhaseLocked)
                                        {
                                            double blended = 0.82 * _panHalfPeriod + 0.18 * sinceTurn;
                                            _panHalfPeriod = Math.Max(0.30, Math.Min(0.58, blended));
                                            _panLastTurnT = now;
                                            _panTurnCount++;
                                            if (_panTurnCount >= 2) _panPhaseLocked = true;
                                        }
                                        else
                                        {
                                            double expectedT = _panLastTurnT + _panHalfPeriod;
                                            double err = now - expectedT;
                                            if (Math.Abs(err) <= 0.085)
                                            {
                                                _panLastTurnT = expectedT + 0.35 * err;
                                                _panHalfPeriod = Math.Max(0.30, Math.Min(0.58, _panHalfPeriod + 0.10 * err));
                                            }
                                            else
                                            {
                                                _panLastTurnT = now;
                                            }
                                            _panTurnCount++;
                                        }
                                    }
                                    _panLastTurnSide = turnSide;
                                }

                                _panT[0] = lastT;
                                _panX[0] = lastX;
                                _panT[1] = now;
                                _panX[1] = wx;
                                _panCount = 2;
                                _panVel = vInst;
                                _panHasVel = true;
                            }
                            else if (_panHasVel && dt > 0.055)
                            {
                                _panLastStutterTime = now;
                                _panT[0] = now;
                                _panX[0] = wx;
                                _panCount = 1;
                            }
                            else
                            {
                                PushSample(_panT, _panX, ref _panCount, now, wx);
                                if ((now - _panLastStutterTime) > 0.045 || !_panHasVel)
                                {
                                    int win = Math.Max(2, Math.Min(cfg.PanVelWindowFrames, _panCount));
                                    int oldIdx = _panCount - win;
                                    double wDt = _panT[_panCount - 1] - _panT[oldIdx];
                                    double wDx = _panX[_panCount - 1] - _panX[oldIdx];
                                    if (wDt >= 0.014)
                                    {
                                        double maxV = inp.TrackWidth * 3.0;
                                        double v = wDx / wDt;
                                        if (v > maxV) v = maxV;
                                        if (v < -maxV) v = -maxV;
                                        _panVel = v;
                                        _panHasVel = true;
                                    }
                                }
                            }
                        }
                    }
                    else if (dt > 0.25)
                    {
                        _panCount = 0;
                        PushSample(_panT, _panX, ref _panCount, now, wx);
                        _panVel = 0.0;
                        _panHasVel = false;
                        _panPhaseLocked = false;
                    }
                }
                else if (dt > 0.18)
                {
                    _panVel = 0.0;
                    _panHasVel = false;
                }
            }

            double velPctS = _panVel * invW;
            double lastMovedT = _panT[_panCount - 1];

            bool leftBoxLit = (inp.LeftZoneR > inp.RightZoneR + 25);
            bool rightBoxLit = (inp.RightZoneR > inp.LeftZoneR + 25);

            if (!_panHasVel || Math.Abs(velPctS) < 8.0)
            {
                if (inp.CanFire)
                {
                    if (_panIdleSince < 0.0) _panIdleSince = now;
                    if ((now - _panIdleSince) >= 0.55 && (now - _lastPanKickTime) >= 0.90 && (now - _lastPanClickTime) >= 0.55)
                    {
                        dec.FireKey = leftBoxLit ? -1 : (rightBoxLit ? 1 : (waterCenterPct >= 50.0 ? 1 : -1));
                        dec.DebugNote = "kick_stall";
                        _lastPanKickTime = now;
                        _lastPanClickTime = now;
                        _panPhaseLocked = false;
                        return dec;
                    }
                }
            }
            else
            {
                _panIdleSince = -1.0;
            }

            if (velPctS < _panPeakNegVel) _panPeakNegVel = velPctS;
            if (velPctS > _panPeakPosVel) _panPeakPosVel = velPctS;

            if (_panSideLock == -1 && (waterCenterPct > 46.0 || (_panHasVel && velPctS > 45.0 && waterCenterPct > 35.0)))
            {
                _panSideLock = 0;
                _panPeakPosVel = Math.Max(0.0, velPctS);
            }
            else if (_panSideLock == 1 && (waterCenterPct < 54.0 || (_panHasVel && velPctS < -45.0 && waterCenterPct < 65.0)))
            {
                _panSideLock = 0;
                _panPeakNegVel = Math.Min(0.0, velPctS);
            }

            double intraSec = Math.Min(Math.Max(0.0, now - lastMovedT), 0.0105);
            double leadSec = intraSec + (cfg.PanLeadMs / 1000.0);
            double effDisp = _panHasVel ? (_panVel * 0.60 * leadSec) : 0.0;

            double predLeft = wL + effDisp;
            double predRight = wR + effDisp;
            double predDisplay = (_panHasVel && _panVel < 0) ? predLeft : ((_panHasVel && _panVel > 0) ? predRight : wx);

            dec.Velocity = _panVel;
            dec.PredX = predDisplay;
            dec.SideLock = _panSideLock;

            if (inp.CanFire && _panHasVel && ((now - _lastPanClickTime) * 1000.0 >= cfg.PanCooldownMs))
            {
                double edgePct = cfg.PanEdgePct;
                double leftTrigX = inp.TrackWidth * (edgePct / 100.0);
                double rightTrigX = inp.TrackWidth * (1.0 - edgePct / 100.0);

                double wLPct = wL * invW;
                double wRPct = wR * invW;

                double pllTimeToTurn = _panPhaseLocked ? ((_panLastTurnT + _panHalfPeriod) - now) : 9.9;
                double pllFireBeforeTurn = 0.072 + (cfg.PanLeadMs / 1000.0);
                bool pllValidWindow = _panPhaseLocked && pllTimeToTurn > 0.020 && pllTimeToTurn < 0.250;

                if (_panSideLock != -1 && !rightBoxLit && velPctS < -10.0 && wLPct <= 28.0)
                {
                    bool hitByPll = pllValidWindow && (_panLastTurnSide == 1) && (pllTimeToTurn <= pllFireBeforeTurn) && (wLPct <= 24.0);
                    bool hitByLead = !pllValidWindow && (predLeft <= leftTrigX);
                    bool hitByPeak = (_panPeakNegVel <= -75.0 && Math.Abs(velPctS) <= 85.0 && wLPct <= edgePct + 5.0);
                    if (hitByPll || hitByLead || hitByPeak)
                    {
                        dec.FireKey = -1;
                        dec.DebugNote = hitByPll
                            ? string.Format("left_pll({0:F0}ms)", _panHalfPeriod * 1000.0)
                            : (hitByLead ? "left_lead" : "left_peak");
                        _panSideLock = -1;
                        _panPeakNegVel = 0.0;
                        _lastPanClickTime = now;
                    }
                }
                else if (_panSideLock != 1 && !leftBoxLit && velPctS > 10.0 && wRPct >= 72.0)
                {
                    bool hitByPll = pllValidWindow && (_panLastTurnSide == -1) && (pllTimeToTurn <= pllFireBeforeTurn) && (wRPct >= 76.0);
                    bool hitByLead = !pllValidWindow && (predRight >= rightTrigX);
                    bool hitByPeak = (_panPeakPosVel >= 75.0 && Math.Abs(velPctS) <= 85.0 && wRPct >= (100.0 - edgePct - 5.0));
                    if (hitByPll || hitByLead || hitByPeak)
                    {
                        dec.FireKey = 1;
                        dec.DebugNote = hitByPll
                            ? string.Format("right_pll({0:F0}ms)", _panHalfPeriod * 1000.0)
                            : (hitByLead ? "right_lead" : "right_peak");
                        _panSideLock = 1;
                        _panPeakPosVel = 0.0;
                        _lastPanClickTime = now;
                    }
                }
            }

            return dec;
        }

        private static void PushSample(double[] ts, double[] xs, ref int count, double t, double x)
        {
            if (count < BUF_LEN)
            {
                ts[count] = t;
                xs[count] = x;
                count++;
            }
            else
            {
                for (int i = 1; i < BUF_LEN; i++)
                {
                    ts[i - 1] = ts[i];
                    xs[i - 1] = xs[i];
                }
                ts[BUF_LEN - 1] = t;
                xs[BUF_LEN - 1] = x;
            }
        }
    }

    internal sealed class StrategyHotReloader
    {
        private readonly string _strategyPath;
        private readonly string _errorPath;
        private DateTime _lastWriteUtc = DateTime.MinValue;

        public string LastError { get; private set; }

        public StrategyHotReloader(string strategyPath, string errorPath)
        {
            _strategyPath = strategyPath;
            _errorPath = errorPath;
        }

        public bool TryReloadIfChanged(out ITuningStrategy newStrategy)
        {
            newStrategy = null;
            if (!File.Exists(_strategyPath)) return false;

            DateTime writeUtc;
            try { writeUtc = File.GetLastWriteTimeUtc(_strategyPath); }
            catch { return false; }

            if (writeUtc == _lastWriteUtc) return false;
            _lastWriteUtc = writeUtc;

            string code;
            try
            {
                using (FileStream fs = new FileStream(_strategyPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                {
                    code = sr.ReadToEnd();
                }
            }
            catch (Exception ex)
            {
                LastError = "Read Strategy.cs failed: " + ex.Message;
                return false;
            }

            try
            {
                using (CSharpCodeProvider provider = new CSharpCodeProvider())
                {
                    CompilerParameters cp = new CompilerParameters();
                    cp.GenerateExecutable = false;
                    cp.GenerateInMemory = true;
                    cp.CompilerOptions = "/optimize+";
                    cp.ReferencedAssemblies.Add("System.dll");
                    cp.ReferencedAssemblies.Add(Assembly.GetExecutingAssembly().Location);

                    CompilerResults cr = provider.CompileAssemblyFromSource(cp, code);
                    if (cr.Errors.HasErrors)
                    {
                        StringBuilder sb = new StringBuilder();
                        foreach (CompilerError err in cr.Errors)
                        {
                            sb.AppendLine(string.Format("Line {0}: {1}", err.Line, err.ErrorText));
                        }
                        LastError = sb.ToString();
                        try { File.WriteAllText(_errorPath, DateTime.Now + "\r\n" + LastError, Encoding.UTF8); } catch { }
                        return false;
                    }

                    Type[] types = cr.CompiledAssembly.GetTypes();
                    for (int i = 0; i < types.Length; i++)
                    {
                        if (!types[i].IsAbstract && typeof(ITuningStrategy).IsAssignableFrom(types[i]))
                        {
                            newStrategy = (ITuningStrategy)Activator.CreateInstance(types[i]);
                            LastError = null;
                            try { if (File.Exists(_errorPath)) File.Delete(_errorPath); } catch { }
                            return true;
                        }
                    }

                    LastError = "No class implementing ITuningStrategy found in Strategy.cs";
                    try { File.WriteAllText(_errorPath, DateTime.Now + "\r\n" + LastError, Encoding.UTF8); } catch { }
                    return false;
                }
            }
            catch (Exception ex)
            {
                LastError = ex.ToString();
                try { File.WriteAllText(_errorPath, DateTime.Now + "\r\n" + LastError, Encoding.UTF8); } catch { }
                return false;
            }
        }
    }

    internal sealed class TuningLogger : IDisposable
    {
        private readonly object _sync = new object();
        private readonly string _path;
        private StreamWriter _writer;
        private int _pendingLines;

        public string LogPath { get { return _path; } }

        public TuningLogger(string path)
        {
            _path = path;
        }

        public void StartSession(string header)
        {
            lock (_sync)
            {
                CloseLocked();
                try
                {
                    FileStream fs = new FileStream(_path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
                    _writer = new StreamWriter(fs, Encoding.UTF8);
                    _writer.WriteLine("# AutoWorkout Tuning Log - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    _writer.WriteLine("# " + header);
                    _writer.Flush();
                    _pendingLines = 0;
                }
                catch { _writer = null; }
            }
        }

        public void WriteLine(string line)
        {
            lock (_sync)
            {
                if (_writer == null) return;
                try
                {
                    _writer.WriteLine(line);
                    _pendingLines++;
                    if (_pendingLines >= 20)
                    {
                        _writer.Flush();
                        _pendingLines = 0;
                    }
                }
                catch { }
            }
        }

        public void Flush()
        {
            lock (_sync)
            {
                if (_writer != null)
                {
                    try { _writer.Flush(); _pendingLines = 0; } catch { }
                }
            }
        }

        private void CloseLocked()
        {
            if (_writer != null)
            {
                try { _writer.Flush(); _writer.Dispose(); } catch { }
                _writer = null;
                _pendingLines = 0;
            }
        }

        public void Dispose()
        {
            lock (_sync) { CloseLocked(); }
        }
    }

    internal static class BarDetector
    {
        public static bool IsDarkBrownTrack(int r, int g, int b)
        {
            return r >= 25 && r <= 110 &&
                   g >= 18 && g <= 92 &&
                   b >= 6 && b <= 75 &&
                   r > g && g >= b &&
                   (r - b) >= 6 && (r - b) <= 65;
        }

        public static bool IsPanningWaterBlue(int r, int g, int b)
        {
            // Bright cyan-blue water droplet RGB~(115, 178, 212)
            return b >= 135 && g >= 115 && (b - r) >= 35 && b >= g;
        }

        public static bool IsZoneOrPointerInsideTrack(int r, int g, int b)
        {
            return IsZoneOrPointerInsideTrack(r, g, b, false);
        }

        public static bool IsZoneOrPointerInsideTrack(int r, int g, int b, bool allowBlueWater)
        {
            if (allowBlueWater && IsPanningWaterBlue(r, g, b)) return true;
            // Idle gold-panning prompt text ("按A或D开始摇动") inside dark track: neutral off-white/gray
            // Distinct from outer beige panel RGB~(207, 178, 134) where (R-B)~73 and (R-G)~29
            if (allowBlueWater && r >= 95 && g >= 85 && b >= 70 && Math.Abs(r - g) <= 20 && (r - b) <= 46) return true;
            // Dark-to-orange/gold anti-aliased transitions inside track (low blue, dark)
            if (r <= 145 && g <= 115 && b <= 80 && r >= g && g >= b) return true;
            // Saturated orange / gold zone (B is always <= 102, well below beige panel B~138)
            if (r >= 150 && g >= 95 && b <= 102 && (r - b) >= 85) return true;
            // Cream-white core ("白条") or white pointer needle
            if (r >= 225 && g >= 215 && b >= 175 && (r + g + b) >= 625) return true;
            return false;
        }

        public static bool IsBeigePanel(int r, int g, int b)
        {
            return r >= 155 && r <= 235 &&
                   g >= 125 && g <= 210 &&
                   b >= 90 && b <= 175 &&
                   r > g && g > b &&
                   (r - b) >= 35 && (r - b) <= 95;
        }

        public static bool IsPointerWhite(int r, int g, int b)
        {
            return r >= 185 && g >= 175 && b >= 145 && (r + g + b) >= 520;
        }

        public static bool IsWhiteCore(double r, double g, double b)
        {
            return r >= 226.0 && g >= 216.0 && b >= 160.0;
        }

        public static bool IsGoldOrOrange(double r, double g, double b)
        {
            if (r >= 155.0 && g >= 95.0 && (r - b) >= 22.0)
            {
                // Exclude beige panel color (R~210, G~179, B~138) just in case
                if (b <= 122.0 || (r >= 225.0 && g >= 215.0))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Auto-locate the horizontal dark brown workout track inside a captured BGRA image.
        /// Returns a rectangle in image coordinates (or Rectangle.Empty if not found).
        /// </summary>
        public static Rectangle LocateTrack(byte[] bgra, int width, int height, int fullScreenW, int fullScreenH)
        {
            return LocateTrack(bgra, width, height, fullScreenW, fullScreenH, false);
        }

        public static Rectangle LocateTrack(byte[] bgra, int width, int height, int fullScreenW, int fullScreenH, bool allowBlueWater)
        {
            int minTrackW = Math.Max(100, (int)(fullScreenW * 0.14));
            int maxTrackW = (int)(fullScreenW * 0.58);
            int minTrackH = Math.Max(10, (int)(fullScreenH * 0.017));
            int maxTrackH = Math.Max(28, (int)(fullScreenH * 0.085));

            int[] rowLeft = new int[height];
            int[] rowRight = new int[height];
            bool[] rowValid = new bool[height];

            int stride = width * 4;

            for (int y = 0; y < height; y++)
            {
                int rowOff = y * stride;
                int bestL = -1, bestR = -1, bestLen = 0;
                int curL = -1;
                int lastIn = -1;
                int gap = 0;
                int darkCount = 0;
                int curDark = 0;

                for (int x = 0; x < width; x++)
                {
                    int p = rowOff + x * 4;
                    int b = bgra[p];
                    int g = bgra[p + 1];
                    int r = bgra[p + 2];

                    bool isDark = IsDarkBrownTrack(r, g, b);
                    bool isInside = isDark || IsZoneOrPointerInsideTrack(r, g, b, allowBlueWater);
                    if (!isInside && allowBlueWater)
                    {
                        // Also allow dark-blue / olive-grey AA border around water oval inside track
                        if (r <= 140 && g <= 165 && b <= 220 && b >= r - 15 && !(r >= 155 && g >= 125 && b >= 90 && (r - b) >= 35))
                        {
                            if (r <= 125 || (b - r) >= 20) isInside = true;
                        }
                    }

                    if (isInside)
                    {
                        if (curL < 0)
                        {
                            curL = x;
                            curDark = 0;
                        }
                        lastIn = x;
                        gap = 0;
                        if (isDark) curDark++;
                    }
                    else if (curL >= 0)
                    {
                        gap++;
                        if (gap > 3)
                        {
                            int len = lastIn - curL + 1;
                            if (len >= minTrackW && len <= maxTrackW && curDark >= (int)(len * 0.30) && len > bestLen)
                            {
                                bestL = curL;
                                bestR = lastIn;
                                bestLen = len;
                                darkCount = curDark;
                            }
                            curL = -1;
                            gap = 0;
                        }
                    }
                }
                if (curL >= 0)
                {
                    int len = lastIn - curL + 1;
                    if (len >= minTrackW && len <= maxTrackW && curDark >= (int)(len * 0.30) && len > bestLen)
                    {
                        bestL = curL;
                        bestR = lastIn;
                        bestLen = len;
                        darkCount = curDark;
                    }
                }

                if (bestLen >= minTrackW && darkCount >= (int)(bestLen * 0.30))
                {
                    rowValid[y] = true;
                    rowLeft[y] = bestL;
                    rowRight[y] = bestR;
                }
            }

            // Group consecutive valid rows with consistent left/right boundaries
            // Allow bridging vertical AA/text/pendulum-bob rows when top & bottom edges match the exact same track X bounds
            Rectangle bestRect = Rectangle.Empty;
            double bestScore = -1.0;
            int maxVGap = allowBlueWater
                ? Math.Max(6, (int)(fullScreenH * 0.024))
                : Math.Max(2, (int)(fullScreenH * 0.005));

            int yStart = -1;
            int lastMatchY = -1;
            int refLeft = 0, refRight = 0;
            int vGap = 0;

            for (int y = 0; y <= height; y++)
            {
                bool match = false;
                if (y < height && rowValid[y])
                {
                    if (yStart < 0)
                    {
                        yStart = y;
                        lastMatchY = y;
                        refLeft = rowLeft[y];
                        refRight = rowRight[y];
                        vGap = 0;
                        match = true;
                    }
                    else if (Math.Abs(rowLeft[y] - refLeft) <= 12 &&
                             Math.Abs(rowRight[y] - refRight) <= 12)
                    {
                        lastMatchY = y;
                        vGap = 0;
                        match = true;
                    }
                }

                bool flush = false;
                if (!match && yStart >= 0)
                {
                    vGap++;
                    if (y == height || vGap > maxVGap)
                    {
                        flush = true;
                    }
                }

                if (flush)
                {
                    int yEnd = lastMatchY;
                    int h = yEnd - yStart + 1;
                    if (h >= minTrackH && h <= maxTrackH)
                    {
                        int l = refLeft;
                        int r = refRight;
                        int w = r - l + 1;
                        double aspect = (double)w / h;

                        if (aspect >= 5.5 && aspect <= 28.0)
                        {
                            // Check beige border above and below to confirm UI panel
                            int beigeHits = 0;
                            int beigeTotal = 0;
                            int stepX = Math.Max(2, w / 25);
                            int aboveY = Math.Max(0, yStart - Math.Max(3, h / 4));
                            int belowY = Math.Min(height - 1, yEnd + Math.Max(3, h / 4));

                            for (int sx = l; sx <= r; sx += stepX)
                            {
                                int pa = aboveY * stride + sx * 4;
                                if (IsBeigePanel(bgra[pa + 2], bgra[pa + 1], bgra[pa])) beigeHits++;
                                beigeTotal++;

                                int pb = belowY * stride + sx * 4;
                                if (IsBeigePanel(bgra[pb + 2], bgra[pb + 1], bgra[pb])) beigeHits++;
                                beigeTotal++;
                            }

                            double beigeRatio = beigeTotal > 0 ? (double)beigeHits / beigeTotal : 0.0;
                            double centerDist = Math.Abs(((l + r) * 0.5) - (width * 0.5)) / Math.Max(1.0, width * 0.5);
                            double blueBoost = 1.0;
                            if (allowBlueWater)
                            {
                                int midY = (yStart + yEnd) / 2;
                                int blueCount = 0;
                                for (int sx = l; sx <= r; sx += 2)
                                {
                                    int pm = midY * stride + sx * 4;
                                    if (IsPanningWaterBlue(bgra[pm + 2], bgra[pm + 1], bgra[pm])) blueCount++;
                                }
                                if (blueCount >= 3) blueBoost = 2.0;
                            }
                            double score = w * blueBoost * (0.4 + beigeRatio * 1.6) * (1.15 - 0.35 * centerDist);

                            if (beigeRatio >= 0.30 && score > bestScore)
                            {
                                bestScore = score;
                                bestRect = new Rectangle(l, yStart, w, h);
                            }
                        }
                    }

                    // Rewind to y - vGap + 1 if needed so we don't miss a new segment starting during the gap
                    int nextY = y - vGap;
                    yStart = -1;
                    lastMatchY = -1;
                    vGap = 0;
                    if (nextY < y && nextY >= 0 && y < height)
                    {
                        y = nextY;
                    }
                }
            }

            return bestRect;
        }

        /// <summary>
        /// Analyze a captured image strip containing the track (at offset padX, padY with size trackW x trackH).
        /// </summary>
        public static FrameDetection AnalyzeTrack(byte[] bgra, int imgW, int imgH, int padX, int padY, int trackW, int trackH)
        {
            FrameDetection res = new FrameDetection();
            if (bgra == null || trackW < 30 || trackH < 6) return res;

            int stride = imgW * 4;

            // 1. Margin rows for pointer detection (top 5..10% and bottom 90..95% of track)
            int topY0 = padY + Math.Max(1, (int)(trackH * 0.04));
            int topY1 = padY + Math.Max(1, Math.Min(trackH / 5, (int)(trackH * 0.11)));
            int botY0 = padY + trackH - 1 - Math.Max(1, Math.Min(trackH / 5, (int)(trackH * 0.11)));
            int botY1 = padY + trackH - 1 - Math.Max(0, (int)(trackH * 0.03));

            // Ensure top and bottom margins stay inside image bounds
            topY0 = Clamp(topY0, 0, imgH - 1);
            topY1 = Clamp(topY1, topY0, imgH - 1);
            botY1 = Clamp(botY1, 0, imgH - 1);
            botY0 = Clamp(botY0, 0, botY1);

            double[] ptrScore = new double[trackW];
            int darkPixels = 0;
            int marginTotal = 0;

            for (int x = 0; x < trackW; x++)
            {
                int ix = padX + x;
                int whiteHits = 0;
                int brightSum = 0;
                int samples = 0;

                for (int y = topY0; y <= topY1; y++)
                {
                    int p = y * stride + ix * 4;
                    int b = bgra[p], g = bgra[p + 1], r = bgra[p + 2];
                    if (IsDarkBrownTrack(r, g, b)) darkPixels++;
                    if (IsPointerWhite(r, g, b))
                    {
                        whiteHits++;
                        brightSum += (r + g + b);
                    }
                    samples++;
                    marginTotal++;
                }

                for (int y = botY0; y <= botY1; y++)
                {
                    int p = y * stride + ix * 4;
                    int b = bgra[p], g = bgra[p + 1], r = bgra[p + 2];
                    if (IsDarkBrownTrack(r, g, b)) darkPixels++;
                    if (IsPointerWhite(r, g, b))
                    {
                        whiteHits++;
                        brightSum += (r + g + b);
                    }
                    samples++;
                    marginTotal++;
                }

                // Require pointer white on at least half of margin samples
                if (samples > 0 && whiteHits >= Math.Max(2, samples / 2))
                {
                    ptrScore[x] = (double)brightSum / samples;
                }
            }

            res.DarkRatio = marginTotal > 0 ? (double)darkPixels / marginTotal : 0.0;
            res.BarVisible = res.DarkRatio >= 0.25;
            if (!res.BarVisible) return res;

            // Find strongest contiguous pointer needle cluster
            int maxNeedleW = Math.Max(6, (int)(trackW * 0.045));
            double bestClusterScore = 0.0;
            int bestCL = -1, bestCR = -1;
            int cL = -1;
            double cScore = 0.0;

            for (int x = 0; x <= trackW; x++)
            {
                if (x < trackW && ptrScore[x] > 0)
                {
                    if (cL < 0)
                    {
                        cL = x;
                        cScore = 0.0;
                    }
                    cScore += ptrScore[x];
                }
                else if (cL >= 0)
                {
                    int cR = x - 1;
                    int cW = cR - cL + 1;
                    if (cW <= maxNeedleW && cScore > bestClusterScore)
                    {
                        bestClusterScore = cScore;
                        bestCL = cL;
                        bestCR = cR;
                    }
                    cL = -1;
                }
            }

            if (bestCL >= 0)
            {
                double wSum = 0.0, xwSum = 0.0;
                for (int x = bestCL; x <= bestCR; x++)
                {
                    wSum += ptrScore[x];
                    xwSum += x * ptrScore[x];
                }
                res.PointerFound = true;
                res.PointerX = xwSum / wSum;
                res.PointerHalfW = Math.Max(1.5, (bestCR - bestCL + 1) * 0.5);
            }

            // 2. Middle band rows for WhiteCore ("白条") and GoldZone ("金色区")
            int midY0 = padY + (int)(trackH * 0.30);
            int midY1 = padY + (int)(trackH * 0.70);
            midY0 = Clamp(midY0, 0, imgH - 1);
            midY1 = Clamp(midY1, midY0, imgH - 1);
            int midRows = midY1 - midY0 + 1;

            bool[] isWhiteCol = new bool[trackW];
            bool[] isGoldCol = new bool[trackW];

            for (int x = 0; x < trackW; x++)
            {
                int ix = padX + x;
                double sumR = 0, sumG = 0, sumB = 0;
                for (int y = midY0; y <= midY1; y++)
                {
                    int p = y * stride + ix * 4;
                    sumB += bgra[p];
                    sumG += bgra[p + 1];
                    sumR += bgra[p + 2];
                }
                double avgR = sumR / midRows;
                double avgG = sumG / midRows;
                double avgB = sumB / midRows;

                if (IsWhiteCore(avgR, avgG, avgB))
                {
                    isWhiteCol[x] = true;
                    isGoldCol[x] = true;
                }
                else if (IsGoldOrOrange(avgR, avgG, avgB))
                {
                    isGoldCol[x] = true;
                }
            }

            // Mask out the moving pointer needle when it sits outside the gold/white zone
            // so the needle itself is NEVER mistaken for the white zone ("白条")!
            if (res.PointerFound)
            {
                int maskPad = (int)Math.Ceiling(res.PointerHalfW) + 2;
                int pCenter = (int)Math.Round(res.PointerX);
                int mL = Clamp(pCenter - maskPad, 0, trackW - 1);
                int mR = Clamp(pCenter + maskPad, 0, trackW - 1);

                bool leftGold = (mL - 1 >= 0 && isGoldCol[mL - 1]) || (mL - 2 >= 0 && isGoldCol[mL - 2]);
                bool rightGold = (mR + 1 < trackW && isGoldCol[mR + 1]) || (mR + 2 < trackW && isGoldCol[mR + 2]);
                bool leftWhite = (mL - 1 >= 0 && isWhiteCol[mL - 1]) || (mL - 2 >= 0 && isWhiteCol[mL - 2]);
                bool rightWhite = (mR + 1 < trackW && isWhiteCol[mR + 1]) || (mR + 2 < trackW && isWhiteCol[mR + 2]);

                // If neither neighbor is gold, pointer is sitting on dark track -> erase pointer columns
                if (!leftGold && !rightGold)
                {
                    for (int x = mL; x <= mR; x++)
                    {
                        isWhiteCol[x] = false;
                        isGoldCol[x] = false;
                    }
                }
                else if (!leftWhite && !rightWhite)
                {
                    // Pointer is over orange/gold shoulder, not over white core -> erase white flag at pointer
                    for (int x = mL; x <= mR; x++)
                    {
                        isWhiteCol[x] = false;
                    }
                }
            }

            // Find widest GoldZone run (allowing 2px gap for anti-aliasing)
            int gL, gR;
            if (FindLongestRun(isGoldCol, trackW, 2, Math.Max(6, (int)(trackW * 0.03)), out gL, out gR))
            {
                res.GoldZoneFound = true;
                res.GoldLeft = gL;
                res.GoldRight = gR;
                res.GoldCenter = (gL + gR) * 0.5;
            }

            // Find widest WhiteCore ("白条") run inside (or matching) GoldZone
            int wL, wR;
            int searchStart = res.GoldZoneFound ? gL : 0;
            int searchEnd = res.GoldZoneFound ? gR : trackW - 1;
            if (FindLongestRunInRange(isWhiteCol, searchStart, searchEnd, 2, 3, out wL, out wR))
            {
                res.WhiteZoneFound = true;
                res.WhiteLeft = wL;
                res.WhiteRight = wR;
                res.WhiteCenter = (wL + wR) * 0.5;
            }
            else if (res.GoldZoneFound)
            {
                // Fallback: if white core became ultra-thin or fully covered by needle, use symmetric gold center
                double halfEst = Math.Max(3.0, (res.GoldRight - res.GoldLeft) * 0.14);
                res.WhiteZoneFound = true;
                res.WhiteCenter = res.GoldCenter;
                res.WhiteLeft = res.GoldCenter - halfEst;
                res.WhiteRight = res.GoldCenter + halfEst;
            }

            return res;
        }

        /// <summary>
        /// Analyze the Gold Panning ("淘金盘") track to find the moving cyan-blue water oval.
        /// </summary>
        public static PanningDetection AnalyzePanningTrack(byte[] bgra, int imgW, int imgH, int padX, int padY, int trackW, int trackH)
        {
            PanningDetection res = new PanningDetection();
            if (bgra == null || trackW < 30 || trackH < 6) return res;

            int stride = imgW * 4;
            int y0 = Clamp(padY + Math.Max(1, (int)(trackH * 0.12)), 0, imgH - 1);
            int y1 = Clamp(padY + trackH - 1 - Math.Max(1, (int)(trackH * 0.12)), y0, imgH - 1);

            int darkCount = 0;
            int totalSamples = 0;
            double[] blueColWeight = new double[trackW];
            int totalBluePx = 0;

            for (int x = 0; x < trackW; x++)
            {
                int ix = padX + x;
                double colW = 0.0;
                for (int y = y0; y <= y1; y++)
                {
                    int p = y * stride + ix * 4;
                    int b = bgra[p], g = bgra[p + 1], r = bgra[p + 2];
                    totalSamples++;
                    if (IsDarkBrownTrack(r, g, b)) darkCount++;
                    if (IsPanningWaterBlue(r, g, b))
                    {
                        colW += (b - r);
                        totalBluePx++;
                    }
                }
                blueColWeight[x] = colW;
            }

            res.DarkRatio = totalSamples > 0 ? (double)darkCount / totalSamples : 0.0;
            res.WaterPixels = totalBluePx;
            res.BarVisible = (res.DarkRatio >= 0.22) || (totalBluePx >= 12 && res.DarkRatio >= 0.12);
            if (!res.BarVisible) return res;

            // Find strongest contiguous blue water cluster
            double bestScore = 0.0;
            int bestL = -1, bestR = -1;
            int curL = -1, lastB = -1, gap = 0;
            double curScore = 0.0;

            for (int x = 0; x <= trackW; x++)
            {
                if (x < trackW && blueColWeight[x] > 0)
                {
                    if (curL < 0)
                    {
                        curL = x;
                        curScore = 0.0;
                    }
                    lastB = x;
                    gap = 0;
                    curScore += blueColWeight[x];
                }
                else if (curL >= 0)
                {
                    gap++;
                    if (x == trackW || gap > 2)
                    {
                        int cW = lastB - curL + 1;
                        if (cW >= 3 && curScore > bestScore)
                        {
                            bestScore = curScore;
                            bestL = curL;
                            bestR = lastB;
                        }
                        curL = -1;
                        gap = 0;
                    }
                }
            }

            if (bestL >= 0)
            {
                double wSum = 0.0, xwSum = 0.0;
                for (int x = bestL; x <= bestR; x++)
                {
                    if (blueColWeight[x] > 0)
                    {
                        wSum += blueColWeight[x];
                        xwSum += x * blueColWeight[x];
                    }
                }
                res.WaterFound = true;
                res.WaterLeft = bestL;
                res.WaterRight = bestR;
                res.WaterX = (wSum > 0) ? (xwSum / wSum) : ((bestL + bestR) * 0.5);
            }

            // Sample left & right target square brightness (exclude blue water pixels so water doesn't skew it)
            int midRow = Clamp(padY + trackH / 2, 0, imgH - 1);
            res.LeftZoneR = SampleZoneAvgR(bgra, stride, padX, trackW, midRow, 0.03, 0.11);
            res.RightZoneR = SampleZoneAvgR(bgra, stride, padX, trackW, midRow, 0.89, 0.97);

            return res;
        }

        private static int SampleZoneAvgR(byte[] bgra, int stride, int padX, int trackW, int y, double f0, double f1)
        {
            int x0 = Clamp((int)(trackW * f0), 0, trackW - 1);
            int x1 = Clamp((int)(trackW * f1), x0, trackW - 1);
            int sumR = 0, cnt = 0;
            for (int x = x0; x <= x1; x++)
            {
                int p = y * stride + (padX + x) * 4;
                int b = bgra[p], g = bgra[p + 1], r = bgra[p + 2];
                if (!IsPanningWaterBlue(r, g, b))
                {
                    sumR += r;
                    cnt++;
                }
            }
            return cnt > 0 ? (sumR / cnt) : 0;
        }

        private static bool FindLongestRun(bool[] flags, int len, int maxGap, int minRunLen, out int bestL, out int bestR)
        {
            return FindLongestRunInRange(flags, 0, len - 1, maxGap, minRunLen, out bestL, out bestR);
        }

        private static bool FindLongestRunInRange(bool[] flags, int start, int end, int maxGap, int minRunLen, out int bestL, out int bestR)
        {
            bestL = -1;
            bestR = -1;
            int bestLen = 0;

            int curL = -1;
            int lastTrue = -1;
            int gap = 0;

            for (int x = start; x <= end; x++)
            {
                if (flags[x])
                {
                    if (curL < 0) curL = x;
                    lastTrue = x;
                    gap = 0;
                }
                else if (curL >= 0)
                {
                    gap++;
                    if (gap > maxGap)
                    {
                        int runLen = lastTrue - curL + 1;
                        if (runLen >= minRunLen && runLen > bestLen)
                        {
                            bestLen = runLen;
                            bestL = curL;
                            bestR = lastTrue;
                        }
                        curL = -1;
                        gap = 0;
                    }
                }
            }

            if (curL >= 0)
            {
                int runLen = lastTrue - curL + 1;
                if (runLen >= minRunLen && runLen > bestLen)
                {
                    bestLen = runLen;
                    bestL = curL;
                    bestR = lastTrue;
                }
            }

            return bestL >= 0;
        }

        private static int Clamp(int v, int lo, int hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }
    }

    internal enum TriggerKeyMode
    {
        LeftMouse = 0,
        SpaceKey = 1,
        KeyE = 2,
        KeyF = 3
    }

    internal enum TargetZoneMode
    {
        WhiteCore = 0,
        FullGoldZone = 1
    }

    internal enum AppMode
    {
        StrengthBar = 0,
        TreadmillTap = 1,
        MouseScrub = 2,
        GoldPanning = 3
    }

    internal enum TapPatternMode
    {
        TapW = 0,
        AlternateWS = 1,
        TapE = 2,
        HoldE = 3,
        TapLeftMouse = 4,
        TapSpace = 5,
        TapF = 6
    }

    internal sealed class RegionSelectorForm : Form
    {
        private Point _start;
        private Rectangle _selection;
        private bool _dragging;

        public Rectangle SelectedRect { get { return _selection; } }

        public RegionSelectorForm()
        {
            int vx = NativeMethods.GetSystemMetrics(NativeMethods.SM_XVIRTUALSCREEN);
            int vy = NativeMethods.GetSystemMetrics(NativeMethods.SM_YVIRTUALSCREEN);
            int vw = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXVIRTUALSCREEN);
            int vh = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYVIRTUALSCREEN);

            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.Location = new Point(vx, vy);
            this.Size = new Size(vw, vh);
            this.TopMost = true;
            this.DoubleBuffered = true;
            this.BackColor = Color.Black;
            this.Opacity = 0.30;
            this.Cursor = Cursors.Cross;
            this.KeyPreview = true;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            }
            base.OnKeyDown(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                _start = this.PointToScreen(e.Location);
                _selection = new Rectangle(_start.X, _start.Y, 0, 0);
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_dragging)
            {
                Point cur = this.PointToScreen(e.Location);
                int x = Math.Min(_start.X, cur.X);
                int y = Math.Min(_start.Y, cur.Y);
                int w = Math.Abs(cur.X - _start.X);
                int h = Math.Abs(cur.Y - _start.Y);
                _selection = new Rectangle(x, y, w, h);
                this.Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_dragging && e.Button == MouseButtons.Left)
            {
                _dragging = false;
                if (_selection.Width >= 40 && _selection.Height >= 8)
                {
                    this.DialogResult = DialogResult.OK;
                }
                else
                {
                    this.DialogResult = DialogResult.Cancel;
                }
                this.Close();
            }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using (Font f = new Font("Microsoft YaHei UI", 16f, FontStyle.Bold))
            using (Brush b = new SolidBrush(Color.Yellow))
            {
                e.Graphics.DrawString("请拖动鼠标精准框选【深棕色锻炼进度条】区域（按 ESC 取消）", f, b, 40, 40);
            }

            if (_selection.Width > 0 && _selection.Height > 0)
            {
                Rectangle local = new Rectangle(
                    _selection.X - this.Left,
                    _selection.Y - this.Top,
                    _selection.Width,
                    _selection.Height);

                using (Pen p = new Pen(Color.Lime, 2f))
                using (Brush fill = new SolidBrush(Color.FromArgb(60, 0, 255, 128)))
                {
                    e.Graphics.FillRectangle(fill, local);
                    e.Graphics.DrawRectangle(p, local);
                }
            }
            base.OnPaint(e);
        }
    }

    internal sealed class MainForm : Form
    {
        // Settings (volatile/thread-safe)
        private volatile int _appMode = (int)AppMode.StrengthBar;
        private volatile bool _running = false;
        private volatile bool _exiting = false;
        private volatile int _leadTimeMs = 33;
        private volatile int _cooldownMs = 220;
        private volatile int _holdMs = 25;
        private volatile int _triggerKeyMode = (int)TriggerKeyMode.LeftMouse;
        private volatile int _targetZoneMode = (int)TargetZoneMode.WhiteCore;
        private volatile bool _requestRelocate = true;
        private volatile bool _manualTrackMode = false;

        // Treadmill rapid-tap settings
        private volatile int _tapPatternMode = (int)TapPatternMode.TapW;
        private volatile int _tapIntervalMs = 45;
        private volatile int _tapHoldMs = 18;
        private volatile bool _tapJitter = false;

        // Mouse scrub (polishing) settings
        private volatile int _scrubHalfMs = 45;
        private volatile int _scrubAmpPx = 220;
        private volatile bool _scrubHoldLeft = false;

        // Gold panning (A/D) settings
        private volatile int _panLeadMs = 30;
        private volatile int _panEdgePct = 7;
        private volatile int _panCooldownMs = 200;
        private volatile bool _requestPanRelocate = true;
        private volatile bool _manualPanTrackMode = false;

        private readonly object _lockObj = new object();
        private Rectangle _trackRect = Rectangle.Empty;
        private Rectangle _panTrackRect = Rectangle.Empty;

        // Shared telemetry for UI preview
        private Bitmap _previewBitmap;
        private FrameDetection _lastDetection;
        private PanningDetection _lastPanDetection;
        private double _lastPredX = -1;
        private double _lastVelocity = 0;
        private double _lastFps = 0;
        private int _hitCount = 0;
        private int _tapCount = 0;
        private int _scrubCount = 0;
        private int _panHitCount = 0;
        private double _tapRate = 0.0;
        private double _scrubRate = 0.0;
        private string _lastTapKeyLabel = "W";
        private string _lastPanKeyLabel = "-";
        private string _statusText = "已暂停 - 按 F6 开始自动锻炼";
        private Color _statusColor = Color.FromArgb(255, 210, 90);
        private DateTime _lastHitFlash = DateTime.MinValue;

        // Rolling 100-shot hit rate tracker (Strength Bar)
        private readonly bool[] _recent100 = new bool[100];
        private int _recent100Count = 0;
        private int _recent100Head = 0;
        private int _recent100Hits = 0;
        private int _curStreak = 0;
        private int _bestStreak = 0;

        // Hotkey edge detection
        private bool _prevF5, _prevF6, _prevF7, _prevF8, _prevF9, _prevF10, _prevBracketL, _prevBracketR;

        // Mode switch & shared UI controls
        private Button _btnModeBar;
        private Button _btnModeTreadmill;
        private Button _btnModeScrub;
        private Button _btnModePanning;
        private Panel _panelBar;
        private Panel _panelTreadmill;
        private Panel _panelScrub;
        private Panel _panelPanning;
        private Label _lblStatus;
        private CheckBox _chkTopMost;
        private Label _lblHotkeys;

        // Mode 1 (Strength Bar) controls
        private PictureBox _picPreview;
        private Label _lblTelemetry;
        private Label _lblHitRate;
        private Button _btnToggleBar;
        private NumericUpDown _numLead;
        private TrackBar _trkLead;
        private NumericUpDown _numCooldown;
        private ComboBox _cmbKey;
        private ComboBox _cmbTarget;

        // Mode 2 (Treadmill Rapid Tap) controls
        private Panel _pnlTapBanner;
        private Label _lblTapBanner;
        private Label _lblTapStats;
        private ComboBox _cmbTapPattern;
        private NumericUpDown _numTapInterval;
        private TrackBar _trkTapInterval;
        private NumericUpDown _numTapHold;
        private CheckBox _chkTapJitter;
        private Button _btnToggleTreadmill;

        // Mode 3 (Mouse Scrub / Polishing) controls
        private Panel _pnlScrubBanner;
        private Label _lblScrubBanner;
        private Label _lblScrubStats;
        private NumericUpDown _numScrubHalfMs;
        private TrackBar _trkScrubHalfMs;
        private NumericUpDown _numScrubAmp;
        private TrackBar _trkScrubAmp;
        private CheckBox _chkScrubHoldLeft;
        private Button _btnToggleScrub;

        // Mode 4 (Gold Panning A/D) controls
        private PictureBox _picPanPreview;
        private Label _lblPanTelemetry;
        private NumericUpDown _numPanLead;
        private TrackBar _trkPanLead;
        private NumericUpDown _numPanEdge;
        private TrackBar _trkPanEdge;
        private NumericUpDown _numPanCooldown;
        private Button _btnTogglePanning;

        private System.Windows.Forms.Timer _uiTimer;
        private Thread _workerThread;
        private TuningLogger _logger;

        // Hot-reload config & dynamic strategy
        private readonly HotConfig _hotConfig = new HotConfig();
        private string _configPath;
        private DateTime _lastConfigWriteUtc = DateTime.MinValue;
        private DateTime _lastHotPollUtc = DateTime.MinValue;
        private bool _syncingFromConfig = false;
        private StrategyHotReloader _strategyReloader;
        private volatile ITuningStrategy _activeStrategy = new BuiltinFallbackStrategy();

        public MainForm()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _configPath = Path.Combine(baseDir, "config.ini");
            _logger = new TuningLogger(Path.Combine(baseDir, "tuning.log"));
            _strategyReloader = new StrategyHotReloader(
                Path.Combine(baseDir, "Strategy.cs"),
                Path.Combine(baseDir, "strategy_error.log"));

            InitializeUi();
            PollHotReload(true);
            NativeMethods.timeBeginPeriod(1);

            _workerThread = new Thread(WorkerLoop);
            _workerThread.IsBackground = true;
            _workerThread.Priority = ThreadPriority.AboveNormal;
            _workerThread.Start();

            _uiTimer = new System.Windows.Forms.Timer();
            _uiTimer.Interval = 33; // ~30 FPS UI refresh
            _uiTimer.Tick += OnUiTick;
            _uiTimer.Start();
        }

        private void InitializeUi()
        {
            this.Text = "自动锻炼助手 v2026.12.21 (力量 + 跑步 + 擦洗 + 淘金)";
            this.ClientSize = new Size(444, 464);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.Manual;
            this.Location = new Point(24, 24);
            this.BackColor = Color.FromArgb(28, 30, 36);
            this.ForeColor = Color.FromArgb(235, 238, 245);
            this.Font = new Font("Microsoft YaHei UI", 9f);
            this.TopMost = true;

            // Top mode tabs (4 modes: 力量 -> 跑步 -> 擦洗 -> 淘金)
            _btnModeBar = new Button();
            _btnModeBar.Location = new Point(14, 10);
            _btnModeBar.Size = new Size(101, 32);
            _btnModeBar.Text = "力量·白条";
            _btnModeBar.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
            _btnModeBar.FlatStyle = FlatStyle.Flat;
            _btnModeBar.Click += delegate { SwitchMode(AppMode.StrengthBar); };
            this.Controls.Add(_btnModeBar);

            _btnModeTreadmill = new Button();
            _btnModeTreadmill.Location = new Point(119, 10);
            _btnModeTreadmill.Size = new Size(101, 32);
            _btnModeTreadmill.Text = "跑步·连按";
            _btnModeTreadmill.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
            _btnModeTreadmill.FlatStyle = FlatStyle.Flat;
            _btnModeTreadmill.Click += delegate { SwitchMode(AppMode.TreadmillTap); };
            this.Controls.Add(_btnModeTreadmill);

            _btnModeScrub = new Button();
            _btnModeScrub.Location = new Point(224, 10);
            _btnModeScrub.Size = new Size(101, 32);
            _btnModeScrub.Text = "擦洗·抛光";
            _btnModeScrub.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
            _btnModeScrub.FlatStyle = FlatStyle.Flat;
            _btnModeScrub.Click += delegate { SwitchMode(AppMode.MouseScrub); };
            this.Controls.Add(_btnModeScrub);

            _btnModePanning = new Button();
            _btnModePanning.Location = new Point(329, 10);
            _btnModePanning.Size = new Size(101, 32);
            _btnModePanning.Text = "淘金·A/D";
            _btnModePanning.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
            _btnModePanning.FlatStyle = FlatStyle.Flat;
            _btnModePanning.Click += delegate { SwitchMode(AppMode.GoldPanning); };
            this.Controls.Add(_btnModePanning);

            // Shared status bar
            _lblStatus = new Label();
            _lblStatus.Location = new Point(14, 50);
            _lblStatus.Size = new Size(416, 24);
            _lblStatus.Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
            _lblStatus.ForeColor = _statusColor;
            _lblStatus.Text = _statusText;
            this.Controls.Add(_lblStatus);

            // ================== Mode 1 Panel: Strength Bar ==================
            _panelBar = new Panel();
            _panelBar.Location = new Point(0, 76);
            _panelBar.Size = new Size(444, 328);
            _panelBar.BackColor = Color.Transparent;
            this.Controls.Add(_panelBar);

            _picPreview = new PictureBox();
            _picPreview.Location = new Point(14, 2);
            _picPreview.Size = new Size(416, 64);
            _picPreview.BackColor = Color.FromArgb(18, 19, 23);
            _picPreview.BorderStyle = BorderStyle.FixedSingle;
            _picPreview.Paint += OnPreviewPaint;
            _panelBar.Controls.Add(_picPreview);

            _lblHitRate = new Label();
            _lblHitRate.Location = new Point(14, 70);
            _lblHitRate.Size = new Size(416, 22);
            _lblHitRate.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
            _lblHitRate.ForeColor = Color.FromArgb(100, 235, 160);
            _lblHitRate.Text = "近100次命中率: --.-% (0/0)  |  当前连击: 0  |  最高连击: 0";
            _panelBar.Controls.Add(_lblHitRate);

            _lblTelemetry = new Label();
            _lblTelemetry.Location = new Point(14, 94);
            _lblTelemetry.Size = new Size(416, 36);
            _lblTelemetry.ForeColor = Color.FromArgb(180, 190, 210);
            _lblTelemetry.Text = "FPS: 0 | 速度: 0 px/s | 触发: 0\n图例: 红线=当前指针  紫线=提前预测点  青框=白条核心  黄线=金色区";
            _panelBar.Controls.Add(_lblTelemetry);

            Label lblLead = new Label();
            lblLead.Location = new Point(14, 140);
            lblLead.Size = new Size(120, 22);
            lblLead.Text = "提前量 (ms):";
            _panelBar.Controls.Add(lblLead);

            _numLead = new NumericUpDown();
            _numLead.Location = new Point(136, 137);
            _numLead.Size = new Size(72, 24);
            _numLead.Minimum = -50;
            _numLead.Maximum = 200;
            _numLead.Increment = 5;
            _numLead.Value = _leadTimeMs;
            _numLead.BackColor = Color.FromArgb(42, 46, 56);
            _numLead.ForeColor = Color.White;
            _numLead.ValueChanged += delegate
            {
                _leadTimeMs = (int)_numLead.Value;
                _hotConfig.BarLeadMs = _leadTimeMs;
                if (_trkLead.Value != _leadTimeMs) _trkLead.Value = _leadTimeMs;
            };
            _panelBar.Controls.Add(_numLead);

            _trkLead = new TrackBar();
            _trkLead.Location = new Point(214, 134);
            _trkLead.Size = new Size(216, 30);
            _trkLead.Minimum = -50;
            _trkLead.Maximum = 200;
            _trkLead.TickFrequency = 25;
            _trkLead.Value = _leadTimeMs;
            _trkLead.Scroll += delegate
            {
                _leadTimeMs = _trkLead.Value;
                _hotConfig.BarLeadMs = _leadTimeMs;
                if ((int)_numLead.Value != _leadTimeMs) _numLead.Value = _leadTimeMs;
            };
            _panelBar.Controls.Add(_trkLead);

            Label lblCd = new Label();
            lblCd.Location = new Point(14, 176);
            lblCd.Size = new Size(120, 22);
            lblCd.Text = "点击冷却 (ms):";
            _panelBar.Controls.Add(lblCd);

            _numCooldown = new NumericUpDown();
            _numCooldown.Location = new Point(136, 173);
            _numCooldown.Size = new Size(72, 24);
            _numCooldown.Minimum = 80;
            _numCooldown.Maximum = 1000;
            _numCooldown.Increment = 20;
            _numCooldown.Value = _cooldownMs;
            _numCooldown.BackColor = Color.FromArgb(42, 46, 56);
            _numCooldown.ForeColor = Color.White;
            _numCooldown.ValueChanged += delegate
            {
                _cooldownMs = (int)_numCooldown.Value;
                _hotConfig.BarCooldownMs = _cooldownMs;
            };
            _panelBar.Controls.Add(_numCooldown);

            Label lblCdHint = new Label();
            lblCdHint.Location = new Point(218, 176);
            lblCdHint.Size = new Size(212, 22);
            lblCdHint.ForeColor = Color.FromArgb(145, 155, 175);
            lblCdHint.Text = "防止同一次经过重复连点";
            _panelBar.Controls.Add(lblCdHint);

            Label lblKey = new Label();
            lblKey.Location = new Point(14, 210);
            lblKey.Size = new Size(120, 22);
            lblKey.Text = "触发按键:";
            _panelBar.Controls.Add(lblKey);

            _cmbKey = new ComboBox();
            _cmbKey.Location = new Point(136, 207);
            _cmbKey.Size = new Size(142, 24);
            _cmbKey.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbKey.BackColor = Color.FromArgb(42, 46, 56);
            _cmbKey.ForeColor = Color.White;
            _cmbKey.Items.AddRange(new object[] { "鼠标左键 (推荐)", "空格键 (Space)", "E 键", "F 键" });
            _cmbKey.SelectedIndex = 0;
            _cmbKey.SelectedIndexChanged += delegate { _triggerKeyMode = _cmbKey.SelectedIndex; };
            _panelBar.Controls.Add(_cmbKey);

            Label lblTarget = new Label();
            lblTarget.Location = new Point(14, 244);
            lblTarget.Size = new Size(120, 22);
            lblTarget.Text = "瞄准目标:";
            _panelBar.Controls.Add(lblTarget);

            _cmbTarget = new ComboBox();
            _cmbTarget.Location = new Point(136, 241);
            _cmbTarget.Size = new Size(142, 24);
            _cmbTarget.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbTarget.BackColor = Color.FromArgb(42, 46, 56);
            _cmbTarget.ForeColor = Color.White;
            _cmbTarget.Items.AddRange(new object[] { "白条核心 (最精准)", "金色区整体 (宽容)" });
            _cmbTarget.SelectedIndex = 0;
            _cmbTarget.SelectedIndexChanged += delegate { _targetZoneMode = _cmbTarget.SelectedIndex; };
            _panelBar.Controls.Add(_cmbTarget);

            Button btnResetHit = new Button();
            btnResetHit.Location = new Point(294, 240);
            btnResetHit.Size = new Size(136, 26);
            btnResetHit.Text = "清零计数/命中率";
            btnResetHit.FlatStyle = FlatStyle.Flat;
            btnResetHit.BackColor = Color.FromArgb(52, 56, 68);
            btnResetHit.Click += delegate
            {
                Interlocked.Exchange(ref _hitCount, 0);
                lock (_lockObj)
                {
                    _recent100Count = 0;
                    _recent100Head = 0;
                    _recent100Hits = 0;
                    _curStreak = 0;
                    _bestStreak = 0;
                }
            };
            _panelBar.Controls.Add(btnResetHit);

            _btnToggleBar = new Button();
            _btnToggleBar.Location = new Point(14, 282);
            _btnToggleBar.Size = new Size(142, 34);
            _btnToggleBar.Text = "开始 (F6)";
            _btnToggleBar.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
            _btnToggleBar.FlatStyle = FlatStyle.Flat;
            _btnToggleBar.BackColor = Color.FromArgb(46, 145, 86);
            _btnToggleBar.ForeColor = Color.White;
            _btnToggleBar.Click += delegate { ToggleRunning(); };
            _panelBar.Controls.Add(_btnToggleBar);

            Button btnRelocate = new Button();
            btnRelocate.Location = new Point(164, 282);
            btnRelocate.Size = new Size(128, 34);
            btnRelocate.Text = "自动识别条 (F7)";
            btnRelocate.FlatStyle = FlatStyle.Flat;
            btnRelocate.BackColor = Color.FromArgb(56, 92, 145);
            btnRelocate.ForeColor = Color.White;
            btnRelocate.Click += delegate
            {
                _manualTrackMode = false;
                _requestRelocate = true;
            };
            _panelBar.Controls.Add(btnRelocate);

            Button btnManual = new Button();
            btnManual.Location = new Point(300, 282);
            btnManual.Size = new Size(130, 34);
            btnManual.Text = "手动框选条";
            btnManual.FlatStyle = FlatStyle.Flat;
            btnManual.BackColor = Color.FromArgb(95, 76, 130);
            btnManual.ForeColor = Color.White;
            btnManual.Click += OnManualSelectClick;
            _panelBar.Controls.Add(btnManual);

            // ================== Mode 2 Panel: Treadmill Rapid Tap ==================
            _panelTreadmill = new Panel();
            _panelTreadmill.Location = new Point(0, 76);
            _panelTreadmill.Size = new Size(444, 306);
            _panelTreadmill.BackColor = Color.Transparent;
            _panelTreadmill.Visible = false;
            this.Controls.Add(_panelTreadmill);

            _pnlTapBanner = new Panel();
            _pnlTapBanner.Location = new Point(14, 2);
            _pnlTapBanner.Size = new Size(416, 68);
            _pnlTapBanner.BackColor = Color.FromArgb(20, 22, 28);
            _pnlTapBanner.BorderStyle = BorderStyle.FixedSingle;
            _panelTreadmill.Controls.Add(_pnlTapBanner);

            _lblTapBanner = new Label();
            _lblTapBanner.Location = new Point(10, 8);
            _lblTapBanner.Size = new Size(394, 28);
            _lblTapBanner.Font = new Font("Microsoft YaHei UI", 12f, FontStyle.Bold);
            _lblTapBanner.ForeColor = Color.FromArgb(255, 200, 90);
            _lblTapBanner.Text = "传送带待机中 · 按 F6 开始快速连按 W";
            _pnlTapBanner.Controls.Add(_lblTapBanner);

            _lblTapStats = new Label();
            _lblTapStats.Location = new Point(10, 38);
            _lblTapStats.Size = new Size(394, 22);
            _lblTapStats.ForeColor = Color.FromArgb(175, 190, 215);
            _lblTapStats.Text = "已连按: 0 次  |  实时频率: 0.0 次/秒  |  间隔: 45 ms";
            _pnlTapBanner.Controls.Add(_lblTapStats);

            Label lblTapPat = new Label();
            lblTapPat.Location = new Point(14, 88);
            lblTapPat.Size = new Size(120, 22);
            lblTapPat.Text = "连按按键方式:";
            _panelTreadmill.Controls.Add(lblTapPat);

            _cmbTapPattern = new ComboBox();
            _cmbTapPattern.Location = new Point(136, 85);
            _cmbTapPattern.Size = new Size(210, 24);
            _cmbTapPattern.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbTapPattern.BackColor = Color.FromArgb(42, 46, 56);
            _cmbTapPattern.ForeColor = Color.White;
            _cmbTapPattern.Items.AddRange(new object[]
            {
                "快速连按 W (跑步/传送带推荐)",
                "交替连按 W / S (跑步/传送带)",
                "自动连按 E 键",
                "持续长按 E 键 (按住不放)",
                "快速连按 鼠标左键",
                "快速连按 空格 (Space)",
                "自动连按 F 键"
            });
            _cmbTapPattern.SelectedIndex = 0;
            _cmbTapPattern.SelectedIndexChanged += delegate { _tapPatternMode = _cmbTapPattern.SelectedIndex; };
            _panelTreadmill.Controls.Add(_cmbTapPattern);

            Label lblTapInt = new Label();
            lblTapInt.Location = new Point(14, 128);
            lblTapInt.Size = new Size(120, 22);
            lblTapInt.Text = "连按间隔 (ms):";
            _panelTreadmill.Controls.Add(lblTapInt);

            _numTapInterval = new NumericUpDown();
            _numTapInterval.Location = new Point(136, 125);
            _numTapInterval.Size = new Size(72, 24);
            _numTapInterval.Minimum = 15;
            _numTapInterval.Maximum = 5000;
            _numTapInterval.Increment = 5;
            _numTapInterval.Value = _tapIntervalMs;
            _numTapInterval.BackColor = Color.FromArgb(42, 46, 56);
            _numTapInterval.ForeColor = Color.White;
            _numTapInterval.ValueChanged += delegate
            {
                _tapIntervalMs = (int)_numTapInterval.Value;
                _hotConfig.TapIntervalMs = _tapIntervalMs;
                int clamped = Math.Max(_trkTapInterval.Minimum, Math.Min(_trkTapInterval.Maximum, _tapIntervalMs));
                if (_trkTapInterval.Value != clamped) _trkTapInterval.Value = clamped;
            };
            _panelTreadmill.Controls.Add(_numTapInterval);

            _trkTapInterval = new TrackBar();
            _trkTapInterval.Location = new Point(214, 122);
            _trkTapInterval.Size = new Size(216, 30);
            _trkTapInterval.Minimum = 15;
            _trkTapInterval.Maximum = 1000;
            _trkTapInterval.TickFrequency = 100;
            _trkTapInterval.Value = _tapIntervalMs;
            _trkTapInterval.Scroll += delegate
            {
                _tapIntervalMs = _trkTapInterval.Value;
                _hotConfig.TapIntervalMs = _tapIntervalMs;
                if ((int)_numTapInterval.Value != _tapIntervalMs) _numTapInterval.Value = _tapIntervalMs;
            };
            _panelTreadmill.Controls.Add(_trkTapInterval);

            Label lblTapHold = new Label();
            lblTapHold.Location = new Point(14, 168);
            lblTapHold.Size = new Size(120, 22);
            lblTapHold.Text = "单次按下 (ms):";
            _panelTreadmill.Controls.Add(lblTapHold);

            _numTapHold = new NumericUpDown();
            _numTapHold.Location = new Point(136, 165);
            _numTapHold.Size = new Size(72, 24);
            _numTapHold.Minimum = 8;
            _numTapHold.Maximum = 60;
            _numTapHold.Increment = 2;
            _numTapHold.Value = _tapHoldMs;
            _numTapHold.BackColor = Color.FromArgb(42, 46, 56);
            _numTapHold.ForeColor = Color.White;
            _numTapHold.ValueChanged += delegate
            {
                _tapHoldMs = (int)_numTapHold.Value;
                _hotConfig.TapHoldMs = _tapHoldMs;
            };
            _panelTreadmill.Controls.Add(_numTapHold);

            _chkTapJitter = new CheckBox();
            _chkTapJitter.Location = new Point(220, 167);
            _chkTapJitter.Size = new Size(206, 24);
            _chkTapJitter.Text = "加入轻微随机抖动 (±5ms)";
            _chkTapJitter.Checked = false;
            _chkTapJitter.CheckedChanged += delegate { _tapJitter = _chkTapJitter.Checked; };
            _panelTreadmill.Controls.Add(_chkTapJitter);

            Label lblTapTip = new Label();
            lblTapTip.Location = new Point(14, 204);
            lblTapTip.Size = new Size(416, 40);
            lblTapTip.ForeColor = Color.FromArgb(150, 165, 190);
            lblTapTip.Text = "说明: 默认间隔 45ms (约 22 次/秒)，切回游戏窗口后自动开始连按。\n" +
                             "若速度不够快可按 [ 键减小间隔；切回本窗口时会自动暂停输入防止误打字。";
            _panelTreadmill.Controls.Add(lblTapTip);

            _btnToggleTreadmill = new Button();
            _btnToggleTreadmill.Location = new Point(14, 260);
            _btnToggleTreadmill.Size = new Size(204, 34);
            _btnToggleTreadmill.Text = "开始连按 (F6)";
            _btnToggleTreadmill.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
            _btnToggleTreadmill.FlatStyle = FlatStyle.Flat;
            _btnToggleTreadmill.BackColor = Color.FromArgb(46, 145, 86);
            _btnToggleTreadmill.ForeColor = Color.White;
            _btnToggleTreadmill.Click += delegate { ToggleRunning(); };
            _panelTreadmill.Controls.Add(_btnToggleTreadmill);

            Button btnResetTap = new Button();
            btnResetTap.Location = new Point(226, 260);
            btnResetTap.Size = new Size(204, 34);
            btnResetTap.Text = "清零连按计数";
            btnResetTap.FlatStyle = FlatStyle.Flat;
            btnResetTap.BackColor = Color.FromArgb(52, 56, 68);
            btnResetTap.ForeColor = Color.White;
            btnResetTap.Click += delegate { Interlocked.Exchange(ref _tapCount, 0); };
            _panelTreadmill.Controls.Add(btnResetTap);

            // Shared bottom bar: Always on top + hotkeys
            _chkTopMost = new CheckBox();
            _chkTopMost.Location = new Point(294, 208);
            _chkTopMost.Size = new Size(136, 24);
            _chkTopMost.Text = "窗口始终置顶";
            _chkTopMost.Checked = true;
            _chkTopMost.CheckedChanged += delegate { this.TopMost = _chkTopMost.Checked; };
            _panelBar.Controls.Add(_chkTopMost);

            CheckBox chkTopMost2 = new CheckBox();
            chkTopMost2.Location = new Point(352, 86);
            chkTopMost2.Size = new Size(80, 24);
            chkTopMost2.Text = "置顶";
            chkTopMost2.Checked = true;
            chkTopMost2.CheckedChanged += delegate
            {
                this.TopMost = chkTopMost2.Checked;
                if (_chkTopMost.Checked != chkTopMost2.Checked) _chkTopMost.Checked = chkTopMost2.Checked;
            };
            _chkTopMost.CheckedChanged += delegate
            {
                if (chkTopMost2.Checked != _chkTopMost.Checked) chkTopMost2.Checked = _chkTopMost.Checked;
            };
            _panelTreadmill.Controls.Add(chkTopMost2);

            // ================== Mode 3 Panel: Mouse Scrub (Polishing) ==================
            _panelScrub = new Panel();
            _panelScrub.Location = new Point(0, 76);
            _panelScrub.Size = new Size(444, 328);
            _panelScrub.BackColor = Color.Transparent;
            _panelScrub.Visible = false;
            this.Controls.Add(_panelScrub);

            _pnlScrubBanner = new Panel();
            _pnlScrubBanner.Location = new Point(14, 2);
            _pnlScrubBanner.Size = new Size(416, 68);
            _pnlScrubBanner.BackColor = Color.FromArgb(20, 22, 28);
            _pnlScrubBanner.BorderStyle = BorderStyle.FixedSingle;
            _panelScrub.Controls.Add(_pnlScrubBanner);

            _lblScrubBanner = new Label();
            _lblScrubBanner.Location = new Point(10, 8);
            _lblScrubBanner.Size = new Size(394, 26);
            _lblScrubBanner.Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold);
            _lblScrubBanner.ForeColor = Color.FromArgb(255, 200, 90);
            _lblScrubBanner.Text = "擦洗抛光待机中 · 切回游戏按 F6 开始左右搓动";
            _pnlScrubBanner.Controls.Add(_lblScrubBanner);

            _lblScrubStats = new Label();
            _lblScrubStats.Location = new Point(10, 38);
            _lblScrubStats.Size = new Size(394, 22);
            _lblScrubStats.ForeColor = Color.FromArgb(175, 190, 215);
            _lblScrubStats.Text = "已搓动: 0 次  |  频率: 0.0 次/秒  |  单程: 45ms  |  幅度: 220px";
            _pnlScrubBanner.Controls.Add(_lblScrubStats);

            Label lblScrubMs = new Label();
            lblScrubMs.Location = new Point(14, 88);
            lblScrubMs.Size = new Size(120, 22);
            lblScrubMs.Text = "单程时间 (ms):";
            _panelScrub.Controls.Add(lblScrubMs);

            _numScrubHalfMs = new NumericUpDown();
            _numScrubHalfMs.Location = new Point(136, 85);
            _numScrubHalfMs.Size = new Size(72, 24);
            _numScrubHalfMs.Minimum = 16;
            _numScrubHalfMs.Maximum = 200;
            _numScrubHalfMs.Increment = 5;
            _numScrubHalfMs.Value = _scrubHalfMs;
            _numScrubHalfMs.BackColor = Color.FromArgb(42, 46, 56);
            _numScrubHalfMs.ForeColor = Color.White;
            _numScrubHalfMs.ValueChanged += delegate
            {
                _scrubHalfMs = (int)_numScrubHalfMs.Value;
                _hotConfig.ScrubHalfMs = _scrubHalfMs;
                if (_trkScrubHalfMs.Value != _scrubHalfMs) _trkScrubHalfMs.Value = _scrubHalfMs;
            };
            _panelScrub.Controls.Add(_numScrubHalfMs);

            _trkScrubHalfMs = new TrackBar();
            _trkScrubHalfMs.Location = new Point(214, 82);
            _trkScrubHalfMs.Size = new Size(216, 30);
            _trkScrubHalfMs.Minimum = 16;
            _trkScrubHalfMs.Maximum = 200;
            _trkScrubHalfMs.TickFrequency = 20;
            _trkScrubHalfMs.Value = _scrubHalfMs;
            _trkScrubHalfMs.Scroll += delegate
            {
                _scrubHalfMs = _trkScrubHalfMs.Value;
                _hotConfig.ScrubHalfMs = _scrubHalfMs;
                if ((int)_numScrubHalfMs.Value != _scrubHalfMs) _numScrubHalfMs.Value = _scrubHalfMs;
            };
            _panelScrub.Controls.Add(_trkScrubHalfMs);

            Label lblScrubAmp = new Label();
            lblScrubAmp.Location = new Point(14, 128);
            lblScrubAmp.Size = new Size(120, 22);
            lblScrubAmp.Text = "左右幅度 (px):";
            _panelScrub.Controls.Add(lblScrubAmp);

            _numScrubAmp = new NumericUpDown();
            _numScrubAmp.Location = new Point(136, 125);
            _numScrubAmp.Size = new Size(72, 24);
            _numScrubAmp.Minimum = 40;
            _numScrubAmp.Maximum = 600;
            _numScrubAmp.Increment = 20;
            _numScrubAmp.Value = _scrubAmpPx;
            _numScrubAmp.BackColor = Color.FromArgb(42, 46, 56);
            _numScrubAmp.ForeColor = Color.White;
            _numScrubAmp.ValueChanged += delegate
            {
                _scrubAmpPx = (int)_numScrubAmp.Value;
                _hotConfig.ScrubAmpPx = _scrubAmpPx;
                if (_trkScrubAmp.Value != _scrubAmpPx) _trkScrubAmp.Value = _scrubAmpPx;
            };
            _panelScrub.Controls.Add(_numScrubAmp);

            _trkScrubAmp = new TrackBar();
            _trkScrubAmp.Location = new Point(214, 122);
            _trkScrubAmp.Size = new Size(216, 30);
            _trkScrubAmp.Minimum = 40;
            _trkScrubAmp.Maximum = 600;
            _trkScrubAmp.TickFrequency = 80;
            _trkScrubAmp.Value = _scrubAmpPx;
            _trkScrubAmp.Scroll += delegate
            {
                _scrubAmpPx = _trkScrubAmp.Value;
                _hotConfig.ScrubAmpPx = _scrubAmpPx;
                if ((int)_numScrubAmp.Value != _scrubAmpPx) _numScrubAmp.Value = _scrubAmpPx;
            };
            _panelScrub.Controls.Add(_trkScrubAmp);

            _chkScrubHoldLeft = new CheckBox();
            _chkScrubHoldLeft.Location = new Point(14, 167);
            _chkScrubHoldLeft.Size = new Size(230, 24);
            _chkScrubHoldLeft.Text = "擦洗时同时按住鼠标左键（默认不用）";
            _chkScrubHoldLeft.Checked = false;
            _chkScrubHoldLeft.CheckedChanged += delegate { _scrubHoldLeft = _chkScrubHoldLeft.Checked; };
            _panelScrub.Controls.Add(_chkScrubHoldLeft);

            CheckBox chkTopMostScrub = new CheckBox();
            chkTopMostScrub.Location = new Point(352, 167);
            chkTopMostScrub.Size = new Size(80, 24);
            chkTopMostScrub.Text = "置顶";
            chkTopMostScrub.Checked = true;
            chkTopMostScrub.CheckedChanged += delegate
            {
                this.TopMost = chkTopMostScrub.Checked;
                if (_chkTopMost.Checked != chkTopMostScrub.Checked) _chkTopMost.Checked = chkTopMostScrub.Checked;
            };
            _chkTopMost.CheckedChanged += delegate
            {
                if (chkTopMostScrub.Checked != _chkTopMost.Checked) chkTopMostScrub.Checked = _chkTopMost.Checked;
            };
            _panelScrub.Controls.Add(chkTopMostScrub);

            Label lblScrubTip = new Label();
            lblScrubTip.Location = new Point(14, 204);
            lblScrubTip.Size = new Size(416, 42);
            lblScrubTip.ForeColor = Color.FromArgb(150, 165, 190);
            lblScrubTip.Text = "说明: 针对抛光砖「左右移动鼠标 ← → 来擦」，采用硬件相对位移对称往复。\n" +
                               "游戏内按 [ 加快搓动 / ] 减慢搓动；按 F6 暂停或切回本窗口立即停手不抢鼠标。";
            _panelScrub.Controls.Add(lblScrubTip);

            _btnToggleScrub = new Button();
            _btnToggleScrub.Location = new Point(14, 260);
            _btnToggleScrub.Size = new Size(204, 34);
            _btnToggleScrub.Text = "开始擦洗 (F6)";
            _btnToggleScrub.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
            _btnToggleScrub.FlatStyle = FlatStyle.Flat;
            _btnToggleScrub.BackColor = Color.FromArgb(46, 145, 86);
            _btnToggleScrub.ForeColor = Color.White;
            _btnToggleScrub.Click += delegate { ToggleRunning(); };
            _panelScrub.Controls.Add(_btnToggleScrub);

            Button btnResetScrub = new Button();
            btnResetScrub.Location = new Point(226, 260);
            btnResetScrub.Size = new Size(204, 34);
            btnResetScrub.Text = "清零擦洗计数";
            btnResetScrub.FlatStyle = FlatStyle.Flat;
            btnResetScrub.BackColor = Color.FromArgb(52, 56, 68);
            btnResetScrub.ForeColor = Color.White;
            btnResetScrub.Click += delegate { Interlocked.Exchange(ref _scrubCount, 0); };
            _panelScrub.Controls.Add(btnResetScrub);

            // ================== Mode 4 Panel: Gold Panning (A/D) ==================
            _panelPanning = new Panel();
            _panelPanning.Location = new Point(0, 76);
            _panelPanning.Size = new Size(444, 306);
            _panelPanning.BackColor = Color.Transparent;
            _panelPanning.Visible = false;
            this.Controls.Add(_panelPanning);

            _picPanPreview = new PictureBox();
            _picPanPreview.Location = new Point(14, 2);
            _picPanPreview.Size = new Size(416, 64);
            _picPanPreview.BackColor = Color.FromArgb(18, 19, 23);
            _picPanPreview.BorderStyle = BorderStyle.FixedSingle;
            _picPanPreview.Paint += OnPanPreviewPaint;
            _panelPanning.Controls.Add(_picPanPreview);

            _lblPanTelemetry = new Label();
            _lblPanTelemetry.Location = new Point(14, 72);
            _lblPanTelemetry.Size = new Size(416, 36);
            _lblPanTelemetry.ForeColor = Color.FromArgb(180, 190, 210);
            _lblPanTelemetry.Text = "FPS: 0 | 水流速度: 0 px/s | 已摇: 0 次 | 上次: -\n图例: 青线=蓝水中心  紫线=提前预测点  黄线=左(A)/右(D)触发线";
            _panelPanning.Controls.Add(_lblPanTelemetry);

            Label lblPanLead = new Label();
            lblPanLead.Location = new Point(14, 118);
            lblPanLead.Size = new Size(120, 22);
            lblPanLead.Text = "提前量 (ms):";
            _panelPanning.Controls.Add(lblPanLead);

            _numPanLead = new NumericUpDown();
            _numPanLead.Location = new Point(136, 115);
            _numPanLead.Size = new Size(72, 24);
            _numPanLead.Minimum = -50;
            _numPanLead.Maximum = 200;
            _numPanLead.Increment = 5;
            _numPanLead.Value = _panLeadMs;
            _numPanLead.BackColor = Color.FromArgb(42, 46, 56);
            _numPanLead.ForeColor = Color.White;
            _numPanLead.ValueChanged += delegate
            {
                _panLeadMs = (int)_numPanLead.Value;
                _hotConfig.PanLeadMs = _panLeadMs;
                if (_trkPanLead.Value != _panLeadMs) _trkPanLead.Value = _panLeadMs;
            };
            _panelPanning.Controls.Add(_numPanLead);

            _trkPanLead = new TrackBar();
            _trkPanLead.Location = new Point(214, 112);
            _trkPanLead.Size = new Size(216, 30);
            _trkPanLead.Minimum = -50;
            _trkPanLead.Maximum = 200;
            _trkPanLead.TickFrequency = 25;
            _trkPanLead.Value = _panLeadMs;
            _trkPanLead.Scroll += delegate
            {
                _panLeadMs = _trkPanLead.Value;
                _hotConfig.PanLeadMs = _panLeadMs;
                if ((int)_numPanLead.Value != _panLeadMs) _numPanLead.Value = _panLeadMs;
            };
            _panelPanning.Controls.Add(_trkPanLead);

            Label lblPanEdge = new Label();
            lblPanEdge.Location = new Point(14, 156);
            lblPanEdge.Size = new Size(120, 22);
            lblPanEdge.Text = "边沿触发点 (%):";
            _panelPanning.Controls.Add(lblPanEdge);

            _numPanEdge = new NumericUpDown();
            _numPanEdge.Location = new Point(136, 153);
            _numPanEdge.Size = new Size(72, 24);
            _numPanEdge.Minimum = 5;
            _numPanEdge.Maximum = 26;
            _numPanEdge.Increment = 1;
            _numPanEdge.Value = _panEdgePct;
            _numPanEdge.BackColor = Color.FromArgb(42, 46, 56);
            _numPanEdge.ForeColor = Color.White;
            _numPanEdge.ValueChanged += delegate
            {
                _panEdgePct = (int)_numPanEdge.Value;
                _hotConfig.PanEdgePct = _panEdgePct;
                if (_trkPanEdge.Value != _panEdgePct) _trkPanEdge.Value = _panEdgePct;
            };
            _panelPanning.Controls.Add(_numPanEdge);

            _trkPanEdge = new TrackBar();
            _trkPanEdge.Location = new Point(214, 150);
            _trkPanEdge.Size = new Size(216, 30);
            _trkPanEdge.Minimum = 5;
            _trkPanEdge.Maximum = 26;
            _trkPanEdge.TickFrequency = 5;
            _trkPanEdge.Value = _panEdgePct;
            _trkPanEdge.Scroll += delegate
            {
                _panEdgePct = _trkPanEdge.Value;
                _hotConfig.PanEdgePct = _panEdgePct;
                if ((int)_numPanEdge.Value != _panEdgePct) _numPanEdge.Value = _panEdgePct;
            };
            _panelPanning.Controls.Add(_trkPanEdge);

            Label lblPanCd = new Label();
            lblPanCd.Location = new Point(14, 194);
            lblPanCd.Size = new Size(120, 22);
            lblPanCd.Text = "单侧冷却 (ms):";
            _panelPanning.Controls.Add(lblPanCd);

            _numPanCooldown = new NumericUpDown();
            _numPanCooldown.Location = new Point(136, 191);
            _numPanCooldown.Size = new Size(72, 24);
            _numPanCooldown.Minimum = 80;
            _numPanCooldown.Maximum = 1000;
            _numPanCooldown.Increment = 20;
            _numPanCooldown.Value = _panCooldownMs;
            _numPanCooldown.BackColor = Color.FromArgb(42, 46, 56);
            _numPanCooldown.ForeColor = Color.White;
            _numPanCooldown.ValueChanged += delegate
            {
                _panCooldownMs = (int)_numPanCooldown.Value;
                _hotConfig.PanCooldownMs = _panCooldownMs;
            };
            _panelPanning.Controls.Add(_numPanCooldown);

            CheckBox chkTopMost3 = new CheckBox();
            chkTopMost3.Location = new Point(224, 193);
            chkTopMost3.Size = new Size(80, 24);
            chkTopMost3.Text = "置顶";
            chkTopMost3.Checked = true;
            chkTopMost3.CheckedChanged += delegate
            {
                this.TopMost = chkTopMost3.Checked;
                if (_chkTopMost.Checked != chkTopMost3.Checked) _chkTopMost.Checked = chkTopMost3.Checked;
            };
            _chkTopMost.CheckedChanged += delegate
            {
                if (chkTopMost3.Checked != _chkTopMost.Checked) chkTopMost3.Checked = _chkTopMost.Checked;
            };
            _panelPanning.Controls.Add(chkTopMost3);

            Button btnResetPan = new Button();
            btnResetPan.Location = new Point(312, 190);
            btnResetPan.Size = new Size(118, 26);
            btnResetPan.Text = "清零摇盘计数";
            btnResetPan.FlatStyle = FlatStyle.Flat;
            btnResetPan.BackColor = Color.FromArgb(52, 56, 68);
            btnResetPan.Click += delegate { Interlocked.Exchange(ref _panHitCount, 0); };
            _panelPanning.Controls.Add(btnResetPan);

            Label lblPanTip = new Label();
            lblPanTip.Location = new Point(14, 224);
            lblPanTip.Size = new Size(416, 30);
            lblPanTip.ForeColor = Color.FromArgb(150, 165, 190);
            lblPanTip.Text = "说明: 自动追踪蓝水，水往左到黄线按 A、往右到黄线按 D（防同侧重复误按）。";
            _panelPanning.Controls.Add(lblPanTip);

            _btnTogglePanning = new Button();
            _btnTogglePanning.Location = new Point(14, 260);
            _btnTogglePanning.Size = new Size(142, 34);
            _btnTogglePanning.Text = "开始摇盘 (F6)";
            _btnTogglePanning.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
            _btnTogglePanning.FlatStyle = FlatStyle.Flat;
            _btnTogglePanning.BackColor = Color.FromArgb(46, 145, 86);
            _btnTogglePanning.ForeColor = Color.White;
            _btnTogglePanning.Click += delegate { ToggleRunning(); };
            _panelPanning.Controls.Add(_btnTogglePanning);

            Button btnRelocatePan = new Button();
            btnRelocatePan.Location = new Point(164, 260);
            btnRelocatePan.Size = new Size(128, 34);
            btnRelocatePan.Text = "自动识别条 (F7)";
            btnRelocatePan.FlatStyle = FlatStyle.Flat;
            btnRelocatePan.BackColor = Color.FromArgb(56, 92, 145);
            btnRelocatePan.ForeColor = Color.White;
            btnRelocatePan.Click += delegate
            {
                _manualPanTrackMode = false;
                _requestPanRelocate = true;
            };
            _panelPanning.Controls.Add(btnRelocatePan);

            Button btnManualPan = new Button();
            btnManualPan.Location = new Point(300, 260);
            btnManualPan.Size = new Size(130, 34);
            btnManualPan.Text = "手动框选条";
            btnManualPan.FlatStyle = FlatStyle.Flat;
            btnManualPan.BackColor = Color.FromArgb(95, 76, 130);
            btnManualPan.ForeColor = Color.White;
            btnManualPan.Click += OnManualSelectClick;
            _panelPanning.Controls.Add(btnManualPan);

            _lblHotkeys = new Label();
            _lblHotkeys.Location = new Point(14, 410);
            _lblHotkeys.Size = new Size(416, 46);
            _lblHotkeys.ForeColor = Color.FromArgb(165, 175, 195);
            this.Controls.Add(_lblHotkeys);

            SwitchMode(AppMode.StrengthBar);
        }

        private void SwitchMode(AppMode mode)
        {
            if (this.InvokeRequired)
            {
                try { this.BeginInvoke(new Action<AppMode>(SwitchMode), mode); } catch { }
                return;
            }

            _running = false;
            _appMode = (int)mode;
            bool isBar = (mode == AppMode.StrengthBar);
            bool isTap = (mode == AppMode.TreadmillTap);
            bool isScrub = (mode == AppMode.MouseScrub);
            bool isPan = (mode == AppMode.GoldPanning);

            _panelBar.Visible = isBar;
            _panelTreadmill.Visible = isTap;
            _panelScrub.Visible = isScrub;
            _panelPanning.Visible = isPan;

            _btnModeBar.BackColor = isBar ? Color.FromArgb(52, 118, 196) : Color.FromArgb(44, 48, 58);
            _btnModeBar.ForeColor = isBar ? Color.White : Color.FromArgb(165, 175, 190);
            _btnModeTreadmill.BackColor = isTap ? Color.FromArgb(196, 116, 42) : Color.FromArgb(44, 48, 58);
            _btnModeTreadmill.ForeColor = isTap ? Color.White : Color.FromArgb(165, 175, 190);
            _btnModeScrub.BackColor = isScrub ? Color.FromArgb(138, 86, 196) : Color.FromArgb(44, 48, 58);
            _btnModeScrub.ForeColor = isScrub ? Color.White : Color.FromArgb(165, 175, 190);
            _btnModePanning.BackColor = isPan ? Color.FromArgb(42, 148, 178) : Color.FromArgb(44, 48, 58);
            _btnModePanning.ForeColor = isPan ? Color.White : Color.FromArgb(165, 175, 190);

            if (isBar)
            {
                _lblHotkeys.Text = "全局快捷键: F8 切项目 | F6 开始/暂停 | F7 重找条 | F9 切目标 | F10 退出\n" +
                                   "热键微调提前量:  [ 减5ms   ] 加5ms   (项目顺序: 力量→跑步→擦洗→淘金)";
                SetStatus("力量模式 [已暂停] - 按 F6 开始白条预测触发", Color.FromArgb(255, 210, 90));
            }
            else if (isTap)
            {
                _lblHotkeys.Text = "全局快捷键: F8 切项目 | F6 开始/暂停 | F9 切连按按键 | F10 退出\n" +
                                   "热键微调连按间隔:  [ 减5ms(更快)   ] 加5ms(更慢)   (跑步W / W·S / E 等)";
                SetStatus("跑步/连按 [已暂停 · " + GetTapPatternShortName() + "] - F9 切按键 / F6 开始", Color.FromArgb(255, 210, 90));
            }
            else if (isScrub)
            {
                _lblHotkeys.Text = "全局快捷键: F8 切项目 | F6 开始/暂停擦洗 | F10 退出\n" +
                                   "热键微调搓动速度:  [ 减5ms(更快)   ] 加5ms(更慢)   (左右移动鼠标 ← →)";
                SetStatus("擦洗模式 [已暂停] - 切回游戏按 F6 开始左右搓动鼠标", Color.FromArgb(255, 210, 90));
            }
            else
            {
                _lblHotkeys.Text = "全局快捷键: F8 切项目 | F6 开始/暂停 | F7 重找淘金条 | F10 退出\n" +
                                   "热键微调提前量:  [ 减5ms   ] 加5ms   (蓝水往左按 A，往右按 D)";
                SetStatus("淘金盘模式 [已暂停] - 按 F6 开始自动摇盘 (A/D)", Color.FromArgb(255, 210, 90));
            }

            UpdateToggleButton();
        }

        private void CycleSubMode()
        {
            if (this.InvokeRequired)
            {
                try { this.BeginInvoke(new Action(CycleSubMode)); } catch { }
                return;
            }

            if (_appMode == (int)AppMode.TreadmillTap && _cmbTapPattern != null && _cmbTapPattern.Items.Count > 0)
            {
                _running = false;
                UpdateToggleButton();
                int next = (_cmbTapPattern.SelectedIndex + 1) % _cmbTapPattern.Items.Count;
                _cmbTapPattern.SelectedIndex = next;
                SetStatus("连按模式 [已切换: " + _cmbTapPattern.Items[next].ToString() + "] - 按 F6 开始", Color.FromArgb(255, 210, 90));
            }
            else if (_appMode == (int)AppMode.StrengthBar && _cmbTarget != null && _cmbTarget.Items.Count > 0)
            {
                int next = (_cmbTarget.SelectedIndex + 1) % _cmbTarget.Items.Count;
                _cmbTarget.SelectedIndex = next;
                SetStatus("力量模式 [触发目标: " + _cmbTarget.Items[next].ToString() + "]", Color.FromArgb(140, 220, 255));
            }
        }

        private void OnManualSelectClick(object sender, EventArgs e)
        {
            bool wasRunning = _running;
            _running = false;
            UpdateToggleButton();

            using (RegionSelectorForm dlg = new RegionSelectorForm())
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    if (_appMode == (int)AppMode.GoldPanning)
                    {
                        lock (_lockObj) { _panTrackRect = dlg.SelectedRect; }
                        _manualPanTrackMode = true;
                        _requestPanRelocate = false;
                    }
                    else
                    {
                        lock (_lockObj) { _trackRect = dlg.SelectedRect; }
                        _manualTrackMode = true;
                        _requestRelocate = false;
                    }
                }
            }

            if (wasRunning)
            {
                _running = true;
                UpdateToggleButton();
            }
        }

        private void ToggleRunning()
        {
            _running = !_running;
            if (_running)
            {
                ITuningStrategy strat = _activeStrategy;
                if (strat != null) strat.Reset();

                if (_appMode == (int)AppMode.StrengthBar)
                {
                    if (!_manualTrackMode)
                    {
                        lock (_lockObj) { if (_trackRect.IsEmpty) _requestRelocate = true; }
                    }
                    _logger.StartSession(string.Format("MODE=BAR strategy={0} leadMs={1} cdMs={2} stable={3} minW={4:F1} win={5}",
                        strat != null ? strat.Version : "none",
                        _hotConfig.BarLeadMs, _hotConfig.BarCooldownMs, _hotConfig.BarMinStableFrames,
                        _hotConfig.BarMinWhitePct, _hotConfig.BarVelWindowFrames));
                    _logger.WriteLine("TYPE,t_ms,ptrPct,velPctS,predPct,whiteLPct,whiteRPct,whiteCPct,goldCPct,extra");
                }
                else if (_appMode == (int)AppMode.GoldPanning)
                {
                    if (!_manualPanTrackMode)
                    {
                        lock (_lockObj) { if (_panTrackRect.IsEmpty) _requestPanRelocate = true; }
                    }
                    _logger.StartSession(string.Format("MODE=PAN strategy={0} leadMs={1} edgePct={2} cdMs={3} win={4}",
                        strat != null ? strat.Version : "none",
                        _hotConfig.PanLeadMs, _hotConfig.PanEdgePct, _hotConfig.PanCooldownMs, _hotConfig.PanVelWindowFrames));
                    _logger.WriteLine("TYPE,t_ms,waterPct,waterLPct,waterRPct,velPctS,predPct,leftZoneR,rightZoneR,waterPx,extra");
                }
            }
            else
            {
                _logger.Flush();
            }
            UpdateToggleButton();
        }

        private void UpdateToggleButton()
        {
            if (this.InvokeRequired)
            {
                try { this.BeginInvoke(new Action(UpdateToggleButton)); } catch { }
                return;
            }
            if (_running)
            {
                _btnToggleBar.Text = "暂停 (F6)";
                _btnToggleBar.BackColor = Color.FromArgb(195, 78, 56);
                _btnToggleTreadmill.Text = "暂停连按 (F6)";
                _btnToggleTreadmill.BackColor = Color.FromArgb(195, 78, 56);
                _btnToggleScrub.Text = "暂停擦洗 (F6)";
                _btnToggleScrub.BackColor = Color.FromArgb(195, 78, 56);
                _btnTogglePanning.Text = "暂停摇盘 (F6)";
                _btnTogglePanning.BackColor = Color.FromArgb(195, 78, 56);
            }
            else
            {
                _btnToggleBar.Text = "开始 (F6)";
                _btnToggleBar.BackColor = Color.FromArgb(46, 145, 86);
                _btnToggleTreadmill.Text = "开始连按 (F6)";
                _btnToggleTreadmill.BackColor = Color.FromArgb(46, 145, 86);
                _btnToggleScrub.Text = "开始擦洗 (F6)";
                _btnToggleScrub.BackColor = Color.FromArgb(46, 145, 86);
                _btnTogglePanning.Text = "开始摇盘 (F6)";
                _btnTogglePanning.BackColor = Color.FromArgb(46, 145, 86);
            }
        }

        private void AdjustBracketParam(int delta)
        {
            if (this.InvokeRequired)
            {
                try { this.BeginInvoke(new Action<int>(AdjustBracketParam), delta); } catch { }
                return;
            }
            if (_appMode == (int)AppMode.StrengthBar)
            {
                int next = Math.Max(-50, Math.Min(200, _leadTimeMs + delta));
                _leadTimeMs = next;
                _numLead.Value = next;
                _trkLead.Value = next;
            }
            else if (_appMode == (int)AppMode.TreadmillTap)
            {
                int next = Math.Max(15, Math.Min(5000, _tapIntervalMs + delta));
                _tapIntervalMs = next;
                _numTapInterval.Value = next;
                _trkTapInterval.Value = Math.Max(_trkTapInterval.Minimum, Math.Min(_trkTapInterval.Maximum, next));
            }
            else if (_appMode == (int)AppMode.MouseScrub)
            {
                int next = Math.Max(16, Math.Min(200, _scrubHalfMs + delta));
                _scrubHalfMs = next;
                _numScrubHalfMs.Value = next;
                _trkScrubHalfMs.Value = next;
            }
            else
            {
                int next = Math.Max(-50, Math.Min(200, _panLeadMs + delta));
                _panLeadMs = next;
                _numPanLead.Value = next;
                _trkPanLead.Value = next;
            }
        }

        private void PollHotReload(bool force)
        {
            DateTime nowUtc = DateTime.UtcNow;
            if (!force && (nowUtc - _lastHotPollUtc).TotalMilliseconds < 250) return;
            _lastHotPollUtc = nowUtc;

            // 1. Hot-reload config.ini parameters
            if (File.Exists(_configPath))
            {
                try
                {
                    DateTime wt = File.GetLastWriteTimeUtc(_configPath);
                    if (force || wt != _lastConfigWriteUtc)
                    {
                        _lastConfigWriteUtc = wt;
                        if (_hotConfig.LoadFromIni(_configPath))
                        {
                            ApplyHotConfigToUi();
                            _logger.WriteLine(string.Format(CultureInfo.InvariantCulture,
                                "# CONFIG_RELOAD barLead={0} barCd={1} barStable={2} barMinW={3:F1} barWin={4} panLead={5} panEdge={6} panCd={7} panWin={8}",
                                _hotConfig.BarLeadMs, _hotConfig.BarCooldownMs, _hotConfig.BarMinStableFrames,
                                _hotConfig.BarMinWhitePct, _hotConfig.BarVelWindowFrames,
                                _hotConfig.PanLeadMs, _hotConfig.PanEdgePct, _hotConfig.PanCooldownMs, _hotConfig.PanVelWindowFrames));
                            _logger.Flush();
                        }
                    }
                }
                catch { }
            }

            // 2. Hot-reload Strategy.cs compiled in-memory
            ITuningStrategy loaded;
            if (_strategyReloader.TryReloadIfChanged(out loaded) && loaded != null)
            {
                _activeStrategy = loaded;
                this.Text = "自动锻炼助手 [" + loaded.Version + "]";
                _logger.WriteLine("# STRATEGY_RELOAD version=" + loaded.Version);
                _logger.Flush();
            }
            else if (!string.IsNullOrEmpty(_strategyReloader.LastError) && force)
            {
                this.Text = "自动锻炼助手 [策略编译错误，详见 strategy_error.log]";
            }
        }

        private void ApplyHotConfigToUi()
        {
            if (_syncingFromConfig) return;
            _syncingFromConfig = true;
            try
            {
                _leadTimeMs = _hotConfig.BarLeadMs;
                _cooldownMs = _hotConfig.BarCooldownMs;
                _holdMs = _hotConfig.BarHoldMs;
                _panLeadMs = _hotConfig.PanLeadMs;
                _panEdgePct = _hotConfig.PanEdgePct;
                _panCooldownMs = _hotConfig.PanCooldownMs;
                _tapIntervalMs = _hotConfig.TapIntervalMs;
                _tapHoldMs = _hotConfig.TapHoldMs;
                _scrubHalfMs = _hotConfig.ScrubHalfMs;
                _scrubAmpPx = _hotConfig.ScrubAmpPx;

                if (_numLead != null) { _numLead.Value = _leadTimeMs; _trkLead.Value = _leadTimeMs; }
                if (_numCooldown != null) _numCooldown.Value = _cooldownMs;
                if (_numPanLead != null) { _numPanLead.Value = _panLeadMs; _trkPanLead.Value = _panLeadMs; }
                if (_numPanEdge != null) { _numPanEdge.Value = _panEdgePct; _trkPanEdge.Value = _panEdgePct; }
                if (_numPanCooldown != null) _numPanCooldown.Value = _panCooldownMs;
                if (_numTapInterval != null)
                {
                    _numTapInterval.Value = _tapIntervalMs;
                    _trkTapInterval.Value = Math.Max(_trkTapInterval.Minimum, Math.Min(_trkTapInterval.Maximum, _tapIntervalMs));
                }
                if (_numTapHold != null) _numTapHold.Value = _tapHoldMs;
                if (_numScrubHalfMs != null) { _numScrubHalfMs.Value = _scrubHalfMs; _trkScrubHalfMs.Value = _scrubHalfMs; }
                if (_numScrubAmp != null) { _numScrubAmp.Value = _scrubAmpPx; _trkScrubAmp.Value = _scrubAmpPx; }
            }
            catch { }
            finally { _syncingFromConfig = false; }
        }

        private void OnUiTick(object sender, EventArgs e)
        {
            PollHotReload(false);
            // Poll global hotkeys cleanly on UI timer
            bool f5 = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_F5) & 0x8000) != 0;
            bool f6 = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_F6) & 0x8000) != 0;
            bool f7 = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_F7) & 0x8000) != 0;
            bool f8 = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_F8) & 0x8000) != 0;
            bool f9 = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_F9) & 0x8000) != 0;
            bool f10 = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_F10) & 0x8000) != 0;
            bool bl = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_OEM_4) & 0x8000) != 0;
            bool br = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_OEM_6) & 0x8000) != 0;

            if ((f8 && !_prevF8) || (f5 && !_prevF5))
            {
                int nextMode = (_appMode + 1) % 4;
                SwitchMode((AppMode)nextMode);
            }
            if (f6 && !_prevF6) ToggleRunning();
            if (f7 && !_prevF7)
            {
                if (_appMode == (int)AppMode.StrengthBar) { _manualTrackMode = false; _requestRelocate = true; }
                else if (_appMode == (int)AppMode.GoldPanning) { _manualPanTrackMode = false; _requestPanRelocate = true; }
            }
            if (f9 && !_prevF9) CycleSubMode();
            if (f10 && !_prevF10) { this.Close(); return; }
            if (bl && !_prevBracketL) AdjustBracketParam(-5);
            if (br && !_prevBracketR) AdjustBracketParam(5);

            _prevF5 = f5; _prevF6 = f6; _prevF7 = f7; _prevF8 = f8; _prevF9 = f9; _prevF10 = f10; _prevBracketL = bl; _prevBracketR = br;

            string status;
            Color color;
            double fps, vel, tapRate, scrubRate;
            string lastTapKey, lastPanKey;
            Rectangle rect, panRect;
            DateTime hitFlash;
            lock (_lockObj)
            {
                status = _statusText;
                color = _statusColor;
                fps = _lastFps;
                vel = _lastVelocity;
                tapRate = _tapRate;
                scrubRate = _scrubRate;
                lastTapKey = _lastTapKeyLabel;
                lastPanKey = _lastPanKeyLabel;
                rect = _trackRect;
                panRect = _panTrackRect;
                hitFlash = _lastHitFlash;
            }

            _lblStatus.Text = status;
            _lblStatus.ForeColor = color;

            if (_appMode == (int)AppMode.StrengthBar)
            {
                int rCnt, rHits, cStreak, bStreak;
                lock (_lockObj)
                {
                    rCnt = _recent100Count;
                    rHits = _recent100Hits;
                    cStreak = _curStreak;
                    bStreak = _bestStreak;
                }
                if (rCnt > 0)
                {
                    double pct = rHits * 100.0 / rCnt;
                    _lblHitRate.Text = string.Format("近100次命中率: {0:F1}% ({1}/{2})  |  连击: {3}  |  最高: {4}",
                        pct, rHits, rCnt, cStreak, bStreak);
                    if (pct >= 95.0) _lblHitRate.ForeColor = Color.FromArgb(95, 240, 150);
                    else if (pct >= 85.0) _lblHitRate.ForeColor = Color.FromArgb(255, 220, 95);
                    else _lblHitRate.ForeColor = Color.FromArgb(255, 130, 95);
                }
                else
                {
                    _lblHitRate.Text = "近100次命中率: --.-% (0/0)  |  连击: 0  |  最高: 0";
                    _lblHitRate.ForeColor = Color.FromArgb(165, 180, 200);
                }

                string rectInfo = rect.IsEmpty ? "未定位" : string.Format("{0}x{1}@({2},{3})", rect.Width, rect.Height, rect.X, rect.Y);
                _lblTelemetry.Text = string.Format(
                    "FPS: {0:F0} | 速度: {1:+0;-0;0} px/s | 总触发: {2} | 条区域: {3}\n图例: 红线=指针  紫线=提前预测点  青框=白条核心  黄线=金色区",
                    fps, vel, _hitCount, rectInfo);

                _picPreview.Invalidate();
            }
            else if (_appMode == (int)AppMode.TreadmillTap)
            {
                bool activeFlash = _running && (DateTime.UtcNow - hitFlash).TotalMilliseconds < 140;
                _pnlTapBanner.BackColor = activeFlash ? Color.FromArgb(28, 62, 46) : Color.FromArgb(20, 22, 28);
                if (_running)
                {
                    _lblTapBanner.ForeColor = Color.FromArgb(100, 240, 150);
                    if (_tapPatternMode == (int)TapPatternMode.HoldE)
                    {
                        _lblTapBanner.Text = "⚡ 正在持续长按 [E] 键（按 F6 松开暂停）";
                    }
                    else
                    {
                        _lblTapBanner.Text = string.Format("⚡ 正在连按 [{0}]  ({1:F1} 次/秒)", lastTapKey, tapRate);
                    }
                }
                else
                {
                    _lblTapBanner.ForeColor = Color.FromArgb(255, 200, 90);
                    _lblTapBanner.Text = "跑步/连按待机中 [" + GetTapPatternShortName() + "] · 按 F6 开始";
                }
                _lblTapStats.Text = string.Format(
                    "已触发: {0} 次  |  实时频率: {1:F1} 次/秒  |  目标间隔: {2} ms",
                    _tapCount, _running ? tapRate : 0.0, _tapIntervalMs);
            }
            else if (_appMode == (int)AppMode.MouseScrub)
            {
                bool activeFlash = _running && (DateTime.UtcNow - hitFlash).TotalMilliseconds < 140;
                _pnlScrubBanner.BackColor = activeFlash ? Color.FromArgb(52, 34, 72) : Color.FromArgb(20, 22, 28);
                if (_running)
                {
                    _lblScrubBanner.ForeColor = Color.FromArgb(190, 150, 255);
                    _lblScrubBanner.Text = string.Format("⚡ 正在自动左右擦洗 ← →  ({0:F1} 次/秒)", scrubRate);
                }
                else
                {
                    _lblScrubBanner.ForeColor = Color.FromArgb(255, 200, 90);
                    _lblScrubBanner.Text = "擦洗抛光待机中 · 切回游戏按 F6 开始左右搓动";
                }
                _lblScrubStats.Text = string.Format(
                    "已搓动: {0} 次  |  频率: {1:F1} 次/秒  |  单程: {2}ms  |  幅度: {3}px",
                    _scrubCount, _running ? scrubRate : 0.0, _scrubHalfMs, _scrubAmpPx);
            }
            else
            {
                string rectInfo = panRect.IsEmpty ? "未定位" : string.Format("{0}x{1}@({2},{3})", panRect.Width, panRect.Height, panRect.X, panRect.Y);
                _lblPanTelemetry.Text = string.Format(
                    "FPS: {0:F0} | 水速: {1:+0;-0;0} px/s | 已摇: {2} | 上次: {3} | 条: {4}\n图例: 青线=蓝水中心  紫线=提前预测点  黄线=左(A)/右(D)触发线",
                    fps, vel, _panHitCount, lastPanKey, rectInfo);

                _picPanPreview.Invalidate();
            }
        }

        private void OnPanPreviewPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;

            Bitmap bmpCopy = null;
            PanningDetection det;
            double predX;
            Rectangle trackRect;
            DateTime hitFlash;
            string lastKey;

            lock (_lockObj)
            {
                if (_previewBitmap != null) bmpCopy = (Bitmap)_previewBitmap.Clone();
                det = _lastPanDetection;
                predX = _lastPredX;
                trackRect = _panTrackRect;
                hitFlash = _lastHitFlash;
                lastKey = _lastPanKeyLabel;
            }

            int pw = _picPanPreview.ClientSize.Width;
            int ph = _picPanPreview.ClientSize.Height;

            if (bmpCopy == null || trackRect.IsEmpty)
            {
                using (Brush b = new SolidBrush(Color.FromArgb(140, 150, 165)))
                {
                    g.DrawString("等待识别游戏中的淘金盘进度条...（进入摇淘金盘后自动定位或按 F7）", this.Font, b, 10, 22);
                }
                return;
            }

            using (bmpCopy)
            {
                g.DrawImage(bmpCopy, new Rectangle(0, 0, pw, ph));
            }

            if (det.BarVisible && trackRect.Width > 0)
            {
                double sx = (double)pw / trackRect.Width;
                float leftTrig = (float)(trackRect.Width * (_panEdgePct / 100.0) * sx);
                float rightTrig = (float)(trackRect.Width * (1.0 - _panEdgePct / 100.0) * sx);

                using (Pen pTrig = new Pen(Color.Gold, 2f))
                using (Brush bFill = new SolidBrush(Color.FromArgb(45, 255, 215, 0)))
                {
                    g.FillRectangle(bFill, 0, 0, leftTrig, ph);
                    g.FillRectangle(bFill, rightTrig, 0, pw - rightTrig, ph);
                    g.DrawLine(pTrig, leftTrig, 0, leftTrig, ph);
                    g.DrawLine(pTrig, rightTrig, 0, rightTrig, ph);
                }

                if (det.WaterFound)
                {
                    float wx = (float)(det.WaterX * sx);
                    using (Pen pWater = new Pen(Color.Cyan, 2.5f))
                    {
                        g.DrawLine(pWater, wx, 0, wx, ph);
                    }
                    if (predX >= 0 && predX <= trackRect.Width)
                    {
                        float prx = (float)(predX * sx);
                        using (Pen pPred = new Pen(Color.Magenta, 2f))
                        {
                            g.DrawLine(pPred, prx, 0, prx, ph);
                        }
                    }
                }
            }

            if ((DateTime.UtcNow - hitFlash).TotalMilliseconds < 180)
            {
                using (Pen pHit = new Pen(Color.Lime, 4f))
                using (Font f = new Font("Microsoft YaHei UI", 12f, FontStyle.Bold))
                using (Brush tb = new SolidBrush(Color.Lime))
                {
                    g.DrawRectangle(pHit, 2, 2, pw - 4, ph - 4);
                    g.DrawString("按 " + lastKey, f, tb, lastKey == "A" ? 12 : pw - 58, 18);
                }
            }
        }

        private void OnPreviewPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;

            Bitmap bmpCopy = null;
            FrameDetection det;
            double predX;
            Rectangle trackRect;
            DateTime hitFlash;

            lock (_lockObj)
            {
                if (_previewBitmap != null) bmpCopy = (Bitmap)_previewBitmap.Clone();
                det = _lastDetection;
                predX = _lastPredX;
                trackRect = _trackRect;
                hitFlash = _lastHitFlash;
            }

            int pw = _picPreview.ClientSize.Width;
            int ph = _picPreview.ClientSize.Height;

            if (bmpCopy == null || trackRect.IsEmpty)
            {
                using (Brush b = new SolidBrush(Color.FromArgb(140, 150, 165)))
                {
                    g.DrawString("等待识别游戏中的锻炼进度条...（进入锻炼界面后自动定位或按 F7）", this.Font, b, 12, 22);
                }
                return;
            }

            using (bmpCopy)
            {
                g.DrawImage(bmpCopy, new Rectangle(0, 0, pw, ph));
            }

            if (det.BarVisible && trackRect.Width > 0)
            {
                double sx = (double)pw / trackRect.Width;

                if (det.GoldZoneFound)
                {
                    float gx1 = (float)(det.GoldLeft * sx);
                    float gx2 = (float)(det.GoldRight * sx);
                    using (Pen pGold = new Pen(Color.Gold, 2f))
                    {
                        g.DrawLine(pGold, gx1, 2, gx2, 2);
                        g.DrawLine(pGold, gx1, ph - 3, gx2, ph - 3);
                    }
                }

                if (det.WhiteZoneFound)
                {
                    float wx1 = (float)(det.WhiteLeft * sx);
                    float wx2 = (float)(det.WhiteRight * sx);
                    float wc = (float)(det.WhiteCenter * sx);
                    using (Pen pWhite = new Pen(Color.Cyan, 2f))
                    using (Pen pCenter = new Pen(Color.FromArgb(190, 0, 255, 255), 1f))
                    {
                        pCenter.DashStyle = DashStyle.Dash;
                        g.DrawRectangle(pWhite, wx1, 4, Math.Max(2, wx2 - wx1), ph - 8);
                        g.DrawLine(pCenter, wc, 4, wc, ph - 4);
                    }
                }

                if (det.PointerFound)
                {
                    float px = (float)(det.PointerX * sx);
                    using (Pen pPtr = new Pen(Color.Red, 2f))
                    {
                        g.DrawLine(pPtr, px, 0, px, ph);
                    }

                    if (predX >= 0 && predX <= trackRect.Width)
                    {
                        float prx = (float)(predX * sx);
                        using (Pen pPred = new Pen(Color.Magenta, 2f))
                        {
                            g.DrawLine(pPred, prx, 0, prx, ph);
                        }
                    }
                }
            }

            if ((DateTime.UtcNow - hitFlash).TotalMilliseconds < 180)
            {
                using (Pen pHit = new Pen(Color.Lime, 4f))
                {
                    g.DrawRectangle(pHit, 2, 2, pw - 4, ph - 4);
                }
            }
        }

        private void WorkerLoop()
        {
            using (FastScreenCapture cap = new FastScreenCapture())
            {
                Stopwatch sw = Stopwatch.StartNew();
                double lastLocateAttempt = -10.0;

                // Motion log state (core tracking lives in hot-reloaded ITuningStrategy)
                bool hasSample = false;
                double lastMovedX = 0.0;

                // Automatic post-fire Hit/Miss judge for rolling 100-shot hit rate
                bool pendingShot = false;
                double shotTime = 0.0;
                double shotTargetC = 0.0;
                double shotWidthPct = 0.0;
                double shotAbsVel = 0.0;
                bool shotZoneCleared = false;
                bool shotClearedFast = false;
                bool shotNewNarrowZone = false;
                int shotSlowFrames = 0;

                // FPS & tap rate counters
                int frameCounter = 0;
                double fpsWindowStart = sw.Elapsed.TotalSeconds;
                double lastPreviewUpdate = 0.0;

                int tapWindowCount = 0;
                double tapWindowStart = sw.Elapsed.TotalSeconds;
                int scrubWindowCount = 0;
                double scrubWindowStart = sw.Elapsed.TotalSeconds;
                bool altToggleS = false;
                bool isHoldingE = false;
                bool isHoldingLeft = false;
                int scrubDir = 1;
                Random rng = new Random();

                // Gold Panning (Mode 3) log state
                double lastPanLocateAttempt = -10.0;
                bool panHasSample = false;
                double panLastMovedX = 0.0;
                double panVelocity = 0.0;

                IntPtr myHandle = IntPtr.Zero;

                try
                {
                while (!_exiting)
                {
                    double now = sw.Elapsed.TotalSeconds;

                    if (myHandle == IntPtr.Zero)
                    {
                        try
                        {
                            if (this.IsHandleCreated)
                            {
                                this.Invoke((Action)delegate { myHandle = this.Handle; });
                            }
                        }
                        catch { }
                    }

                    // ================= Mode 2: Auto Tap / Hold (W, W/S, E, etc.) =================
                    if (_appMode == (int)AppMode.TreadmillTap)
                    {
                        if (isHoldingLeft)
                        {
                            NativeMethods.MouseLeftUp();
                            isHoldingLeft = false;
                        }
                        if (!_running)
                        {
                            if (isHoldingE)
                            {
                                NativeMethods.KeyUpScan(NativeMethods.VK_E);
                                isHoldingE = false;
                            }
                            tapWindowCount = 0;
                            tapWindowStart = now;
                            lock (_lockObj) { _tapRate = 0.0; }
                            SetStatus("跑步/连按 [已暂停 · " + GetTapPatternShortName() + "] - F9 切按键 / F6 开始", Color.FromArgb(255, 210, 90));
                            Thread.Sleep(25);
                            continue;
                        }

                        bool ownActive = (myHandle != IntPtr.Zero && NativeMethods.GetForegroundWindow() == myHandle);
                        if (ownActive)
                        {
                            if (isHoldingE)
                            {
                                NativeMethods.KeyUpScan(NativeMethods.VK_E);
                                isHoldingE = false;
                            }
                            SetStatus("跑步/连按 [运行中] - 请点击切回游戏窗口（防误输入）", Color.FromArgb(255, 195, 70));
                            Thread.Sleep(30);
                            continue;
                        }

                        if (_tapPatternMode == (int)TapPatternMode.HoldE)
                        {
                            if (!isHoldingE)
                            {
                                NativeMethods.KeyDownScan(NativeMethods.VK_E);
                                isHoldingE = true;
                                Interlocked.Increment(ref _tapCount);
                            }
                            lock (_lockObj)
                            {
                                _lastTapKeyLabel = "长按 E";
                                _lastHitFlash = DateTime.UtcNow;
                            }
                            SetStatus("跑步/连按 [运行中] - 正在持续按住 E 键 (按 F6 松开)", Color.FromArgb(90, 235, 140));
                            Thread.Sleep(20);
                            continue;
                        }
                        else if (isHoldingE)
                        {
                            NativeMethods.KeyUpScan(NativeMethods.VK_E);
                            isHoldingE = false;
                        }

                        SetStatus("跑步/连按 [运行中] - 正在自动连按 (按 F6 暂停)", Color.FromArgb(90, 235, 140));

                        int interval = _tapIntervalMs;
                        int hold = Math.Min(_tapHoldMs, Math.Max(6, interval - 6));
                        string keyLabel = FireTreadmillTap(hold, ref altToggleS);

                        Interlocked.Increment(ref _tapCount);
                        tapWindowCount++;
                        double tapElapsed = sw.Elapsed.TotalSeconds - tapWindowStart;
                        if (tapElapsed >= 0.35)
                        {
                            double rate = tapWindowCount / tapElapsed;
                            lock (_lockObj)
                            {
                                _tapRate = rate;
                                _lastTapKeyLabel = keyLabel;
                                _lastHitFlash = DateTime.UtcNow;
                            }
                            tapWindowCount = 0;
                            tapWindowStart = sw.Elapsed.TotalSeconds;
                        }
                        else
                        {
                            lock (_lockObj)
                            {
                                _lastTapKeyLabel = keyLabel;
                                _lastHitFlash = DateTime.UtcNow;
                            }
                        }

                        int jitter = _tapJitter ? rng.Next(-5, 6) : 0;
                        int waitMs = Math.Max(5, interval - hold + jitter);
                        double waitUntil = sw.Elapsed.TotalSeconds + (waitMs / 1000.0);
                        while (!_exiting && _running && _appMode == (int)AppMode.TreadmillTap && sw.Elapsed.TotalSeconds < waitUntil)
                        {
                            int rem = (int)((waitUntil - sw.Elapsed.TotalSeconds) * 1000.0);
                            if (rem > 5) Thread.Sleep(5);
                            else if (rem > 0) Thread.Sleep(1);
                            else break;
                        }
                        continue;
                    }

                    // ================= Mode 3: Mouse Scrub (Polishing ← →) =================
                    if (_appMode == (int)AppMode.MouseScrub)
                    {
                        if (isHoldingE)
                        {
                            NativeMethods.KeyUpScan(NativeMethods.VK_E);
                            isHoldingE = false;
                        }
                        if (!_running)
                        {
                            if (isHoldingLeft)
                            {
                                NativeMethods.MouseLeftUp();
                                isHoldingLeft = false;
                            }
                            scrubWindowCount = 0;
                            scrubWindowStart = now;
                            lock (_lockObj) { _scrubRate = 0.0; }
                            SetStatus("擦洗模式 [已暂停] - 切回游戏按 F6 开始左右搓动鼠标", Color.FromArgb(255, 210, 90));
                            Thread.Sleep(25);
                            continue;
                        }

                        bool scrubOwnActive = (myHandle != IntPtr.Zero && NativeMethods.GetForegroundWindow() == myHandle);
                        if (scrubOwnActive)
                        {
                            if (isHoldingLeft)
                            {
                                NativeMethods.MouseLeftUp();
                                isHoldingLeft = false;
                            }
                            SetStatus("擦洗模式 [运行中] - 请点击切回游戏窗口（防抢鼠标）", Color.FromArgb(255, 195, 70));
                            Thread.Sleep(30);
                            continue;
                        }

                        if (_scrubHoldLeft && !isHoldingLeft)
                        {
                            NativeMethods.MouseLeftDown();
                            isHoldingLeft = true;
                        }
                        else if (!_scrubHoldLeft && isHoldingLeft)
                        {
                            NativeMethods.MouseLeftUp();
                            isHoldingLeft = false;
                        }

                        SetStatus("擦洗模式 [运行中] - 正在左右晃动鼠标 ← → (按 F6 暂停)", Color.FromArgb(190, 150, 255));

                        int halfMs = Math.Max(16, Math.Min(200, _scrubHalfMs));
                        int ampPx = Math.Max(40, Math.Min(600, _scrubAmpPx));
                        int steps = Math.Max(3, Math.Min(20, halfMs / 8));
                        int stepSleep = Math.Max(4, halfMs / steps);
                        int baseStep = ampPx / steps;
                        int remPx = ampPx % steps;

                        for (int si = 0; si < steps; si++)
                        {
                            if (_exiting || !_running || _appMode != (int)AppMode.MouseScrub)
                            {
                                break;
                            }
                            if (myHandle != IntPtr.Zero && NativeMethods.GetForegroundWindow() == myHandle)
                            {
                                break;
                            }
                            int dx = (baseStep + (si < remPx ? 1 : 0)) * scrubDir;
                            NativeMethods.MoveMouseRelative(dx, 0);
                            Thread.Sleep(stepSleep);
                        }

                        scrubDir = -scrubDir;
                        Interlocked.Increment(ref _scrubCount);
                        scrubWindowCount++;
                        double scrubElapsed = sw.Elapsed.TotalSeconds - scrubWindowStart;
                        if (scrubElapsed >= 0.35)
                        {
                            double rate = scrubWindowCount / scrubElapsed;
                            lock (_lockObj)
                            {
                                _scrubRate = rate;
                                _lastHitFlash = DateTime.UtcNow;
                            }
                            scrubWindowCount = 0;
                            scrubWindowStart = sw.Elapsed.TotalSeconds;
                        }
                        else
                        {
                            lock (_lockObj) { _lastHitFlash = DateTime.UtcNow; }
                        }
                        continue;
                    }

                    // ================= Mode 4: Gold Panning (A / D) =================
                    if (_appMode == (int)AppMode.GoldPanning)
                    {
                        if (isHoldingE)
                        {
                            NativeMethods.KeyUpScan(NativeMethods.VK_E);
                            isHoldingE = false;
                        }
                        if (isHoldingLeft)
                        {
                            NativeMethods.MouseLeftUp();
                            isHoldingLeft = false;
                        }

                        Rectangle panTrack;
                        lock (_lockObj) { panTrack = _panTrackRect; }

                        if ((panTrack.IsEmpty || _requestPanRelocate) && !_manualPanTrackMode && (now - lastPanLocateAttempt >= 0.45))
                        {
                            lastPanLocateAttempt = now;
                            _requestPanRelocate = false;

                            int screenW = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
                            int screenH = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);
                            if (screenW <= 0 || screenH <= 0) { screenW = 1920; screenH = 1080; }

                            int sx = (int)(screenW * 0.18);
                            int sy = (int)(screenH * 0.62);
                            int swRect = (int)(screenW * 0.64);
                            int shRect = (int)(screenH * 0.35);
                            Rectangle searchRect = new Rectangle(sx, sy, swRect, shRect);

                            byte[] searchBuf = cap.CaptureRect(searchRect);
                            Rectangle foundLocal = BarDetector.LocateTrack(searchBuf, swRect, shRect, screenW, screenH, true);
                            if (!foundLocal.IsEmpty)
                            {
                                panTrack = new Rectangle(
                                    searchRect.X + foundLocal.X,
                                    searchRect.Y + foundLocal.Y,
                                    foundLocal.Width,
                                    foundLocal.Height);

                                lock (_lockObj) { _panTrackRect = panTrack; }
                                panHasSample = false;
                                panVelocity = 0.0;
                                ITuningStrategy stReset = _activeStrategy;
                                if (stReset != null) stReset.Reset();
                            }
                            else
                            {
                                SetStatus(_running ? "淘金模式 [运行中] - 未检测到淘金条（搜索中...）" : "淘金模式 [已暂停] - 未检测到淘金条",
                                    Color.FromArgb(255, 160, 80));
                                Thread.Sleep(50);
                                continue;
                            }
                        }

                        if (panTrack.IsEmpty)
                        {
                            Thread.Sleep(30);
                            continue;
                        }

                        const int panPadX = 2;
                        const int panPadY = 2;
                        Rectangle panCapRect = new Rectangle(
                            Math.Max(0, panTrack.X - panPadX),
                            Math.Max(0, panTrack.Y - panPadY),
                            panTrack.Width + panPadX * 2,
                            panTrack.Height + panPadY * 2);

                        byte[] panBuf = cap.CaptureRect(panCapRect);
                        PanningDetection pdet = BarDetector.AnalyzePanningTrack(
                            panBuf, panCapRect.Width, panCapRect.Height,
                            panTrack.X - panCapRect.X, panTrack.Y - panCapRect.Y,
                            panTrack.Width, panTrack.Height);

                        if (!pdet.BarVisible)
                        {
                            panHasSample = false;
                            panVelocity = 0.0;
                            if (!_manualPanTrackMode && (now - lastPanLocateAttempt >= 1.0))
                            {
                                _requestPanRelocate = true;
                            }
                            SetStatus(_running ? "淘金模式 [运行中] - 淘金条暂未显示（等待开始...）" : "淘金模式 [已暂停] - 淘金条未显示",
                                Color.FromArgb(230, 175, 95));
                            UpdatePanPreviewIfDue(panBuf, panCapRect.Width, panCapRect.Height, pdet, -1, 0, now, ref lastPreviewUpdate);
                            Thread.Sleep(25);
                            continue;
                        }

                        bool panOwnActive = (myHandle != IntPtr.Zero && NativeMethods.GetForegroundWindow() == myHandle);
                        bool panCanFire = _running && !panOwnActive;

                        PanFrameInput panInp = new PanFrameInput();
                        panInp.NowSec = now;
                        panInp.TrackWidth = panTrack.Width;
                        panInp.BarVisible = pdet.BarVisible;
                        panInp.WaterFound = pdet.WaterFound;
                        panInp.WaterX = pdet.WaterX;
                        panInp.WaterLeft = pdet.WaterLeft;
                        panInp.WaterRight = pdet.WaterRight;
                        panInp.WaterPixels = pdet.WaterPixels;
                        panInp.LeftZoneR = pdet.LeftZoneR;
                        panInp.RightZoneR = pdet.RightZoneR;
                        panInp.CanFire = panCanFire;

                        ITuningStrategy panStrat = _activeStrategy;
                        PanDecision pdec = panStrat.StepPan(panInp, _hotConfig);

                        if (_running && pdet.WaterFound && panTrack.Width > 0)
                        {
                            if (!panHasSample || Math.Abs(pdet.WaterX - panLastMovedX) >= 0.35)
                            {
                                double invW = 100.0 / panTrack.Width;
                                if (panHasSample && Math.Abs(panVelocity) > 15.0 && Math.Abs(pdec.Velocity) > 15.0 && Math.Sign(pdec.Velocity) != Math.Sign(panVelocity))
                                {
                                    _logger.WriteLine(string.Format(CultureInfo.InvariantCulture,
                                        "PAN_TURN,{0:F1},{1:F2},{2:F2},{3:F2},{4:F1},{5:F2},{6},{7},{8},prevV={9:F1}",
                                        now * 1000.0, pdet.WaterX * invW, pdet.WaterLeft * invW, pdet.WaterRight * invW,
                                        pdec.Velocity * invW, pdec.PredX * invW, pdet.LeftZoneR, pdet.RightZoneR, pdet.WaterPixels, panVelocity * invW));
                                }
                                _logger.WriteLine(string.Format(CultureInfo.InvariantCulture,
                                    "PAN_FRM,{0:F1},{1:F2},{2:F2},{3:F2},{4:F1},{5:F2},{6},{7},{8},lock={9}",
                                    now * 1000.0, pdet.WaterX * invW, pdet.WaterLeft * invW, pdet.WaterRight * invW,
                                    pdec.Velocity * invW, pdec.PredX * invW, pdet.LeftZoneR, pdet.RightZoneR, pdet.WaterPixels, pdec.SideLock));
                                panHasSample = true;
                                panLastMovedX = pdet.WaterX;
                                panVelocity = pdec.Velocity;
                            }
                        }

                        if (_running)
                        {
                            if (panOwnActive)
                            {
                                SetStatus("淘金模式 [运行中] - 请点击切回游戏窗口（防误输入）", Color.FromArgb(255, 195, 70));
                            }
                            else
                            {
                                SetStatus("淘金模式 [运行中] - 自动追踪蓝水摇盘 A/D (按 F6 暂停)", Color.FromArgb(90, 235, 140));
                                if (pdec.FireKey != 0)
                                {
                                    bool isA = (pdec.FireKey < 0);
                                    double invW = 100.0 / panTrack.Width;
                                    _logger.WriteLine(string.Format(CultureInfo.InvariantCulture,
                                        "PAN_FIRE,{0:F1},{1:F2},{2:F2},{3:F2},{4:F1},{5:F2},{6},{7},{8},key={9};edge={10};lead={11};why={12}",
                                        now * 1000.0, pdet.WaterX * invW, pdet.WaterLeft * invW, pdet.WaterRight * invW,
                                        pdec.Velocity * invW, pdec.PredX * invW, pdet.LeftZoneR, pdet.RightZoneR, pdet.WaterPixels,
                                        isA ? "A" : "D", _hotConfig.PanEdgePct, _hotConfig.PanLeadMs, pdec.DebugNote ?? ""));
                                    NativeMethods.PressScanKeyAsync(isA ? NativeMethods.VK_A : NativeMethods.VK_D, _hotConfig.PanHoldMs);
                                    Interlocked.Increment(ref _panHitCount);
                                    lock (_lockObj)
                                    {
                                        _lastPanKeyLabel = isA ? "A" : "D";
                                        _lastHitFlash = DateTime.UtcNow;
                                    }
                                }
                            }
                        }
                        else
                        {
                            SetStatus("淘金模式 [已暂停] - 已锁定淘金条，按 F6 开始自动摇盘", Color.FromArgb(255, 210, 90));
                        }

                        frameCounter++;
                        double panElapsedFps = now - fpsWindowStart;
                        if (panElapsedFps >= 0.5)
                        {
                            double fps = frameCounter / panElapsedFps;
                            lock (_lockObj) { _lastFps = fps; }
                            frameCounter = 0;
                            fpsWindowStart = now;
                        }

                        UpdatePanPreviewIfDue(panBuf, panCapRect.Width, panCapRect.Height, pdet, pdec.PredX, pdec.Velocity, now, ref lastPreviewUpdate);
                        Thread.Sleep(_running ? 1 : 12);
                        continue;
                    }

                    // ================= Mode 1: Strength Bar =================
                    if (isHoldingE)
                    {
                        NativeMethods.KeyUpScan(NativeMethods.VK_E);
                        isHoldingE = false;
                    }
                    if (isHoldingLeft)
                    {
                        NativeMethods.MouseLeftUp();
                        isHoldingLeft = false;
                    }
                    Rectangle track;
                    lock (_lockObj) { track = _trackRect; }

                    // Auto-locate track if needed
                    if ((track.IsEmpty || _requestRelocate) && !_manualTrackMode && (now - lastLocateAttempt >= 0.45))
                    {
                        lastLocateAttempt = now;
                        _requestRelocate = false;

                        int screenW = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
                        int screenH = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);
                        if (screenW <= 0 || screenH <= 0) { screenW = 1920; screenH = 1080; }

                        int sx = (int)(screenW * 0.18);
                        int sy = (int)(screenH * 0.65);
                        int swRect = (int)(screenW * 0.64);
                        int shRect = (int)(screenH * 0.33);
                        Rectangle searchRect = new Rectangle(sx, sy, swRect, shRect);

                        byte[] searchBuf = cap.CaptureRect(searchRect);
                        Rectangle foundLocal = BarDetector.LocateTrack(searchBuf, swRect, shRect, screenW, screenH);
                        if (!foundLocal.IsEmpty)
                        {
                            track = new Rectangle(
                                searchRect.X + foundLocal.X,
                                searchRect.Y + foundLocal.Y,
                                foundLocal.Width,
                                foundLocal.Height);

                            lock (_lockObj)
                            {
                                _trackRect = track;
                            }
                            hasSample = false;
                            pendingShot = false;
                            ITuningStrategy stReset2 = _activeStrategy;
                            if (stReset2 != null) stReset2.Reset();
                        }
                        else
                        {
                            SetStatus(_running ? "运行中 - 未检测到锻炼进度条（搜索中...）" : "已暂停 - 未检测到锻炼进度条",
                                Color.FromArgb(255, 160, 80));
                            Thread.Sleep(50);
                            continue;
                        }
                    }

                    if (track.IsEmpty)
                    {
                        Thread.Sleep(30);
                        continue;
                    }

                    // Capture tiny strip around track (very fast, <0.5ms)
                    const int padX = 2;
                    const int padY = 2;
                    Rectangle capRect = new Rectangle(
                        Math.Max(0, track.X - padX),
                        Math.Max(0, track.Y - padY),
                        track.Width + padX * 2,
                        track.Height + padY * 2);

                    byte[] buf = cap.CaptureRect(capRect);
                    FrameDetection det = BarDetector.AnalyzeTrack(
                        buf, capRect.Width, capRect.Height,
                        track.X - capRect.X, track.Y - capRect.Y,
                        track.Width, track.Height);

                    // If bar disappeared while in auto mode, periodically try re-locating
                    if (!det.BarVisible)
                    {
                        hasSample = false;
                        pendingShot = false;

                        if (!_manualTrackMode && (now - lastLocateAttempt >= 1.0))
                        {
                            _requestRelocate = true;
                        }

                        SetStatus(_running ? "运行中 - 锻炼条暂未显示（等待进入锻炼...）" : "已暂停 - 锻炼条未显示",
                            Color.FromArgb(230, 175, 95));
                        UpdatePreviewIfDue(buf, capRect.Width, capRect.Height, det, -1, 0, now, ref lastPreviewUpdate);
                        Thread.Sleep(25);
                        continue;
                    }

                    bool ownWindowActive = (myHandle != IntPtr.Zero && NativeMethods.GetForegroundWindow() == myHandle);
                    bool barCanFire = _running && !(ownWindowActive && _triggerKeyMode == (int)TriggerKeyMode.LeftMouse);

                    BarFrameInput barInp = new BarFrameInput();
                    barInp.NowSec = now;
                    barInp.TrackWidth = track.Width;
                    barInp.BarVisible = det.BarVisible;
                    barInp.PointerFound = det.PointerFound;
                    barInp.PointerX = det.PointerX;
                    barInp.WhiteZoneFound = det.WhiteZoneFound;
                    barInp.WhiteLeft = det.WhiteLeft;
                    barInp.WhiteRight = det.WhiteRight;
                    barInp.WhiteCenter = det.WhiteCenter;
                    barInp.GoldZoneFound = det.GoldZoneFound;
                    barInp.GoldLeft = det.GoldLeft;
                    barInp.GoldRight = det.GoldRight;
                    barInp.GoldCenter = det.GoldCenter;
                    barInp.TargetMode = _targetZoneMode;
                    barInp.CanFire = barCanFire;

                    ITuningStrategy barStrat = _activeStrategy;
                    BarDecision bdec = barStrat.StepBar(barInp, _hotConfig);

                    // Evaluate pending shot outcome (HIT vs MISS) for rolling 100-shot hit rate
                    if (pendingShot && track.Width > 0)
                    {
                        double shotElapsedMs = (now - shotTime) * 1000.0;
                        double invW = 100.0 / track.Width;
                        bool hasZoneNow = det.WhiteZoneFound || det.GoldZoneFound;
                        double curC = det.WhiteZoneFound ? det.WhiteCenter : det.GoldCenter;
                        double curWPct = det.WhiteZoneFound ? ((det.WhiteRight - det.WhiteLeft) * invW) : 0.0;
                        double curAbsVel = Math.Abs(bdec.Velocity);
                        double ptrPct = det.PointerFound ? (det.PointerX * invW) : 50.0;

                        if (!hasZoneNow || Math.Abs(curC - shotTargetC) * invW > 3.5)
                        {
                            shotZoneCleared = true;
                            if (shotElapsedMs <= 115.0) shotClearedFast = true;
                            // If a new zone appeared at a different position with narrow width, combo definitely survived!
                            if (det.WhiteZoneFound && Math.Abs(curC - shotTargetC) * invW > 5.0 && curWPct >= 1.8 && curWPct <= shotWidthPct + 0.9)
                            {
                                shotNewNarrowZone = true;
                            }
                        }

                        // Ignore speed dips near walls (ptrPct < 12% or > 88%) and require sustained slow frames
                        bool awayFromWalls = (ptrPct >= 12.0 && ptrPct <= 88.0);
                        if (shotElapsedMs >= 90.0 && awayFromWalls && !shotNewNarrowZone &&
                            shotAbsVel > track.Width * 1.90 && curAbsVel > track.Width * 0.50 && curAbsVel < track.Width * 1.72)
                        {
                            shotSlowFrames++;
                        }
                        else if (curAbsVel >= track.Width * 1.80)
                        {
                            shotSlowFrames = 0;
                        }

                        bool speedCrashed = (shotSlowFrames >= 4);
                        bool widthReset = (shotElapsedMs >= 60.0 && det.WhiteZoneFound && curWPct > shotWidthPct + 2.5 && curWPct >= 6.5);

                        if (widthReset || speedCrashed)
                        {
                            RecordBarOutcome(false, now, widthReset ? "width_reset" : "speed_drop");
                            pendingShot = false;
                        }
                        else if (shotNewNarrowZone && shotElapsedMs >= 130.0)
                        {
                            RecordBarOutcome(true, now, "new_zone_ok");
                            pendingShot = false;
                        }
                        else if (shotElapsedMs >= 210.0)
                        {
                            bool isHit = shotZoneCleared && shotClearedFast;
                            RecordBarOutcome(isHit, now, isHit ? "tele_ok" : "no_tele");
                            pendingShot = false;
                        }
                    }

                    if (_running && det.PointerFound && track.Width > 0)
                    {
                        if (!hasSample || Math.Abs(det.PointerX - lastMovedX) >= 0.35)
                        {
                            double invW = 100.0 / track.Width;
                            _logger.WriteLine(string.Format(CultureInfo.InvariantCulture,
                                "BAR_FRM,{0:F1},{1:F2},{2:F1},{3:F2},{4:F2},{5:F2},{6:F2},{7:F2},wait={8}",
                                now * 1000.0, det.PointerX * invW, bdec.Velocity * invW, bdec.PredX * invW,
                                det.WhiteLeft * invW, det.WhiteRight * invW, det.WhiteCenter * invW, det.GoldCenter * invW, bdec.WaitingRearm ? 1 : 0));
                            hasSample = true;
                            lastMovedX = det.PointerX;
                        }
                    }

                    if (_running)
                    {
                        if (ownWindowActive && _triggerKeyMode == (int)TriggerKeyMode.LeftMouse)
                        {
                            SetStatus("运行中 - 请点击切回游戏画面（避免误点本窗口）", Color.FromArgb(255, 195, 70));
                        }
                        else
                        {
                            SetStatus("运行中 - 自动监测白条并提前触发 (按 F6 暂停)", Color.FromArgb(90, 235, 140));
                            if (bdec.Fire)
                            {
                                // If previous shot is still pending when a very rapid next fire occurs, finalize previous as HIT if cleared
                                if (pendingShot)
                                {
                                    RecordBarOutcome(shotZoneCleared && shotClearedFast, now, "next_fire");
                                    pendingShot = false;
                                }

                                if (track.Width > 0)
                                {
                                    double invW = 100.0 / track.Width;
                                    _logger.WriteLine(string.Format(CultureInfo.InvariantCulture,
                                        "BAR_FIRE,{0:F1},{1:F2},{2:F1},{3:F2},{4:F2},{5:F2},{6:F2},{7:F2},lead={8};{9}",
                                        now * 1000.0, det.PointerX * invW, bdec.Velocity * invW, bdec.PredX * invW,
                                        det.WhiteLeft * invW, det.WhiteRight * invW, det.WhiteCenter * invW, det.GoldCenter * invW,
                                        _hotConfig.BarLeadMs, bdec.DebugNote ?? ""));

                                    pendingShot = true;
                                    shotTime = now;
                                    shotTargetC = det.WhiteZoneFound ? det.WhiteCenter : det.GoldCenter;
                                    shotWidthPct = det.WhiteZoneFound ? ((det.WhiteRight - det.WhiteLeft) * invW) : 0.0;
                                    shotAbsVel = Math.Abs(bdec.Velocity);
                                    shotZoneCleared = false;
                                    shotClearedFast = false;
                                    shotNewNarrowZone = false;
                                    shotSlowFrames = 0;
                                }
                                _holdMs = _hotConfig.BarHoldMs;
                                FireAction();
                                Interlocked.Increment(ref _hitCount);
                                lock (_lockObj) { _lastHitFlash = DateTime.UtcNow; }
                            }
                        }
                    }
                    else
                    {
                        SetStatus("已暂停 - 已锁定进度条，按 F6 开始自动锻炼", Color.FromArgb(255, 210, 90));
                    }

                    // FPS calculation
                    frameCounter++;
                    double elapsedFps = now - fpsWindowStart;
                    if (elapsedFps >= 0.5)
                    {
                        double fps = frameCounter / elapsedFps;
                        lock (_lockObj) { _lastFps = fps; }
                        frameCounter = 0;
                        fpsWindowStart = now;
                    }

                    UpdatePreviewIfDue(buf, capRect.Width, capRect.Height, det, bdec.PredX, bdec.Velocity, now, ref lastPreviewUpdate);

                    // Short sleep (1ms with timeBeginPeriod(1) => ~250-500 FPS, ultra-low CPU & latency)
                    Thread.Sleep(_running ? 1 : 12);
                }
                }
                finally
                {
                    if (isHoldingE)
                    {
                        NativeMethods.KeyUpScan(NativeMethods.VK_E);
                    }
                    if (isHoldingLeft)
                    {
                        NativeMethods.MouseLeftUp();
                    }
                }
            }
        }

        private string GetTapPatternShortName()
        {
            switch ((TapPatternMode)_tapPatternMode)
            {
                case TapPatternMode.TapW: return "连按 W";
                case TapPatternMode.AlternateWS: return "交替 W/S";
                case TapPatternMode.TapE: return "连按 E";
                case TapPatternMode.HoldE: return "长按 E";
                case TapPatternMode.TapLeftMouse: return "连按左键";
                case TapPatternMode.TapSpace: return "连按空格";
                case TapPatternMode.TapF: return "连按 F";
                default: return "连按 W";
            }
        }

        private string FireTreadmillTap(int holdMs, ref bool altToggleS)
        {
            switch ((TapPatternMode)_tapPatternMode)
            {
                case TapPatternMode.TapW:
                    NativeMethods.PressScanKey(NativeMethods.VK_W, holdMs);
                    return "W";
                case TapPatternMode.AlternateWS:
                    if (!altToggleS)
                    {
                        altToggleS = true;
                        NativeMethods.PressScanKey(NativeMethods.VK_W, holdMs);
                        return "W/S -> W";
                    }
                    else
                    {
                        altToggleS = false;
                        NativeMethods.PressScanKey(NativeMethods.VK_S, holdMs);
                        return "W/S -> S";
                    }
                case TapPatternMode.TapE:
                    NativeMethods.PressScanKey(NativeMethods.VK_E, holdMs);
                    return "E";
                case TapPatternMode.TapLeftMouse:
                    NativeMethods.ClickLeftMouse(holdMs);
                    return "鼠标左键";
                case TapPatternMode.TapSpace:
                    NativeMethods.PressScanKey(0x20, holdMs);
                    return "空格";
                case TapPatternMode.TapF:
                    NativeMethods.PressScanKey(NativeMethods.VK_F, holdMs);
                    return "F";
                default:
                    NativeMethods.PressScanKey(NativeMethods.VK_W, holdMs);
                    return "W";
            }
        }

        private void FireAction()
        {
            int hold = _holdMs;
            switch ((TriggerKeyMode)_triggerKeyMode)
            {
                case TriggerKeyMode.LeftMouse:
                    NativeMethods.ClickLeftMouseAsync(hold);
                    break;
                case TriggerKeyMode.SpaceKey:
                    NativeMethods.PressScanKeyAsync(0x20, hold); // VK_SPACE
                    break;
                case TriggerKeyMode.KeyE:
                    NativeMethods.PressScanKeyAsync(0x45, hold); // 'E'
                    break;
                case TriggerKeyMode.KeyF:
                    NativeMethods.PressScanKeyAsync(0x46, hold); // 'F'
                    break;
            }
        }

        private void RecordBarOutcome(bool isHit, double nowSec, string reason)
        {
            double pct;
            int cnt, hits, streak;
            lock (_lockObj)
            {
                if (_recent100Count < 100)
                {
                    _recent100[_recent100Head] = isHit;
                    if (isHit) _recent100Hits++;
                    _recent100Head = (_recent100Head + 1) % 100;
                    _recent100Count++;
                }
                else
                {
                    if (_recent100[_recent100Head]) _recent100Hits--;
                    _recent100[_recent100Head] = isHit;
                    if (isHit) _recent100Hits++;
                    _recent100Head = (_recent100Head + 1) % 100;
                }

                if (isHit)
                {
                    _curStreak++;
                    if (_curStreak > _bestStreak) _bestStreak = _curStreak;
                }
                else
                {
                    _curStreak = 0;
                }

                cnt = _recent100Count;
                hits = _recent100Hits;
                streak = _curStreak;
                pct = cnt > 0 ? (hits * 100.0 / cnt) : 0.0;
            }

            _logger.WriteLine(string.Format(CultureInfo.InvariantCulture,
                "BAR_RESULT,{0:F1},{1},rate100={2:F1}%({3}/{4}),streak={5},reason={6}",
                nowSec * 1000.0, isHit ? "HIT" : "MISS", pct, hits, cnt, streak, reason));
        }

        private void SetStatus(string text, Color color)
        {
            lock (_lockObj)
            {
                _statusText = text;
                _statusColor = color;
            }
        }

        private void UpdatePreviewIfDue(
            byte[] bgra, int w, int h,
            FrameDetection det, double predX, double velocity,
            double now, ref double lastUpdate)
        {
            if (now - lastUpdate < 0.033) return;
            lastUpdate = now;

            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppRgb);
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
            try
            {
                int srcStride = w * 4;
                if (bd.Stride == srcStride)
                {
                    Marshal.Copy(bgra, 0, bd.Scan0, bgra.Length);
                }
                else
                {
                    for (int y = 0; y < h; y++)
                    {
                        Marshal.Copy(bgra, y * srcStride, IntPtr.Add(bd.Scan0, y * bd.Stride), srcStride);
                    }
                }
            }
            finally
            {
                bmp.UnlockBits(bd);
            }

            lock (_lockObj)
            {
                if (_previewBitmap != null) _previewBitmap.Dispose();
                _previewBitmap = bmp;
                _lastDetection = det;
                _lastPredX = predX;
                _lastVelocity = velocity;
            }
        }

        private void UpdatePanPreviewIfDue(
            byte[] bgra, int w, int h,
            PanningDetection pdet, double predX, double velocity,
            double now, ref double lastUpdate)
        {
            if (now - lastUpdate < 0.033) return;
            lastUpdate = now;

            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppRgb);
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
            try
            {
                int srcStride = w * 4;
                if (bd.Stride == srcStride)
                {
                    Marshal.Copy(bgra, 0, bd.Scan0, bgra.Length);
                }
                else
                {
                    for (int y = 0; y < h; y++)
                    {
                        Marshal.Copy(bgra, y * srcStride, IntPtr.Add(bd.Scan0, y * bd.Stride), srcStride);
                    }
                }
            }
            finally
            {
                bmp.UnlockBits(bd);
            }

            lock (_lockObj)
            {
                if (_previewBitmap != null) _previewBitmap.Dispose();
                _previewBitmap = bmp;
                _lastPanDetection = pdet;
                _lastPredX = predX;
                _lastVelocity = velocity;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _exiting = true;
            if (_uiTimer != null) _uiTimer.Stop();
            if (_workerThread != null && _workerThread.IsAlive)
            {
                _workerThread.Join(500);
            }
            lock (_lockObj)
            {
                if (_previewBitmap != null)
                {
                    _previewBitmap.Dispose();
                    _previewBitmap = null;
                }
            }
            if (_logger != null) _logger.Dispose();
            NativeMethods.timeEndPeriod(1);
            base.OnFormClosing(e);
        }
    }

    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            NativeMethods.EnableDpiAwareness();

            if (args.Length >= 2 && string.Equals(args[0], "--test-image", StringComparison.OrdinalIgnoreCase))
            {
                string inputPath = args[1];
                string outputPath = args.Length >= 3 ? args[2] : null;
                return RunImageSelfTest(inputPath, outputPath);
            }

            if (args.Length >= 2 && string.Equals(args[0], "--test-panning", StringComparison.OrdinalIgnoreCase))
            {
                string inputPath = args[1];
                string outputPath = args.Length >= 3 ? args[2] : null;
                return RunPanningSelfTest(inputPath, outputPath);
            }

            if (args.Length >= 1 && string.Equals(args[0], "--test-hotreload", StringComparison.OrdinalIgnoreCase))
            {
                string dir = args.Length >= 2 ? args[1] : AppDomain.CurrentDomain.BaseDirectory;
                HotConfig cfg = new HotConfig();
                bool cfgOk = cfg.LoadFromIni(Path.Combine(dir, "config.ini"));
                StrategyHotReloader rel = new StrategyHotReloader(Path.Combine(dir, "Strategy.cs"), Path.Combine(dir, "strategy_error.log"));
                ITuningStrategy strat;
                bool stratOk = rel.TryReloadIfChanged(out strat);
                Console.WriteLine(string.Format("HotConfig OK={0} barLead={1} barWin={2} panEdge={3}", cfgOk, cfg.BarLeadMs, cfg.BarVelWindowFrames, cfg.PanEdgePct));
                Console.WriteLine(string.Format("Strategy OK={0} Version={1} Error={2}", stratOk, strat != null ? strat.Version : "NULL", rel.LastError ?? "none"));
                return (cfgOk && stratOk && strat != null) ? 0 : 1;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }

        private static int RunImageSelfTest(string inputPath, string outputPath)
        {
            if (!File.Exists(inputPath))
            {
                Console.Error.WriteLine("File not found: " + inputPath);
                return 2;
            }

            using (Bitmap src = new Bitmap(inputPath))
            using (Bitmap img = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(img))
                {
                    g.DrawImage(src, 0, 0, src.Width, src.Height);
                }

                int sx = (int)(img.Width * 0.18);
                int sy = (int)(img.Height * 0.65);
                int sw = (int)(img.Width * 0.64);
                int sh = (int)(img.Height * 0.33);
                Rectangle searchRect = new Rectangle(sx, sy, sw, sh);

                byte[] searchBgra = ExtractBgra(img, searchRect);
                Rectangle foundLocal = BarDetector.LocateTrack(searchBgra, sw, sh, img.Width, img.Height);

                if (foundLocal.IsEmpty)
                {
                    Console.WriteLine("FAIL: Track not found!");
                    return 1;
                }

                Rectangle track = new Rectangle(
                    searchRect.X + foundLocal.X,
                    searchRect.Y + foundLocal.Y,
                    foundLocal.Width,
                    foundLocal.Height);

                const int pad = 2;
                Rectangle capRect = new Rectangle(track.X - pad, track.Y - pad, track.Width + pad * 2, track.Height + pad * 2);
                byte[] stripBgra = ExtractBgra(img, capRect);
                FrameDetection det = BarDetector.AnalyzeTrack(stripBgra, capRect.Width, capRect.Height, pad, pad, track.Width, track.Height);

                Console.WriteLine(string.Format("Image: {0}x{1}", img.Width, img.Height));
                Console.WriteLine(string.Format("Track: X={0}, Y={1}, W={2}, H={3} (DarkRatio={4:F2})", track.X, track.Y, track.Width, track.Height, det.DarkRatio));
                Console.WriteLine(string.Format("Pointer: Found={0}, LocalX={1:F2}, ScreenX={2:F2}, HalfW={3:F2}", det.PointerFound, det.PointerX, track.X + det.PointerX, det.PointerHalfW));
                Console.WriteLine(string.Format("WhiteCore: Found={0}, Local=[{1:F1}..{2:F1}] Center={3:F1}, ScreenCenter={4:F1}", det.WhiteZoneFound, det.WhiteLeft, det.WhiteRight, det.WhiteCenter, track.X + det.WhiteCenter));
                Console.WriteLine(string.Format("GoldZone: Found={0}, Local=[{1:F1}..{2:F1}] Center={3:F1}, ScreenCenter={4:F1}", det.GoldZoneFound, det.GoldLeft, det.GoldRight, det.GoldCenter, track.X + det.GoldCenter));

                if (!string.IsNullOrEmpty(outputPath))
                {
                    int cropX = Math.Max(0, track.X - 35);
                    int cropY = Math.Max(0, track.Y - 35);
                    int cropW = Math.Min(img.Width - cropX, track.Width + 70);
                    int cropH = Math.Min(img.Height - cropY, track.Height + 70);
                    Rectangle cropR = new Rectangle(cropX, cropY, cropW, cropH);

                    using (Bitmap vis = img.Clone(cropR, PixelFormat.Format32bppArgb))
                    using (Graphics vg = Graphics.FromImage(vis))
                    {
                        int ox = track.X - cropX;
                        int oy = track.Y - cropY;
                        using (Pen pTrack = new Pen(Color.Lime, 1f))
                            vg.DrawRectangle(pTrack, ox, oy, track.Width, track.Height);

                        if (det.GoldZoneFound)
                        {
                            using (Pen pGold = new Pen(Color.Yellow, 2f))
                            {
                                vg.DrawLine(pGold, (float)(ox + det.GoldLeft), oy - 3, (float)(ox + det.GoldRight), oy - 3);
                                vg.DrawLine(pGold, (float)(ox + det.GoldLeft), oy + track.Height + 3, (float)(ox + det.GoldRight), oy + track.Height + 3);
                            }
                        }
                        if (det.WhiteZoneFound)
                        {
                            using (Pen pWhite = new Pen(Color.Cyan, 2f))
                                vg.DrawRectangle(pWhite, (float)(ox + det.WhiteLeft), oy + 1, (float)(det.WhiteRight - det.WhiteLeft), track.Height - 2);
                        }
                        if (det.PointerFound)
                        {
                            using (Pen pPtr = new Pen(Color.Red, 2f))
                                vg.DrawLine(pPtr, (float)(ox + det.PointerX), oy - 14, (float)(ox + det.PointerX), oy + track.Height + 14);
                        }
                        vis.Save(outputPath, ImageFormat.Png);
                        Console.WriteLine("Saved annotated verification image: " + outputPath);
                    }
                }

                return (det.BarVisible && det.PointerFound && det.WhiteZoneFound && det.GoldZoneFound) ? 0 : 1;
            }
        }

        private static int RunPanningSelfTest(string inputPath, string outputPath)
        {
            if (!File.Exists(inputPath))
            {
                Console.Error.WriteLine("File not found: " + inputPath);
                return 2;
            }

            using (Bitmap src = new Bitmap(inputPath))
            using (Bitmap img = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(img))
                {
                    g.DrawImage(src, 0, 0, src.Width, src.Height);
                }

                int sx = (int)(img.Width * 0.18);
                int sy = (int)(img.Height * 0.62);
                int sw = (int)(img.Width * 0.64);
                int sh = (int)(img.Height * 0.35);
                Rectangle searchRect = new Rectangle(sx, sy, sw, sh);

                byte[] searchBgra = ExtractBgra(img, searchRect);
                Rectangle foundLocal = BarDetector.LocateTrack(searchBgra, sw, sh, img.Width, img.Height, true);

                if (foundLocal.IsEmpty)
                {
                    Console.WriteLine("FAIL: Panning track not found!");
                    return 1;
                }

                Rectangle track = new Rectangle(
                    searchRect.X + foundLocal.X,
                    searchRect.Y + foundLocal.Y,
                    foundLocal.Width,
                    foundLocal.Height);

                const int pad = 2;
                Rectangle capRect = new Rectangle(track.X - pad, track.Y - pad, track.Width + pad * 2, track.Height + pad * 2);
                byte[] stripBgra = ExtractBgra(img, capRect);
                PanningDetection det = BarDetector.AnalyzePanningTrack(stripBgra, capRect.Width, capRect.Height, pad, pad, track.Width, track.Height);

                Console.WriteLine(string.Format("Image: {0}x{1}", img.Width, img.Height));
                Console.WriteLine(string.Format("PanTrack: X={0}, Y={1}, W={2}, H={3} (DarkRatio={4:F2})", track.X, track.Y, track.Width, track.Height, det.DarkRatio));
                Console.WriteLine(string.Format("Water: Found={0}, Local=[{1:F1}..{2:F1}] Center={3:F2}, ScreenCenter={4:F2}, Pixels={5}",
                    det.WaterFound, det.WaterLeft, det.WaterRight, det.WaterX, track.X + det.WaterX, det.WaterPixels));

                if (!string.IsNullOrEmpty(outputPath))
                {
                    int cropX = Math.Max(0, track.X - 45);
                    int cropY = Math.Max(0, track.Y - 35);
                    int cropW = Math.Min(img.Width - cropX, track.Width + 90);
                    int cropH = Math.Min(img.Height - cropY, track.Height + 70);
                    Rectangle cropR = new Rectangle(cropX, cropY, cropW, cropH);

                    using (Bitmap vis = img.Clone(cropR, PixelFormat.Format32bppArgb))
                    using (Graphics vg = Graphics.FromImage(vis))
                    {
                        int ox = track.X - cropX;
                        int oy = track.Y - cropY;
                        using (Pen pTrack = new Pen(Color.Lime, 1f))
                            vg.DrawRectangle(pTrack, ox, oy, track.Width, track.Height);

                        float lt = (float)(ox + track.Width * 0.11);
                        float rt = (float)(ox + track.Width * 0.89);
                        using (Pen pTrig = new Pen(Color.Gold, 2f))
                        {
                            vg.DrawLine(pTrig, lt, oy - 6, lt, oy + track.Height + 6);
                            vg.DrawLine(pTrig, rt, oy - 6, rt, oy + track.Height + 6);
                        }
                        if (det.WaterFound)
                        {
                            using (Pen pWater = new Pen(Color.Cyan, 2f))
                                vg.DrawLine(pWater, (float)(ox + det.WaterX), oy - 12, (float)(ox + det.WaterX), oy + track.Height + 12);
                        }
                        vis.Save(outputPath, ImageFormat.Png);
                        Console.WriteLine("Saved panning verification image: " + outputPath);
                    }
                }

                return (det.BarVisible && det.WaterFound) ? 0 : 1;
            }
        }

        private static byte[] ExtractBgra(Bitmap bmp, Rectangle rect)
        {
            BitmapData bd = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                byte[] buf = new byte[rect.Width * rect.Height * 4];
                int dstStride = rect.Width * 4;
                if (bd.Stride == dstStride)
                {
                    Marshal.Copy(bd.Scan0, buf, 0, buf.Length);
                }
                else
                {
                    for (int y = 0; y < rect.Height; y++)
                    {
                        Marshal.Copy(IntPtr.Add(bd.Scan0, y * bd.Stride), buf, y * dstStride, dstStride);
                    }
                }
                return buf;
            }
            finally
            {
                bmp.UnlockBits(bd);
            }
        }
    }
}
