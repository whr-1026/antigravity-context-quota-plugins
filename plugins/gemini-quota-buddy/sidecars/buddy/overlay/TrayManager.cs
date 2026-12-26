using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GeminiQuotaBuddy
{
    public class TrayManager : IDisposable
    {
        public event Action TogglePopoverRequested;
        public event Action HeadpatRequested;
        public event Action ToggleThemeRequested;
        public event Action ResetPositionRequested;
        public event Action ToggleVisibilityRequested;
        public event Action RefreshRequested;
        public event Action ExitRequested;

        private readonly NotifyIcon _notifyIcon;
        private readonly Icon _icon;
        private readonly ToolStripMenuItem _visItem;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        public TrayManager()
        {
            _icon = CreateCatSparkleIcon();
            _notifyIcon = new NotifyIcon();
            _notifyIcon.Icon = _icon;
            _notifyIcon.Text = "Gemini 猫娘额度伙伴 (Antigravity)";
            _notifyIcon.Visible = true;

            ContextMenuStrip menu = new ContextMenuStrip();

            ToolStripMenuItem mPop = new ToolStripMenuItem("展开 / 收起双池完整额度面板");
            mPop.Click += delegate { if (TogglePopoverRequested != null) TogglePopoverRequested(); };
            menu.Items.Add(mPop);

            ToolStripMenuItem mPat = new ToolStripMenuItem("摸摸头 · 触发开心彩蛋 ♥");
            mPat.Click += delegate { if (HeadpatRequested != null) HeadpatRequested(); };
            menu.Items.Add(mPat);

            ToolStripMenuItem mTheme = new ToolStripMenuItem("切换面板深色 / 浅色玻璃");
            mTheme.Click += delegate { if (ToggleThemeRequested != null) ToggleThemeRequested(); };
            menu.Items.Add(mTheme);

            ToolStripMenuItem mReset = new ToolStripMenuItem("重置到输入框右上角");
            mReset.Click += delegate { if (ResetPositionRequested != null) ResetPositionRequested(); };
            menu.Items.Add(mReset);

            _visItem = new ToolStripMenuItem("隐藏 Gemini 猫娘");
            _visItem.Click += delegate { if (ToggleVisibilityRequested != null) ToggleVisibilityRequested(); };
            menu.Items.Add(_visItem);

            ToolStripMenuItem mRef = new ToolStripMenuItem("立即刷新官方配额");
            mRef.Click += delegate { if (RefreshRequested != null) RefreshRequested(); };
            menu.Items.Add(mRef);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem mExit = new ToolStripMenuItem("退出 Gemini 猫娘伙伴");
            mExit.Click += delegate { if (ExitRequested != null) ExitRequested(); };
            menu.Items.Add(mExit);

            _notifyIcon.ContextMenuStrip = menu;
            _notifyIcon.MouseClick += delegate (object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left && TogglePopoverRequested != null) TogglePopoverRequested();
            };
        }

        public void SetHiddenState(bool hidden)
        {
            _visItem.Text = hidden ? "显示 Gemini 猫娘" : "隐藏 Gemini 猫娘";
        }

        private static Icon CreateCatSparkleIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using (GraphicsPath bg = RoundedRect(1, 1, 30, 30, 9))
                using (LinearGradientBrush br = new LinearGradientBrush(new Point(0, 0), new Point(32, 32), Color.FromArgb(245, 58, 40, 68), Color.FromArgb(245, 29, 21, 38)))
                using (Pen pen = new Pen(Color.FromArgb(170, 216, 180, 254), 1.4f))
                {
                    g.FillPath(br, bg);
                    g.DrawPath(pen, bg);
                }

                // Pink left eye + gold right eye + sparkle
                using (SolidBrush pink = new SolidBrush(Color.FromArgb(255, 244, 114, 182)))
                using (SolidBrush gold = new SolidBrush(Color.FromArgb(255, 251, 191, 36)))
                using (SolidBrush cyan = new SolidBrush(Color.FromArgb(255, 125, 211, 252)))
                {
                    g.FillEllipse(pink, 7, 13, 6, 6);
                    g.FillEllipse(gold, 19, 13, 6, 6);
                    PointF[] star = { new PointF(16, 4), new PointF(17.5f, 8.5f), new PointF(22, 10), new PointF(17.5f, 11.5f), new PointF(16, 16), new PointF(14.5f, 11.5f), new PointF(10, 10), new PointF(14.5f, 8.5f) };
                    g.FillPolygon(cyan, star);
                }

                IntPtr h = bmp.GetHicon();
                try { return (Icon)Icon.FromHandle(h).Clone(); }
                finally { DestroyIcon(h); }
            }
        }

        private static GraphicsPath RoundedRect(float x, float y, float w, float h, float r)
        {
            GraphicsPath p = new GraphicsPath();
            float d = r * 2;
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public void Dispose()
        {
            try { _notifyIcon.Visible = false; _notifyIcon.Dispose(); } catch { }
            try { if (_icon != null) _icon.Dispose(); } catch { }
        }
    }
}
