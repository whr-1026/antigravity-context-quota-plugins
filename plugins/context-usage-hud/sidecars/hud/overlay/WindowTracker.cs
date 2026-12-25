using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;

namespace ContextUsageHud
{
    public struct TargetWindowInfo
    {
        public bool Found;
        public bool VisibleToUser;
        public IntPtr Handle;
        public string Title;
        public double LeftDip;
        public double TopDip;
        public double RightDip;
        public double BottomDip;
        public double WidthDip;
        public double HeightDip;
        public double DpiScale;
    }

    public static class WindowTracker
    {
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

        public static void EnablePerMonitorDpi()
        {
            try
            {
                // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = -4
                SetProcessDpiAwarenessContext(new IntPtr(-4));
            }
            catch { }
        }

        public static void ApplyOverlayWindowStyles(Window window, bool noActivate)
        {
            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;
            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            exStyle |= WS_EX_TOOLWINDOW;
            if (noActivate) exStyle |= WS_EX_NOACTIVATE;
            SetWindowLong(hwnd, GWL_EXSTYLE, exStyle);
        }

        public static bool IsProcessAlive(int pid)
        {
            if (pid <= 0) return true;
            try
            {
                Process p = Process.GetProcessById(pid);
                return !p.HasExited;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsAntigravityProcess(uint pid)
        {
            try
            {
                Process p = Process.GetProcessById((int)pid);
                string name = p.ProcessName ?? "";
                return name.Equals("Antigravity", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static string ReadTitle(IntPtr hWnd)
        {
            StringBuilder sb = new StringBuilder(512);
            int len = GetWindowText(hWnd, sb, sb.Capacity);
            return len > 0 ? sb.ToString() : "";
        }

        private static double GetScale(IntPtr hWnd)
        {
            try
            {
                uint dpi = GetDpiForWindow(hWnd);
                if (dpi >= 72 && dpi <= 480) return dpi / 96.0;
            }
            catch { }
            return 1.0;
        }

        private static bool GetAccurateRect(IntPtr hWnd, out RECT rect)
        {
            rect = new RECT();
            try
            {
                int hr = DwmGetWindowAttribute(hWnd, DWMWA_EXTENDED_FRAME_BOUNDS, out rect, Marshal.SizeOf(typeof(RECT)));
                if (hr == 0 && (rect.Right - rect.Left) > 0 && (rect.Bottom - rect.Top) > 0)
                {
                    return true;
                }
            }
            catch { }
            return GetWindowRect(hWnd, out rect);
        }

        public static TargetWindowInfo FindAntigravityWindow(IntPtr pillHwnd, IntPtr popoverHwnd)
        {
            TargetWindowInfo result = new TargetWindowInfo();
            IntPtr fg = GetForegroundWindow();
            IntPtr bestHwnd = IntPtr.Zero;
            int bestArea = 0;

            uint fgPid = 0;
            if (fg != IntPtr.Zero) GetWindowThreadProcessId(fg, out fgPid);
            bool ownForeground = (fg != IntPtr.Zero && (fg == pillHwnd || fg == popoverHwnd));

            // Fast path: if foreground window itself is Antigravity, prefer it immediately
            if (fg != IntPtr.Zero && fgPid != 0 && IsAntigravityProcess(fgPid) && IsWindowVisible(fg) && !IsIconic(fg))
            {
                RECT fgRect;
                if (GetAccurateRect(fg, out fgRect) && (fgRect.Right - fgRect.Left) >= 400 && (fgRect.Bottom - fgRect.Top) >= 300)
                {
                    bestHwnd = fg;
                }
            }

            if (bestHwnd == IntPtr.Zero)
            {
                EnumWindows(delegate (IntPtr hWnd, IntPtr lParam)
                {
                    if (!IsWindowVisible(hWnd) || IsIconic(hWnd)) return true;
                    uint pid;
                    GetWindowThreadProcessId(hWnd, out pid);
                    if (pid == 0 || !IsAntigravityProcess(pid)) return true;

                    RECT r;
                    if (!GetAccurateRect(hWnd, out r)) return true;
                    int w = r.Right - r.Left;
                    int h = r.Bottom - r.Top;
                    if (w < 400 || h < 300) return true;

                    string title = ReadTitle(hWnd);
                    if (string.IsNullOrEmpty(title)) return true;

                    int area = w * h;
                    if (area > bestArea)
                    {
                        bestArea = area;
                        bestHwnd = hWnd;
                    }
                    return true;
                }, IntPtr.Zero);
            }

            if (bestHwnd == IntPtr.Zero) return result;

            RECT finalRect;
            if (!GetAccurateRect(bestHwnd, out finalRect)) return result;

            double scale = GetScale(bestHwnd);
            result.Found = true;
            result.Handle = bestHwnd;
            result.Title = ReadTitle(bestHwnd);
            result.DpiScale = scale;
            result.LeftDip = finalRect.Left / scale;
            result.TopDip = finalRect.Top / scale;
            result.RightDip = finalRect.Right / scale;
            result.BottomDip = finalRect.Bottom / scale;
            result.WidthDip = (finalRect.Right - finalRect.Left) / scale;
            result.HeightDip = (finalRect.Bottom - finalRect.Top) / scale;
            result.VisibleToUser = (fg == bestHwnd) || ownForeground;
            return result;
        }
    }
}
