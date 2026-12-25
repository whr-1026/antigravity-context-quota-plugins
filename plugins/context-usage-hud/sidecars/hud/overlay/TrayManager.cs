using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ContextUsageHud
{
    public class TrayManager : IDisposable
    {
        public event Action TogglePopoverRequested;
        public event Action ToggleWindowModeRequested;
        public event Action ToggleThemeRequested;
        public event Action ResetPositionRequested;
        public event Action ToggleVisibilityRequested;
        public event Action RefreshRequested;
        public event Action ExitRequested;

        private readonly NotifyIcon _notifyIcon;
        private readonly Icon _icon;
        private readonly ToolStripMenuItem _visibilityItem;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        public TrayManager()
        {
            _icon = CreateDualRingIcon();
            _notifyIcon = new NotifyIcon();
            _notifyIcon.Icon = _icon;
            _notifyIcon.Text = "Context & Usage HUD (Antigravity)";
            _notifyIcon.Visible = true;

            ContextMenuStrip menu = new ContextMenuStrip();

            ToolStripMenuItem mPop = new ToolStripMenuItem("展开 / 收起详情浮层");
            mPop.Click += delegate { if (TogglePopoverRequested != null) TogglePopoverRequested(); };
            menu.Items.Add(mPop);

            ToolStripMenuItem mWin = new ToolStripMenuItem("切换 5h / 7d 用量周期");
            mWin.Click += delegate { if (ToggleWindowModeRequested != null) ToggleWindowModeRequested(); };
            menu.Items.Add(mWin);

            ToolStripMenuItem mTheme = new ToolStripMenuItem("切换深色 / 浅色玻璃主题");
            mTheme.Click += delegate { if (ToggleThemeRequested != null) ToggleThemeRequested(); };
            menu.Items.Add(mTheme);

            ToolStripMenuItem mReset = new ToolStripMenuItem("重置顶栏胶囊位置");
            mReset.Click += delegate { if (ResetPositionRequested != null) ResetPositionRequested(); };
            menu.Items.Add(mReset);

            _visibilityItem = new ToolStripMenuItem("隐藏悬浮胶囊");
            _visibilityItem.Click += delegate { if (ToggleVisibilityRequested != null) ToggleVisibilityRequested(); };
            menu.Items.Add(_visibilityItem);

            ToolStripMenuItem mRefresh = new ToolStripMenuItem("立即刷新数据与 agy 配额");
            mRefresh.Click += delegate { if (RefreshRequested != null) RefreshRequested(); };
            menu.Items.Add(mRefresh);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem mExit = new ToolStripMenuItem("退出悬浮胶囊");
            mExit.Click += delegate { if (ExitRequested != null) ExitRequested(); };
            menu.Items.Add(mExit);

            _notifyIcon.ContextMenuStrip = menu;
            _notifyIcon.MouseClick += delegate (object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left && TogglePopoverRequested != null)
                {
                    TogglePopoverRequested();
                }
            };
        }

        public void SetHiddenState(bool hidden)
        {
            _visibilityItem.Text = hidden ? "显示悬浮胶囊" : "隐藏悬浮胶囊";
        }

        private static Icon CreateDualRingIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                // Dark rose glass badge background
                using (GraphicsPath bg = RoundedRect(1, 1, 30, 30, 8))
                using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                    new Point(0, 0), new Point(32, 32),
                    Color.FromArgb(245, 52, 39, 41),
                    Color.FromArgb(245, 31, 23, 25)))
                using (Pen borderPen = new Pen(Color.FromArgb(145, 242, 196, 207), 1.3f))
                {
                    g.FillPath(bgBrush, bg);
                    g.DrawPath(borderPen, bg);
                }

                // Left context ring (cyan -> lilac)
                using (Pen track = new Pen(Color.FromArgb(45, 255, 255, 255), 2.4f))
                using (Pen arc1 = new Pen(Color.FromArgb(255, 125, 211, 252), 2.6f))
                {
                    arc1.StartCap = LineCap.Round;
                    arc1.EndCap = LineCap.Round;
                    g.DrawEllipse(track, 5.5f, 10.5f, 9f, 9f);
                    g.DrawArc(arc1, 5.5f, 10.5f, 9f, 9f, -90f, 235f);
                }

                // Right quota ring (coral blush)
                using (Pen track = new Pen(Color.FromArgb(45, 255, 255, 255), 2.4f))
                using (Pen arc2 = new Pen(Color.FromArgb(255, 240, 155, 176), 2.6f))
                {
                    arc2.StartCap = LineCap.Round;
                    arc2.EndCap = LineCap.Round;
                    g.DrawEllipse(track, 17.5f, 10.5f, 9f, 9f);
                    g.DrawArc(arc2, 17.5f, 10.5f, 9f, 9f, -90f, 275f);
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    return (Icon)Icon.FromHandle(hIcon).Clone();
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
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
            try
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
            }
            catch { }
            try
            {
                if (_icon != null) _icon.Dispose();
            }
            catch { }
        }
    }
}
