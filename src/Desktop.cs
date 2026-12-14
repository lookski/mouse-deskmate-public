using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace MouseDeskmate
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct PixelPoint
    {
        public int X, Y;
        public PixelPoint(int x, int y) { X = x; Y = y; }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PixelRect
    {
        public int Left, Top, Right, Bottom;
        public PixelRect(int l, int t, int r, int b) { Left = l; Top = t; Right = r; Bottom = b; }
        public int Width { get { return Right - Left; } }
        public int Height { get { return Bottom - Top; } }
    }

    // Keep all drag and docking math in native pixels, including negative monitor origins.
    internal static class Desktop
    {
        private const int ExStyle = -20, ExTransparent = 0x20, ExLayered = 0x80000, ExNoActivate = 0x08000000, ExToolWindow = 0x80;
        private const uint NoMove = 0x0002, NoSize = 0x0001, NoZOrder = 0x0004, NoActivate = 0x0010, FrameChanged = 0x0020;
        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo { public int Size; public PixelRect Bounds, Work; public uint Flags; }

        [DllImport("user32.dll")] private static extern bool GetCursorPos(out PixelPoint point);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out PixelRect rect);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(PixelPoint point, uint flags);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] private static extern int SetWindowLong(IntPtr hwnd, int index, int value);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern IntPtr WindowFromPoint(PixelPoint point);
        [DllImport("user32.dll")] internal static extern bool DestroyIcon(IntPtr icon);

        internal static IntPtr Handle(Window window) { return new WindowInteropHelper(window).Handle; }
        internal static PixelPoint Pointer() { PixelPoint p; GetCursorPos(out p); return p; }
        internal static PixelRect Bounds(IntPtr hwnd) { PixelRect r; GetWindowRect(hwnd, out r); return r; }
        internal static void Move(IntPtr hwnd, PixelPoint p) { SetWindowPos(hwnd, IntPtr.Zero, p.X, p.Y, 0, 0, NoSize | NoZOrder | NoActivate); }

        internal static int Dp(IntPtr hwnd, int value)
        {
            try { uint dpi = GetDpiForWindow(hwnd); return (int)Math.Round(value * (dpi == 0 ? 96 : dpi) / 96.0); }
            catch (EntryPointNotFoundException) { return value; }
        }

        internal static bool PassThrough(IntPtr hwnd, bool on)
        {
            int style = GetWindowLong(hwnd, ExStyle) | ExNoActivate | ExToolWindow;
            SetWindowLong(hwnd, ExStyle, on ? (style | ExTransparent) : (style & ~ExTransparent));
            SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, NoMove | NoSize | NoZOrder | NoActivate | FrameChanged);
            int actual = GetWindowLong(hwnd, ExStyle);
            return (actual & ExLayered) != 0 && ((actual & ExTransparent) != 0) == on;
        }

        private static PixelRect WorkArea(IntPtr monitor)
        {
            var info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
            if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info)) return info.Work;
            var r = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
            return new PixelRect(r.Left, r.Top, r.Right, r.Bottom);
        }
        internal static PixelRect WorkAreaFor(IntPtr hwnd) { return WorkArea(MonitorFromWindow(hwnd, 2)); }

        internal static PixelPoint Fit(PixelRect w, int width, int height, PixelPoint p, int snap)
        {
            int right = Math.Max(w.Left, w.Right - width), bottom = Math.Max(w.Top, w.Bottom - height);
            int x = Math.Max(w.Left, Math.Min(right, p.X)), y = Math.Max(w.Top, Math.Min(bottom, p.Y));
            if (x - w.Left <= snap && x - w.Left <= right - x) x = w.Left;
            else if (right - x <= snap) x = right;
            if (y - w.Top <= snap && y - w.Top <= bottom - y) y = w.Top;
            else if (bottom - y <= snap) y = bottom;
            return new PixelPoint(x, y);
        }

        internal static void Place(IntPtr hwnd, int? x, int? y)
        {
            bool saved = x.HasValue && y.HasValue;
            var work = WorkArea(MonitorFromPoint(saved ? new PixelPoint(x.Value, y.Value) : Pointer(), 2));
            for (int i = 0; i < 2; i++)
            {
                var size = Bounds(hwnd);
                var point = saved ? new PixelPoint(x.Value, y.Value) : new PixelPoint(work.Right - size.Width - Dp(hwnd, 12), work.Bottom - size.Height - Dp(hwnd, 8));
                Move(hwnd, Fit(work, size.Width, size.Height, point, 0));
            }
        }

        internal static void KeepVisible(IntPtr hwnd, bool snap)
        {
            var r = Bounds(hwnd);
            var work = snap ? WorkArea(MonitorFromPoint(Pointer(), 2)) : WorkAreaFor(hwnd);
            Move(hwnd, Fit(work, r.Width, r.Height, new PixelPoint(r.Left, r.Top), snap ? Dp(hwnd, 24) : 0));
        }

        internal static void Beside(IntPtr panel, IntPtr pet)
        {
            var a = Bounds(pet);
            var w = WorkAreaFor(pet);
            for (int i = 0; i < 2; i++)
            {
                var b = Bounds(panel);
                int gap = Dp(pet, 7), x = a.Right - b.Width, y = a.Top - b.Height - gap;
                if (y < w.Top)
                {
                    if (a.Bottom + b.Height + gap <= w.Bottom) y = a.Bottom + gap;
                    else { x = a.Left - b.Width - gap >= w.Left ? a.Left - b.Width - gap : a.Right + gap; y = a.Bottom - b.Height; }
                }
                Move(panel, Fit(w, b.Width, b.Height, new PixelPoint(x, y), 0));
            }
        }
    }
}
