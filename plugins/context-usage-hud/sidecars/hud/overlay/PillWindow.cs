using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace ContextUsageHud
{
    public class PillWindow : Window
    {
        public const double ShadowLeftDip = 8.0;
        public const double ShadowTopDip = 5.0;
        public const double ShadowRightDip = 8.0;
        public const double ShadowBottomDip = 8.0;
        public const double CapsuleHeightDip = 28.0;

        public event Action CtxClicked;
        public event Action<string> WindowModeClicked; // "5h", "7d", or "" for toggle
        public event Action<double> DragOffsetDelta;
        public event Action DragCompleted;
        public event Action ResetPositionRequested;
        public event Action ToggleThemeRequested;
        public event Action RefreshRequested;
        public event Action HideRequested;

        private HudPalette _palette;
        private Border _outerBorder;
        private Border _innerBorder;
        private Border _ctxZone;
        private Border _quotaZone;
        private Rectangle _divider;

        private Ellipse _ctxTrack;
        private Path _ctxArc;
        private Path _ctxGlyph;
        private TextBlock _ctxPctText;
        private TextBlock _ctxTokText;

        private Ellipse _quotaTrack;
        private Path _quotaArc;
        private Path _quotaGlyph;
        private TextBlock _quotaValText;

        private Border _toggleWrap;
        private Border _btn5h;
        private Border _btn7d;
        private TextBlock _txt5h;
        private TextBlock _txt7d;

        private bool _isPointerDown;
        private bool _isDragging;
        private Point _downScreenPx;
        private Point _lastScreenPx;
        private double _dpiScale = 1.0;
        private string _downTarget = ""; // "ctx", "quota", "5h", "7d"

        private SnapshotDto _lastSnap;
        private string _activeWindowMode = "5h";

        public double VisualWidthDip
        {
            get
            {
                double w = _outerBorder != null && _outerBorder.ActualWidth > 10
                    ? _outerBorder.ActualWidth
                    : (this.ActualWidth > 20 ? this.ActualWidth - ShadowLeftDip - ShadowRightDip : 244.0);
                return w;
            }
        }

        public PillWindow()
        {
            _palette = HudPalette.CreateDark();

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;

            BuildUi();
            ApplyTheme(_palette);

            SourceInitialized += delegate
            {
                WindowTracker.ApplyOverlayWindowStyles(this, true);
            };
        }

        public void SetDpiScale(double scale)
        {
            if (scale > 0.5 && scale <= 4.0) _dpiScale = scale;
        }

        private void BuildUi()
        {
            Grid root = new Grid();
            root.Margin = new Thickness(ShadowLeftDip, ShadowTopDip, ShadowRightDip, ShadowBottomDip);

            _outerBorder = new Border();
            _outerBorder.Height = CapsuleHeightDip;
            _outerBorder.CornerRadius = new CornerRadius(14);
            _outerBorder.BorderThickness = new Thickness(1);
            _outerBorder.SnapsToDevicePixels = true;

            DropShadowEffect shadow = new DropShadowEffect();
            shadow.Color = _palette.ShadowColor;
            shadow.BlurRadius = 11;
            shadow.ShadowDepth = 2;
            shadow.Opacity = 0.55;
            _outerBorder.Effect = shadow;

            _innerBorder = new Border();
            _innerBorder.CornerRadius = new CornerRadius(13);
            _innerBorder.BorderThickness = new Thickness(0, 0.75, 0, 0);

            StackPanel row = new StackPanel();
            row.Orientation = Orientation.Horizontal;
            row.VerticalAlignment = VerticalAlignment.Center;

            // --- LEFT HALF: CONTEXT OCCUPANCY ---
            _ctxZone = new Border();
            _ctxZone.CornerRadius = new CornerRadius(13, 0, 0, 13);
            _ctxZone.Padding = new Thickness(7, 0, 8, 0);
            _ctxZone.Height = CapsuleHeightDip - 2;
            _ctxZone.Background = Brushes.Transparent;
            _ctxZone.Cursor = Cursors.Hand;
            _ctxZone.ToolTip = "当前对话上下文占用 · 单击展开详情，按住拖拽调整位置";
            _ctxZone.MouseEnter += delegate { _ctxZone.Background = _palette.PillHoverBg; };
            _ctxZone.MouseLeave += delegate { _ctxZone.Background = Brushes.Transparent; };
            AttachPointerHandlers(_ctxZone, "ctx");

            StackPanel ctxRow = new StackPanel();
            ctxRow.Orientation = Orientation.Horizontal;
            ctxRow.VerticalAlignment = VerticalAlignment.Center;

            Canvas ctxCanvas = new Canvas();
            ctxCanvas.Width = 20;
            ctxCanvas.Height = 20;
            ctxCanvas.Margin = new Thickness(0, 0, 5, 0);
            ctxCanvas.VerticalAlignment = VerticalAlignment.Center;

            _ctxTrack = new Ellipse();
            _ctxTrack.Width = 15;
            _ctxTrack.Height = 15;
            _ctxTrack.StrokeThickness = 2.1;
            Canvas.SetLeft(_ctxTrack, 2.5);
            Canvas.SetTop(_ctxTrack, 2.5);
            ctxCanvas.Children.Add(_ctxTrack);

            _ctxArc = new Path();
            _ctxArc.StrokeThickness = 2.3;
            _ctxArc.StrokeStartLineCap = PenLineCap.Round;
            _ctxArc.StrokeEndLineCap = PenLineCap.Round;
            ctxCanvas.Children.Add(_ctxArc);

            // Exquisite neural-diamond center icon inside context ring
            _ctxGlyph = new Path();
            _ctxGlyph.Data = Geometry.Parse("M 10,6.6 L 13.0,10 L 10,13.4 L 7.0,10 Z");
            _ctxGlyph.StrokeThickness = 0;
            ctxCanvas.Children.Add(_ctxGlyph);

            ctxRow.Children.Add(ctxCanvas);

            _ctxPctText = new TextBlock();
            _ctxPctText.Text = "0%";
            _ctxPctText.FontFamily = new FontFamily("Segoe UI Semibold, Microsoft YaHei UI");
            _ctxPctText.FontSize = 11.5;
            _ctxPctText.VerticalAlignment = VerticalAlignment.Center;
            ctxRow.Children.Add(_ctxPctText);

            _ctxTokText = new TextBlock();
            _ctxTokText.Text = "· 0";
            _ctxTokText.FontFamily = new FontFamily("Segoe UI, Consolas");
            _ctxTokText.FontSize = 10.5;
            _ctxTokText.Margin = new Thickness(4, 0.5, 0, 0);
            _ctxTokText.VerticalAlignment = VerticalAlignment.Center;
            ctxRow.Children.Add(_ctxTokText);

            _ctxZone.Child = ctxRow;
            row.Children.Add(_ctxZone);

            // --- HAIRLINE DIVIDER ---
            _divider = new Rectangle();
            _divider.Width = 1;
            _divider.Height = 14;
            _divider.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(_divider);

            // --- RIGHT HALF: QUOTA / MODEL USAGE + [5h | 7d] ---
            _quotaZone = new Border();
            _quotaZone.CornerRadius = new CornerRadius(0, 13, 13, 0);
            _quotaZone.Padding = new Thickness(7, 0, 6, 0);
            _quotaZone.Height = CapsuleHeightDip - 2;
            _quotaZone.Background = Brushes.Transparent;
            _quotaZone.Cursor = Cursors.Hand;
            _quotaZone.ToolTip = "模型用量 · 单击切换 5h / 7d，按住拖拽调整位置";
            _quotaZone.MouseEnter += delegate { _quotaZone.Background = _palette.PillHoverBg; };
            _quotaZone.MouseLeave += delegate { _quotaZone.Background = Brushes.Transparent; };
            AttachPointerHandlers(_quotaZone, "quota");

            StackPanel quotaRow = new StackPanel();
            quotaRow.Orientation = Orientation.Horizontal;
            quotaRow.VerticalAlignment = VerticalAlignment.Center;

            Canvas qCanvas = new Canvas();
            qCanvas.Width = 20;
            qCanvas.Height = 20;
            qCanvas.Margin = new Thickness(0, 0, 5, 0);
            qCanvas.VerticalAlignment = VerticalAlignment.Center;

            _quotaTrack = new Ellipse();
            _quotaTrack.Width = 15;
            _quotaTrack.Height = 15;
            _quotaTrack.StrokeThickness = 2.1;
            Canvas.SetLeft(_quotaTrack, 2.5);
            Canvas.SetTop(_quotaTrack, 2.5);
            qCanvas.Children.Add(_quotaTrack);

            _quotaArc = new Path();
            _quotaArc.StrokeThickness = 2.3;
            _quotaArc.StrokeStartLineCap = PenLineCap.Round;
            _quotaArc.StrokeEndLineCap = PenLineCap.Round;
            qCanvas.Children.Add(_quotaArc);

            // Exquisite 4-point celestial sparkle icon inside quota ring
            _quotaGlyph = new Path();
            _quotaGlyph.Data = Geometry.Parse("M 10,6.3 L 11.0,9.0 L 13.7,10 L 11.0,11.0 L 10,13.7 L 9.0,11.0 L 6.3,10 L 9.0,9.0 Z");
            _quotaGlyph.StrokeThickness = 0;
            qCanvas.Children.Add(_quotaGlyph);

            quotaRow.Children.Add(qCanvas);

            _quotaValText = new TextBlock();
            _quotaValText.Text = "0";
            _quotaValText.FontFamily = new FontFamily("Segoe UI Semibold, Consolas");
            _quotaValText.FontSize = 11.5;
            _quotaValText.Margin = new Thickness(0, 0, 6, 0);
            _quotaValText.VerticalAlignment = VerticalAlignment.Center;
            quotaRow.Children.Add(_quotaValText);

            // Micro segmented toggle [ 5h | 7d ]
            _toggleWrap = new Border();
            _toggleWrap.CornerRadius = new CornerRadius(8.5);
            _toggleWrap.Padding = new Thickness(1.5);
            _toggleWrap.Height = 19;
            _toggleWrap.VerticalAlignment = VerticalAlignment.Center;

            StackPanel segRow = new StackPanel();
            segRow.Orientation = Orientation.Horizontal;

            _btn5h = new Border();
            _btn5h.CornerRadius = new CornerRadius(7);
            _btn5h.Padding = new Thickness(5.5, 0, 5.5, 0);
            _btn5h.BorderThickness = new Thickness(0.75);
            _btn5h.VerticalAlignment = VerticalAlignment.Stretch;
            _txt5h = new TextBlock();
            _txt5h.Text = "5H";
            _txt5h.FontFamily = new FontFamily("Segoe UI Semibold");
            _txt5h.FontSize = 10;
            _txt5h.VerticalAlignment = VerticalAlignment.Center;
            _btn5h.Child = _txt5h;
            AttachPointerHandlers(_btn5h, "5h");

            _btn7d = new Border();
            _btn7d.CornerRadius = new CornerRadius(7);
            _btn7d.Padding = new Thickness(5.5, 0, 5.5, 0);
            _btn7d.BorderThickness = new Thickness(0.75);
            _btn7d.VerticalAlignment = VerticalAlignment.Stretch;
            _txt7d = new TextBlock();
            _txt7d.Text = "7D";
            _txt7d.FontFamily = new FontFamily("Segoe UI Semibold");
            _txt7d.FontSize = 10;
            _txt7d.VerticalAlignment = VerticalAlignment.Center;
            _btn7d.Child = _txt7d;
            AttachPointerHandlers(_btn7d, "7d");

            segRow.Children.Add(_btn5h);
            segRow.Children.Add(_btn7d);
            _toggleWrap.Child = segRow;
            quotaRow.Children.Add(_toggleWrap);

            _quotaZone.Child = quotaRow;
            row.Children.Add(_quotaZone);

            _innerBorder.Child = row;
            _outerBorder.Child = _innerBorder;
            root.Children.Add(_outerBorder);
            Content = root;

            BuildContextMenu();
        }

        private void BuildContextMenu()
        {
            ContextMenu menu = new ContextMenu();

            MenuItem mToggle = new MenuItem();
            mToggle.Header = "切换 5h / 7d 统计周期";
            mToggle.Click += delegate { if (WindowModeClicked != null) WindowModeClicked(""); };
            menu.Items.Add(mToggle);

            MenuItem mPop = new MenuItem();
            mPop.Header = "展开 / 收起详情浮层";
            mPop.Click += delegate { if (CtxClicked != null) CtxClicked(); };
            menu.Items.Add(mPop);

            MenuItem mTheme = new MenuItem();
            mTheme.Header = "切换深色 / 浅色玻璃";
            mTheme.Click += delegate { if (ToggleThemeRequested != null) ToggleThemeRequested(); };
            menu.Items.Add(mTheme);

            MenuItem mReset = new MenuItem();
            mReset.Header = "重置顶栏水平位置";
            mReset.Click += delegate { if (ResetPositionRequested != null) ResetPositionRequested(); };
            menu.Items.Add(mReset);

            MenuItem mRefresh = new MenuItem();
            mRefresh.Header = "立即刷新统计与配额";
            mRefresh.Click += delegate { if (RefreshRequested != null) RefreshRequested(); };
            menu.Items.Add(mRefresh);

            menu.Items.Add(new Separator());

            MenuItem mHide = new MenuItem();
            mHide.Header = "暂时隐藏悬浮胶囊（可从托盘恢复）";
            mHide.Click += delegate { if (HideRequested != null) HideRequested(); };
            menu.Items.Add(mHide);

            _outerBorder.ContextMenu = menu;
        }

        private void AttachPointerHandlers(UIElement el, string target)
        {
            el.MouseLeftButtonDown += delegate (object s, MouseButtonEventArgs e)
            {
                _isPointerDown = true;
                _isDragging = false;
                _downTarget = target;
                _downScreenPx = PointToScreen(e.GetPosition(this));
                _lastScreenPx = _downScreenPx;
                Mouse.Capture(this);
                e.Handled = true;
            };
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_isPointerDown || e.LeftButton != MouseButtonState.Pressed) return;

            Point cur = PointToScreen(e.GetPosition(this));
            if (!_isDragging)
            {
                if (Math.Abs(cur.X - _downScreenPx.X) >= 5.0)
                {
                    _isDragging = true;
                }
            }

            if (_isDragging)
            {
                double deltaDip = (cur.X - _lastScreenPx.X) / _dpiScale;
                _lastScreenPx = cur;
                if (Math.Abs(deltaDip) > 0.05 && DragOffsetDelta != null)
                {
                    DragOffsetDelta(deltaDip);
                }
            }
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (!_isPointerDown) return;

            bool wasDragging = _isDragging;
            string target = _downTarget;
            _isPointerDown = false;
            _isDragging = false;
            _downTarget = "";
            if (Mouse.Captured == this) Mouse.Capture(null);

            if (wasDragging)
            {
                if (DragCompleted != null) DragCompleted();
                return;
            }

            if (target == "ctx")
            {
                if (CtxClicked != null) CtxClicked();
            }
            else if (target == "5h")
            {
                if (WindowModeClicked != null) WindowModeClicked("5h");
            }
            else if (target == "7d")
            {
                if (WindowModeClicked != null) WindowModeClicked("7d");
            }
            else if (target == "quota")
            {
                if (WindowModeClicked != null) WindowModeClicked("");
            }
        }

        public void ApplyTheme(HudPalette palette)
        {
            _palette = palette;
            _outerBorder.Background = palette.PillBg;
            _outerBorder.BorderBrush = palette.PillBorder;
            _innerBorder.BorderBrush = palette.PillInnerHighlight;
            _divider.Fill = palette.Divider;

            _ctxTrack.Stroke = palette.TrackBg;
            _quotaTrack.Stroke = palette.TrackBg;

            _ctxPctText.Foreground = palette.TextPrimary;
            _ctxTokText.Foreground = palette.TextSecondary;
            _quotaValText.Foreground = palette.TextPrimary;

            _toggleWrap.Background = palette.ToggleTrackBg;

            DropShadowEffect sh = _outerBorder.Effect as DropShadowEffect;
            if (sh != null) sh.Color = palette.ShadowColor;

            UpdateToggleVisual();
            if (_lastSnap != null) RenderSnapshot(_lastSnap, _activeWindowMode);
        }

        public void SetOptimisticWindowMode(string mode)
        {
            _activeWindowMode = mode == "7d" ? "7d" : "5h";
            UpdateToggleVisual();
            if (_lastSnap != null) RenderSnapshot(_lastSnap, _activeWindowMode);
        }

        private void UpdateToggleVisual()
        {
            bool is5h = _activeWindowMode != "7d";
            _btn5h.Background = is5h ? _palette.ToggleActiveBg : Brushes.Transparent;
            _btn5h.BorderBrush = is5h ? _palette.ToggleActiveBorder : Brushes.Transparent;
            _txt5h.Foreground = is5h ? _palette.ToggleActiveText : _palette.ToggleInactiveText;

            _btn7d.Background = !is5h ? _palette.ToggleActiveBg : Brushes.Transparent;
            _btn7d.BorderBrush = !is5h ? _palette.ToggleActiveBorder : Brushes.Transparent;
            _txt7d.Foreground = !is5h ? _palette.ToggleActiveText : _palette.ToggleInactiveText;
        }

        public void RenderSnapshot(SnapshotDto snap, string windowMode)
        {
            if (snap == null) return;
            _lastSnap = snap;
            _activeWindowMode = windowMode == "7d" ? "7d" : "5h";
            UpdateToggleVisual();

            // 1. Active conversation context ring + readout
            ActiveConversationDto ac = snap.ActiveConversation;
            double ctxPct = ac != null ? ac.ContextPercent : 0.0;
            string ctxFmt = (ac != null && !string.IsNullOrEmpty(ac.ContextFormatted)) ? ac.ContextFormatted : "0";
            string limFmt = (ac != null && !string.IsNullOrEmpty(ac.LimitFormatted)) ? ac.LimitFormatted : "1M";

            Brush ctxBrush = HudPalette.ContextArcBrush(ctxPct, _palette.IsDark);
            _ctxArc.Stroke = ctxBrush;
            _ctxArc.Data = HudPalette.BuildArcGeometry(10.0, 10.0, 7.5, Math.Max(ctxPct, ctxPct > 0 ? 3.5 : 0.0));
            _ctxArc.Effect = HudPalette.CreateGlow(HudPalette.ContextGlowColor(ctxPct), 5.0, _palette.IsDark ? 0.65 : 0.30);
            _ctxGlyph.Fill = ctxBrush;

            string pctLabel = (ac != null && !string.IsNullOrEmpty(ac.ContextPercentText))
                ? ac.ContextPercentText
                : string.Format("{0:0.#}%", ctxPct);
            _ctxPctText.Text = pctLabel;
            _ctxTokText.Text = "· " + ctxFmt;

            if (ctxPct >= 80.0) _ctxPctText.Foreground = _palette.DangerText;
            else if (ctxPct >= 60.0) _ctxPctText.Foreground = _palette.WarningText;
            else _ctxPctText.Foreground = _palette.TextPrimary;

            string convTitle = (ac != null && !string.IsNullOrEmpty(ac.Title)) ? ac.Title : "当前对话";
            string modelLbl = (ac != null && !string.IsNullOrEmpty(ac.ModelLabel)) ? ac.ModelLabel : "";
            string turnCache = (ac != null && !string.IsNullOrEmpty(ac.TurnCacheHitText)) ? ac.TurnCacheHitText : "—";
            string sessCache = (ac != null && !string.IsNullOrEmpty(ac.SessionCacheHitText)) ? ac.SessionCacheHitText : "—";
            string cacheInfo = turnCache == sessCache
                ? ("缓存命中 " + turnCache)
                : ("本轮缓存 " + turnCache + " · 累计缓存 " + sessCache);
            _ctxZone.ToolTip = string.Format("{0}\n模型: {1}\n上下文: {2} / {3} ({4}) · {5}\n单击展开详情 · 按住左右拖拽微调位置",
                convTitle, modelLbl, ctxFmt, limFmt, pctLabel, cacheInfo);

            // 2. 5h / 7d usage or official quota ring + readout
            WindowUsageDto win = null;
            if (snap.Usage != null)
            {
                win = _activeWindowMode == "7d" ? snap.Usage.SevenDay : snap.Usage.FiveHour;
            }
            OfficialBucketDto officialBucket = null;
            if (snap.OfficialQuota != null && snap.OfficialQuota.Available && snap.OfficialQuota.Windows != null)
            {
                officialBucket = _activeWindowMode == "7d" ? snap.OfficialQuota.Windows.SevenDay : snap.OfficialQuota.Windows.FiveHour;
            }

            if (officialBucket != null)
            {
                double rem = officialBucket.RemainingPercent;
                Brush qBrush = HudPalette.QuotaArcBrush(rem, true, _palette.IsDark);
                _quotaArc.Stroke = qBrush;
                _quotaArc.Data = HudPalette.BuildArcGeometry(10.0, 10.0, 7.5, Math.Max(rem, 3.0));
                _quotaArc.Effect = HudPalette.CreateGlow(HudPalette.QuotaGlowColor(rem, true), 5.0, _palette.IsDark ? 0.65 : 0.30);
                _quotaGlyph.Fill = qBrush;
                _quotaValText.Text = string.Format("{0:0}%", Math.Round(rem));
                _quotaValText.Foreground = rem <= 25.0 ? _palette.DangerText : _palette.TextPrimary;

                string winTag = _activeWindowMode == "7d" ? "7D" : "5H";
                string poolName = (snap.OfficialQuota != null && !string.IsNullOrEmpty(snap.OfficialQuota.ActiveGroupName))
                    ? (snap.OfficialQuota.ActiveGroupName + " ") : "";
                string resetInfo = string.IsNullOrEmpty(officialBucket.ResetText) ? "" : (" · " + officialBucket.ResetText);
                _quotaZone.ToolTip = string.Format("官方 {0}{1} 剩余配额: {2:0.#}%{3}\n本地统计: {4} ({5} 次调用)\n单击切换 5H / 7D",
                    poolName, winTag, rem, resetInfo,
                    win != null ? win.TotalFormatted : "0",
                    win != null ? win.Requests : 0);
            }
            else
            {
                double budgetPct = win != null ? win.BudgetPercent : 0.0;
                string totalFmt = (win != null && !string.IsNullOrEmpty(win.TotalFormatted)) ? win.TotalFormatted : "0";
                string budgetFmt = (win != null && !string.IsNullOrEmpty(win.BudgetFormatted)) ? win.BudgetFormatted : "25M";
                int reqs = win != null ? win.Requests : 0;

                Brush qBrush = HudPalette.QuotaArcBrush(budgetPct, false, _palette.IsDark);
                _quotaArc.Stroke = qBrush;
                _quotaArc.Data = HudPalette.BuildArcGeometry(10.0, 10.0, 7.5, Math.Max(budgetPct, budgetPct > 0 ? 4.0 : 0.0));
                _quotaArc.Effect = HudPalette.CreateGlow(HudPalette.QuotaGlowColor(budgetPct, false), 5.0, _palette.IsDark ? 0.65 : 0.30);
                _quotaGlyph.Fill = qBrush;
                _quotaValText.Text = totalFmt;
                _quotaValText.Foreground = budgetPct >= 85.0 ? _palette.DangerText : _palette.TextPrimary;

                _quotaZone.ToolTip = string.Format("本地 {0} 模型总消耗: {1} ({2:0.0}% / 参考预算 {3})\n调用 {4} 次 · 缓存命中 {5}%\n单击切换 5h / 7d",
                    _activeWindowMode, totalFmt, budgetPct, budgetFmt, reqs, win != null ? win.CacheHitRate : 0);
            }
        }
    }
}
