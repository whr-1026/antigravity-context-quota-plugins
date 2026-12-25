using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace GeminiQuotaBuddy
{
    public class BuddyWindow : Window
    {
        public const double PadLeftDip = 12.0;
        public const double PadTopDip = 28.0; // Space for optional click speech bubble above Gemini-chan
        public const double PadRightDip = 12.0;
        public const double PadBottomDip = 8.0;

        public event Action BuddyClicked;
        public event Action<double, double> DragDeltaDip;
        public event Action DragCompleted;
        public event Action ResetPositionRequested;
        public event Action ToggleThemeRequested;
        public event Action RefreshRequested;
        public event Action HideRequested;
        public event Action<string> ScaleSelected;

        private BuddyPalette _palette;
        private Border _bubble;
        private TextBlock _bubbleText;
        private DispatcherTimer _bubbleTimer;

        private Grid _chibiHost;
        private Image _chibiImg;
        private ScaleTransform _hoverScale;
        private System.Windows.Shapes.Path _star1;
        private System.Windows.Shapes.Path _star2;

        private double _dpiScale = 1.0;
        private bool _pointerDown;
        private bool _dragging;
        private Point _downPx;
        private Point _lastPx;

        private BuddySnapshotDto _lastSnap;
        private string _scaleMode = "md";

        public double VisualWidthDip
        {
            get
            {
                return _chibiHost != null && _chibiHost.Width > 10 ? _chibiHost.Width : 62.0;
            }
        }

        public double VisualHeightDip
        {
            get
            {
                return _chibiHost != null && _chibiHost.Height > 10 ? _chibiHost.Height : 84.0;
            }
        }

        public BuddyWindow()
        {
            _palette = BuddyPalette.CreateDark();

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
            ApplyScale("md");
            StartIdleAnimations();

            SourceInitialized += delegate
            {
                WindowTracker.ApplyOverlayWindowStyles(this, true);
            };
        }

        public void SetDpiScale(double s)
        {
            if (s > 0.5 && s <= 4.0) _dpiScale = s;
        }

        private void BuildUi()
        {
            Grid root = new Grid();
            root.Margin = new Thickness(PadLeftDip, PadTopDip, PadRightDip, PadBottomDip);

            // Optional brief speech bubble on click
            _bubble = new Border();
            _bubble.CornerRadius = new CornerRadius(10, 10, 2, 10);
            _bubble.BorderThickness = new Thickness(1);
            _bubble.Padding = new Thickness(8, 3, 8, 3);
            _bubble.HorizontalAlignment = HorizontalAlignment.Center;
            _bubble.VerticalAlignment = VerticalAlignment.Top;
            _bubble.Margin = new Thickness(0, -24, 0, 0);
            _bubble.Visibility = Visibility.Collapsed;
            _bubble.IsHitTestVisible = false;
            _bubbleText = new TextBlock();
            _bubbleText.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            _bubbleText.FontSize = 10;
            _bubble.Child = _bubbleText;
            root.Children.Add(_bubble);

            // Standalone Gemini Catgirl Chibi Companion (NO card/dock by default!)
            _chibiHost = new Grid();
            _chibiHost.Width = 62;
            _chibiHost.Height = 84;
            _chibiHost.VerticalAlignment = VerticalAlignment.Bottom;
            _chibiHost.HorizontalAlignment = HorizontalAlignment.Center;
            _chibiHost.Cursor = Cursors.Hand;
            _chibiHost.RenderTransformOrigin = new Point(0.5, 0.92);

            TransformGroup tg = new TransformGroup();
            _hoverScale = new ScaleTransform(1.0, 1.0);
            TranslateTransform bob = new TranslateTransform(0, 0);
            RotateTransform tilt = new RotateTransform(0);
            tg.Children.Add(_hoverScale);
            tg.Children.Add(tilt);
            tg.Children.Add(bob);
            _chibiHost.RenderTransform = tg;
            _chibiHost.Tag = new object[] { bob, tilt };

            _chibiImg = new Image();
            _chibiImg.Stretch = Stretch.Uniform;
            _chibiImg.SnapsToDevicePixels = false;
            RenderOptions.SetBitmapScalingMode(_chibiImg, BitmapScalingMode.HighQuality);
            LoadChibiBitmap();
            _chibiHost.Children.Add(_chibiImg);

            // Two live twinkling 4-point Gemini sparkles around her cat ears
            Canvas fx = new Canvas();
            fx.IsHitTestVisible = false;
            _star1 = new System.Windows.Shapes.Path();
            _star1.Data = Geometry.Parse("M 6,0 L 7.4,4.6 L 12,6 L 7.4,7.4 L 6,12 L 4.6,7.4 L 0,6 L 4.6,4.6 Z");
            _star1.Fill = BuddyPalette.Grad("#7DD3FC", "#F09BB0", 0, 0, 1, 1);
            Canvas.SetLeft(_star1, 48);
            Canvas.SetTop(_star1, 4);
            fx.Children.Add(_star1);

            _star2 = new System.Windows.Shapes.Path();
            _star2.Data = Geometry.Parse("M 4,0 L 4.9,3.1 L 8,4 L 4.9,4.9 L 4,8 L 3.1,4.9 L 0,4 L 3.1,3.1 Z");
            _star2.Fill = BuddyPalette.Grad("#F2C68A", "#D8B4FE", 0, 0, 1, 1);
            Canvas.SetLeft(_star2, 2);
            Canvas.SetTop(_star2, 12);
            fx.Children.Add(_star2);
            _chibiHost.Children.Add(fx);

            _chibiHost.MouseEnter += delegate { AnimateHover(1.08); };
            _chibiHost.MouseLeave += delegate { AnimateHover(1.0); };
            _chibiHost.MouseLeftButtonDown += delegate (object s, MouseButtonEventArgs e)
            {
                _pointerDown = true;
                _dragging = false;
                _downPx = PointToScreen(e.GetPosition(this));
                _lastPx = _downPx;
                Mouse.Capture(this);
                e.Handled = true;
            };

            root.Children.Add(_chibiHost);
            Content = root;

            BuildContextMenu(root);
        }

        private void LoadChibiBitmap()
        {
            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                string imgPath = System.IO.Path.Combine(exeDir, "assets", "gemini-chibi.png");
                if (!File.Exists(imgPath)) return;
                BitmapImage bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(imgPath, UriKind.Absolute);
                bmp.EndInit();
                bmp.Freeze();
                _chibiImg.Source = bmp;
            }
            catch { }
        }

        private void StartIdleAnimations()
        {
            object[] transforms = _chibiHost.Tag as object[];
            if (transforms == null) return;
            TranslateTransform bob = transforms[0] as TranslateTransform;
            RotateTransform tilt = transforms[1] as RotateTransform;

            SineEase ease = new SineEase();
            ease.EasingMode = EasingMode.EaseInOut;

            if (bob != null)
            {
                DoubleAnimation bobAnim = new DoubleAnimation(0.0, -3.0, new Duration(TimeSpan.FromSeconds(1.8)));
                bobAnim.AutoReverse = true;
                bobAnim.RepeatBehavior = RepeatBehavior.Forever;
                bobAnim.EasingFunction = ease;
                bob.BeginAnimation(TranslateTransform.YProperty, bobAnim);
            }

            if (tilt != null)
            {
                DoubleAnimation tiltAnim = new DoubleAnimation(-1.5, 1.5, new Duration(TimeSpan.FromSeconds(2.7)));
                tiltAnim.AutoReverse = true;
                tiltAnim.RepeatBehavior = RepeatBehavior.Forever;
                tiltAnim.EasingFunction = ease;
                tilt.BeginAnimation(RotateTransform.AngleProperty, tiltAnim);
            }

            DoubleAnimation s1 = new DoubleAnimation(0.25, 0.95, new Duration(TimeSpan.FromSeconds(1.5)));
            s1.AutoReverse = true;
            s1.RepeatBehavior = RepeatBehavior.Forever;
            _star1.BeginAnimation(UIElement.OpacityProperty, s1);

            DoubleAnimation s2 = new DoubleAnimation(0.85, 0.20, new Duration(TimeSpan.FromSeconds(2.1)));
            s2.AutoReverse = true;
            s2.RepeatBehavior = RepeatBehavior.Forever;
            _star2.BeginAnimation(UIElement.OpacityProperty, s2);
        }

        private void AnimateHover(double target)
        {
            DoubleAnimation a = new DoubleAnimation(target, new Duration(TimeSpan.FromMilliseconds(150)));
            _hoverScale.BeginAnimation(ScaleTransform.ScaleXProperty, a);
            _hoverScale.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        }

        private void BuildContextMenu(FrameworkElement host)
        {
            ContextMenu menu = new ContextMenu();

            MenuItem mOpen = new MenuItem();
            mOpen.Header = "查看双模型池完整额度";
            mOpen.Click += delegate { if (BuddyClicked != null) BuddyClicked(); };
            menu.Items.Add(mOpen);

            MenuItem mSize = new MenuItem();
            mSize.Header = "猫娘体型";
            MenuItem s1 = new MenuItem(); s1.Header = "小巧"; s1.Click += delegate { if (ScaleSelected != null) ScaleSelected("sm"); };
            MenuItem s2 = new MenuItem(); s2.Header = "标准（推荐）"; s2.Click += delegate { if (ScaleSelected != null) ScaleSelected("md"); };
            MenuItem s3 = new MenuItem(); s3.Header = "大号"; s3.Click += delegate { if (ScaleSelected != null) ScaleSelected("lg"); };
            mSize.Items.Add(s1); mSize.Items.Add(s2); mSize.Items.Add(s3);
            menu.Items.Add(mSize);

            MenuItem mTheme = new MenuItem();
            mTheme.Header = "切换面板深色 / 浅色玻璃";
            mTheme.Click += delegate { if (ToggleThemeRequested != null) ToggleThemeRequested(); };
            menu.Items.Add(mTheme);

            MenuItem mReset = new MenuItem();
            mReset.Header = "重置到输入框右上角";
            mReset.Click += delegate { if (ResetPositionRequested != null) ResetPositionRequested(); };
            menu.Items.Add(mReset);

            MenuItem mRef = new MenuItem();
            mRef.Header = "立即刷新官方配额";
            mRef.Click += delegate { if (RefreshRequested != null) RefreshRequested(); };
            menu.Items.Add(mRef);

            menu.Items.Add(new Separator());

            MenuItem mHide = new MenuItem();
            mHide.Header = "暂时隐藏 Gemini 猫娘（托盘可恢复）";
            mHide.Click += delegate { if (HideRequested != null) HideRequested(); };
            menu.Items.Add(mHide);

            host.ContextMenu = menu;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_pointerDown || e.LeftButton != MouseButtonState.Pressed) return;
            Point cur = PointToScreen(e.GetPosition(this));
            if (!_dragging)
            {
                double dist = Math.Sqrt(Math.Pow(cur.X - _downPx.X, 2) + Math.Pow(cur.Y - _downPx.Y, 2));
                if (dist >= 5.0) _dragging = true;
            }
            if (_dragging)
            {
                double dxDip = (cur.X - _lastPx.X) / _dpiScale;
                double dyDip = (cur.Y - _lastPx.Y) / _dpiScale;
                _lastPx = cur;
                if ((Math.Abs(dxDip) > 0.05 || Math.Abs(dyDip) > 0.05) && DragDeltaDip != null)
                {
                    DragDeltaDip(dxDip, dyDip);
                }
            }
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (!_pointerDown) return;
            bool wasDrag = _dragging;
            _pointerDown = false;
            _dragging = false;
            if (Mouse.Captured == this) Mouse.Capture(null);

            if (wasDrag)
            {
                if (DragCompleted != null) DragCompleted();
                return;
            }
            if (BuddyClicked != null) BuddyClicked();
        }

        public void ShowSpeechBubble(string text, int durationMs)
        {
            if (string.IsNullOrEmpty(text)) return;
            _bubbleText.Text = text;
            _bubble.Visibility = Visibility.Visible;
            if (_bubbleTimer == null)
            {
                _bubbleTimer = new DispatcherTimer();
                _bubbleTimer.Tick += delegate
                {
                    _bubbleTimer.Stop();
                    _bubble.Visibility = Visibility.Collapsed;
                };
            }
            _bubbleTimer.Stop();
            _bubbleTimer.Interval = TimeSpan.FromMilliseconds(durationMs);
            _bubbleTimer.Start();
        }

        public void ApplyScale(string mode)
        {
            _scaleMode = (mode == "sm" || mode == "lg") ? mode : "md";
            if (_scaleMode == "sm")
            {
                _chibiHost.Width = 50; _chibiHost.Height = 68;
                Canvas.SetLeft(_star1, 38); Canvas.SetTop(_star1, 3);
            }
            else if (_scaleMode == "lg")
            {
                _chibiHost.Width = 74; _chibiHost.Height = 100;
                Canvas.SetLeft(_star1, 58); Canvas.SetTop(_star1, 5);
            }
            else
            {
                _chibiHost.Width = 62; _chibiHost.Height = 84;
                Canvas.SetLeft(_star1, 48); Canvas.SetTop(_star1, 4);
            }
        }

        public void ApplyTheme(BuddyPalette palette)
        {
            _palette = palette;
            _bubble.Background = palette.BubbleBg;
            _bubble.BorderBrush = palette.BubbleBorder;
            _bubbleText.Foreground = palette.TextPrimary;
            if (_lastSnap != null) RenderSnapshot(_lastSnap);
        }

        public void RenderSnapshot(BuddySnapshotDto snap)
        {
            if (snap == null) return;
            _lastSnap = snap;

            double pct5 = 100.0;
            QuotaStateDto q = snap.Quota;
            if (q != null && q.Available && q.FiveHour != null)
            {
                pct5 = Math.Max(0.0, Math.Min(100.0, q.FiveHour.RemainingPercent));
                string rst5 = string.IsNullOrEmpty(q.FiveHour.ResetShort) ? "" : (" · " + q.FiveHour.ResetShort + "后重置");
                double pct7 = q.SevenDay != null ? q.SevenDay.RemainingPercent : 100.0;
                _chibiHost.ToolTip = string.Format("Gemini 猫娘 · 点击展开双池完整额度\n当前池 5H 剩 {0:0.#}%{1} · 7D 剩 {2:0.#}%\n按住拖拽可自由微调位置",
                    pct5, rst5, pct7);
            }
            else
            {
                _chibiHost.ToolTip = "Gemini 猫娘 · 点击查看完整模型额度\n按住拖拽可自由微调位置";
            }

            // Subtle quota-reactive starry aura behind Gemini Catgirl
            _chibiImg.Effect = BuddyPalette.Glow(BuddyPalette.AuraColor(pct5), 11.0, _palette.IsDark ? 0.55 : 0.25);
        }
    }
}
