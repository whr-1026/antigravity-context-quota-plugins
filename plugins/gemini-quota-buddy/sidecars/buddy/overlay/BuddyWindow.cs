using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace GeminiQuotaBuddy
{
    internal struct Spring1D
    {
        public double Value;
        public double Velocity;
        public double Target;

        public void Reset(double v)
        {
            Value = v;
            Velocity = 0.0;
            Target = v;
        }

        public void Step(double dt, double stiffness, double damping)
        {
            double force = (Target - Value) * stiffness - Velocity * damping;
            Velocity += force * dt;
            Value += Velocity * dt;
        }
    }

    public class BuddyWindow : Window
    {
        // Generous transparent stage around Gemini-chan so particles, halo, Zzz, and speech bubble never clip!
        public const double PadLeftDip = 36.0;
        public const double PadTopDip = 52.0;
        public const double PadRightDip = 36.0;
        public const double PadBottomDip = 14.0;

        public event Action BuddyClicked;
        public event Action<double, double> DragDeltaDip;
        public event Action DragCompleted;
        public event Action ResetPositionRequested;
        public event Action ToggleThemeRequested;
        public event Action RefreshRequested;
        public event Action HideRequested;
        public event Action<string> ScaleSelected;
        public event Action<string> ParticleModeSelected;
        public event Action<string> AccessorySelected;
        public event Action<string> NightSleepModeSelected;
        public event Action<bool> AiActivityToggled;

        private static readonly string[] HeadpatQuotes = new string[]
        {
            "再摸头额度也不会涨哦~ ✦",
            "呼噜呼噜… 星光能量充能中 ♥",
            "好痒呀喵！帮你盯着 5H 额度呢 ✦",
            "哈吉米开心转圈圈 ♪",
            "摸够啦就继续写代码吧喵 ♥"
        };

        private static readonly string[] HoverQuotes = new string[]
        {
            "点我看看双模型池额度喵 ✦",
            "哈吉米一直在这里陪你哦 ♥",
            "摸摸头有惊喜彩蛋喵 ♪"
        };

        private BuddyPalette _palette;
        private Grid _rootGrid;
        private Canvas _particleCanvas;
        private Border _bubble;
        private TextBlock _bubbleText;
        private DispatcherTimer _bubbleTimer;

        private Grid _chibiHost;
        private Image _chibiImg;
        private Canvas _charOverlayCanvas;
        private BuddyEffectsLayer _fx;

        // Live 60 FPS spring transforms
        private ScaleTransform _springScale;
        private RotateTransform _springRot;
        private TranslateTransform _springTrans;
        private DispatcherTimer _animTimer;
        private DateTime _lastTickUtc;
        private double _elapsed = 0.0;

        private Spring1D _spScaleX;
        private Spring1D _spScaleY;
        private Spring1D _spHopY;
        private Spring1D _spTilt;
        private Spring1D _spSpin;
        private bool _spinning = false;

        // Pointer, drag, double-click & headpat rub state
        private double _dpiScale = 1.0;
        private bool _pointerDown;
        private bool _dragging;
        private bool _hovering;
        private double _hoverRelX = 0.5;
        private Point _downPx;
        private Point _lastPx;
        private double _dragTrailAccum = 0.0;

        private DateTime _lastClickUtc = DateTime.MinValue;
        private DateTime _lastHoverGreetUtc = DateTime.MinValue;
        private DateTime _lastLowWarnUtc = DateTime.MinValue;
        private DateTime _wokenUntilUtc = DateTime.MinValue;

        // Headpat rub detector (horizontal back-and-forth over top half of head)
        private double _patLastX = -1.0;
        private int _patDir = 0;
        private int _patFlips = 0;
        private DateTime _patWindowStartUtc = DateTime.MinValue;
        private DateTime _lastHeadpatUtc = DateTime.MinValue;
        private int _quoteIdx = 0;

        // Live state & config
        private BuddySnapshotDto _lastSnap;
        private string _scaleMode = "md";
        private string _particleMode = "snow";
        private string _accessory = "halo";
        private string _nightSleepMode = "auto";
        private bool _aiActivityFx = true;

        // Quota & activity transition tracking
        private double _curRemaining5h = 100.0;
        private double _prevRemaining5h = -1.0;
        private bool _hasOfficialQuota = false;
        private bool _isAiWorking = false;
        private int _prevPlannerCount = -1;
        private string _lastAuraKey = "";

        // Demo preview override (optional CLI flag for visual verification)
        private string _demoState = "";

        // Context menu checked items
        private MenuItem _miPartSnow, _miPartStar, _miPartSakura, _miPartOff;
        private MenuItem _miAccHalo, _miAccCrown, _miAccRibbon, _miAccGlasses, _miAccNone;
        private MenuItem _miSleepAuto, _miSleepOn, _miSleepOff;
        private MenuItem _miAiFx;
        private MenuItem _miSizeSm, _miSizeMd, _miSizeLg;

        public double VisualWidthDip
        {
            get { return _chibiHost != null && _chibiHost.Width > 10 ? _chibiHost.Width : 62.0; }
        }

        public double VisualHeightDip
        {
            get { return _chibiHost != null && _chibiHost.Height > 10 ? _chibiHost.Height : 84.0; }
        }

        public BuddyWindow()
        {
            _palette = BuddyPalette.CreateDark();
            _spScaleX.Reset(1.0);
            _spScaleY.Reset(1.0);
            _spHopY.Reset(0.0);
            _spTilt.Reset(0.0);
            _spSpin.Reset(0.0);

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
            StartAnimationLoop();

            IsVisibleChanged += delegate
            {
                if (_animTimer != null)
                {
                    if (IsVisible)
                    {
                        _lastTickUtc = DateTime.UtcNow;
                        if (!_animTimer.IsEnabled) _animTimer.Start();
                    }
                    else
                    {
                        if (_animTimer.IsEnabled) _animTimer.Stop();
                    }
                }
            };

            SourceInitialized += delegate
            {
                WindowTracker.ApplyOverlayWindowStyles(this, true);
            };
        }

        public void SetDemoState(string state)
        {
            _demoState = (state ?? "").Trim().ToLowerInvariant();
            if (_demoState == "celebrate")
            {
                TriggerHeadpatCelebration("满血复活啦！额度已重置 ✦");
            }
            else if (_demoState == "low")
            {
                _hasOfficialQuota = true;
                _curRemaining5h = 18.0;
                ShowSpeechBubble("5H 快没电啦喵⚡", 6000);
            }
            else if (_demoState == "caution")
            {
                _hasOfficialQuota = true;
                _curRemaining5h = 38.0;
            }
            else if (_demoState == "sleep")
            {
                _nightSleepMode = "on";
            }
            else if (_demoState == "working")
            {
                _isAiWorking = true;
            }
        }

        public void SetDpiScale(double s)
        {
            if (s > 0.5 && s <= 4.0) _dpiScale = s;
        }

        private void BuildUi()
        {
            _rootGrid = new Grid();
            _rootGrid.ClipToBounds = false;

            // Particle canvas spans the entire padded transparent stage (never clips)
            _particleCanvas = new Canvas();
            _particleCanvas.IsHitTestVisible = false;
            _particleCanvas.ClipToBounds = false;
            _rootGrid.Children.Add(_particleCanvas);

            // Inner host positioned by padding so feet stay locked to composer snow ledge
            Grid inner = new Grid();
            inner.Margin = new Thickness(PadLeftDip, PadTopDip, PadRightDip, PadBottomDip);
            inner.ClipToBounds = false;

            // Standalone Gemini Catgirl Chibi Companion (NO card/dock by default!)
            _chibiHost = new Grid();
            _chibiHost.Width = 62;
            _chibiHost.Height = 84;
            _chibiHost.VerticalAlignment = VerticalAlignment.Bottom;
            _chibiHost.HorizontalAlignment = HorizontalAlignment.Center;
            _chibiHost.Cursor = Cursors.Hand;
            _chibiHost.ClipToBounds = false;
            _chibiHost.RenderTransformOrigin = new Point(0.5, 0.92);

            _springScale = new ScaleTransform(1.0, 1.0);
            _springRot = new RotateTransform(0.0);
            _springTrans = new TranslateTransform(0.0, 0.0);
            TransformGroup tg = new TransformGroup();
            tg.Children.Add(_springScale);
            tg.Children.Add(_springRot);
            tg.Children.Add(_springTrans);
            _chibiHost.RenderTransform = tg;

            _chibiImg = new Image();
            _chibiImg.Stretch = Stretch.Uniform;
            _chibiImg.SnapsToDevicePixels = false;
            RenderOptions.SetBitmapScalingMode(_chibiImg, BitmapScalingMode.HighQuality);
            LoadChibiBitmap();
            _chibiHost.Children.Add(_chibiImg);

            // Character-attached high-craft vector overlay canvas (100 x 138 normalized coordinates)
            _charOverlayCanvas = new Canvas();
            _charOverlayCanvas.IsHitTestVisible = false;
            _charOverlayCanvas.ClipToBounds = false;
            _chibiHost.Children.Add(_charOverlayCanvas);

            _fx = new BuddyEffectsLayer(_particleCanvas, _charOverlayCanvas);

            // Frosted speech bubble above Gemini-chan (floating above halo)
            _bubble = new Border();
            _bubble.CornerRadius = new CornerRadius(11, 11, 3, 11);
            _bubble.BorderThickness = new Thickness(1);
            _bubble.Padding = new Thickness(9, 3.5, 9, 3.5);
            _bubble.HorizontalAlignment = HorizontalAlignment.Center;
            _bubble.VerticalAlignment = VerticalAlignment.Top;
            _bubble.Margin = new Thickness(-32, -38, -32, 0);
            _bubble.Visibility = Visibility.Collapsed;
            _bubble.IsHitTestVisible = false;
            _bubbleText = new TextBlock();
            _bubbleText.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            _bubbleText.FontSize = 10;
            _bubble.Child = _bubbleText;

            _chibiHost.MouseEnter += OnChibiMouseEnter;
            _chibiHost.MouseLeave += OnChibiMouseLeave;
            _chibiHost.MouseMove += OnChibiMouseMove;
            _chibiHost.MouseLeftButtonDown += OnChibiMouseDown;

            inner.Children.Add(_chibiHost);
            inner.Children.Add(_bubble);
            _rootGrid.Children.Add(inner);
            Content = _rootGrid;

            BuildContextMenu(_chibiHost);
            SyncMenuChecks();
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

        private void StartAnimationLoop()
        {
            _lastTickUtc = DateTime.UtcNow;
            _animTimer = new DispatcherTimer(DispatcherPriority.Render);
            _animTimer.Interval = TimeSpan.FromMilliseconds(16);
            _animTimer.Tick += OnAnimTick;
            _animTimer.Start();
        }

        private bool IsBeijingLateNight()
        {
            DateTime bj = DateTime.UtcNow.AddHours(8);
            return (bj.Hour == 23 && bj.Minute >= 30) || (bj.Hour < 6);
        }

        private bool IsCurrentlySleepy()
        {
            if (_demoState == "sleep") return true;
            if (_demoState == "low" || _demoState == "caution" || _demoState == "working" || _demoState == "celebrate") return false;
            if (_nightSleepMode == "off") return false;
            bool shouldSleep = (_nightSleepMode == "on") || IsBeijingLateNight();
            if (!shouldSleep) return false;
            return DateTime.UtcNow >= _wokenUntilUtc;
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            DateTime now = DateTime.UtcNow;
            double dt = (now - _lastTickUtc).TotalSeconds;
            _lastTickUtc = now;
            if (dt <= 0.0 || dt > 0.12) dt = 0.016;
            _elapsed += dt;

            bool sleepy = IsCurrentlySleepy();
            bool working = (_aiActivityFx && _isAiWorking) || (_demoState == "working");
            bool isLow = _hasOfficialQuota && _curRemaining5h <= 25.0 && !sleepy;

            // 1. Compute spring targets based on live state
            double targetSx = 1.0;
            double targetSy = 1.0;
            double targetHop = 0.0;
            double targetTilt = 0.0;

            if (_dragging)
            {
                // Picked up gently by the scruff!
                targetSx = 0.93;
                targetSy = 1.07;
                targetHop = -5.0;
                // _spTilt.Target decays smoothly toward 0 as drag velocity settles
                _spTilt.Target *= Math.Max(0.0, 1.0 - dt * 5.5);
                targetTilt = _spTilt.Target;
            }
            else if (_hovering)
            {
                targetSx = 1.075;
                targetSy = 1.075;
                targetHop = -3.0;
                targetTilt = (_hoverRelX - 0.5) * 9.0;
            }
            else if (sleepy)
            {
                // Slow dreamy lullaby breathing & sleepy head-nod droop
                double slow = Math.Sin(_elapsed * 1.6);
                targetSx = 1.0 + 0.015 * slow;
                targetSy = 0.985 - 0.020 * slow;
                targetHop = 1.2 + 0.8 * slow;
                double nodCycle = (_elapsed * 0.28) % 1.0;
                targetTilt = nodCycle < 0.78 ? (nodCycle / 0.78) * 5.8 : (5.8 * (1.0 - (nodCycle - 0.78) / 0.22));
            }
            else if (working)
            {
                // Energetic subtle micro-bop while AI is working
                double beat = Math.Sin(_elapsed * 5.2);
                targetSx = 1.0 - 0.02 * beat;
                targetSy = 1.0 + 0.025 * beat;
                targetHop = -1.8 - Math.Abs(beat) * 2.2;
                targetTilt = Math.Sin(_elapsed * 2.6) * 2.5;
            }
            else
            {
                // Graceful dual-harmonic idle breathing
                double br = Math.Sin(_elapsed * 2.2);
                targetSx = 1.0 - 0.014 * br;
                targetSy = 1.0 + 0.018 * br;
                targetHop = -1.8 + (-1.8 * br);
                targetTilt = Math.Sin(_elapsed * 1.4) * 1.8;
            }

            // Gentle low-quota micro-shiver pulse every ~3.2s
            double shiverX = 0.0;
            if (isLow && !_dragging)
            {
                double cyc = _elapsed % 3.2;
                if (cyc < 0.45)
                {
                    shiverX = Math.Sin(_elapsed * 58.0) * 1.4;
                }
            }

            _spScaleX.Target = targetSx;
            _spScaleY.Target = targetSy;
            _spHopY.Target = targetHop;
            if (!_dragging) _spTilt.Target = targetTilt;

            // Step damped harmonic springs
            _spScaleX.Step(dt, 230.0, 14.5);
            _spScaleY.Step(dt, 230.0, 14.5);
            _spHopY.Step(dt, 190.0, 13.0);
            _spTilt.Step(dt, 160.0, 11.5);

            if (_spinning)
            {
                _spSpin.Step(dt, 145.0, 13.5);
                if (Math.Abs(_spSpin.Target - _spSpin.Value) < 1.2 && Math.Abs(_spSpin.Velocity) < 8.0)
                {
                    _spSpin.Reset(0.0);
                    _spinning = false;
                }
            }

            _springScale.ScaleX = Math.Max(0.70, Math.Min(1.35, _spScaleX.Value));
            _springScale.ScaleY = Math.Max(0.70, Math.Min(1.35, _spScaleY.Value));
            _springTrans.X = shiverX;
            _springTrans.Y = _spHopY.Value;
            _springRot.Angle = _spTilt.Value + _spSpin.Value;

            // Update rosy blush intensity
            bool recentPat = (now - _lastHeadpatUtc).TotalSeconds < 3.5;
            _fx.SetBlushTarget(recentPat ? 0.92 : (_hovering ? 0.45 : (sleepy ? 0.25 : 0.0)));

            // Sync aura glow color smoothly (only recreate frozen effect on state change)
            UpdateAuraEffect(sleepy, working);

            // Tick particle & overlay effects
            double stageW = ActualWidth > 10 ? ActualWidth : (VisualWidthDip + PadLeftDip + PadRightDip);
            double stageH = ActualHeight > 10 ? ActualHeight : (VisualHeightDip + PadTopDip + PadBottomDip);
            _fx.Tick(dt, _elapsed, stageW, stageH, PadLeftDip, PadTopDip, VisualWidthDip, VisualHeightDip,
                _curRemaining5h, _hasOfficialQuota, sleepy, working, _dragging);
        }

        private void UpdateAuraEffect(bool sleepy, bool working)
        {
            string key;
            Color c;
            double blur = 11.0;
            double op = _palette.IsDark ? 0.56 : 0.28;

            if (_hovering)
            {
                blur = 15.0;
                op = _palette.IsDark ? 0.78 : 0.40;
            }

            if (sleepy)
            {
                key = "sleep|" + _hovering + "|" + _palette.IsDark;
                c = BuddyPalette.Hex("#818CF8", Colors.MediumSlateBlue);
            }
            else if (_hasOfficialQuota && _curRemaining5h <= 25.0)
            {
                key = "low|" + _hovering + "|" + _palette.IsDark;
                c = BuddyPalette.Hex("#F07B8C", Colors.Coral);
            }
            else if (_hasOfficialQuota && _curRemaining5h <= 50.0)
            {
                key = "caution|" + _hovering + "|" + _palette.IsDark;
                c = BuddyPalette.Hex("#F2C68A", Colors.Gold);
            }
            else if (working)
            {
                key = "work|" + _hovering + "|" + _palette.IsDark;
                c = BuddyPalette.Hex("#7DD3FC", Colors.SkyBlue);
            }
            else
            {
                key = "ok|" + _hovering + "|" + _palette.IsDark;
                c = BuddyPalette.Hex("#C084FC", Colors.MediumPurple);
            }

            if (key != _lastAuraKey)
            {
                _lastAuraKey = key;
                _chibiImg.Effect = BuddyPalette.Glow(c, blur, op);
            }
        }

        private void TriggerJellySquash(double sxBoost, double syDrop, double hopVel)
        {
            _spScaleX.Value += sxBoost;
            _spScaleY.Value -= syDrop;
            _spHopY.Velocity += hopVel;
        }

        private void WakeFromSleepIfNeeded()
        {
            if (IsCurrentlySleepy())
            {
                _wokenUntilUtc = DateTime.UtcNow.AddSeconds(45);
                DateTime bj = DateTime.UtcNow.AddHours(8);
                ShowSpeechBubble(string.Format("嗯唔…北京时间 {0:HH:mm} 啦，注意休息喵 ☾", bj), 3000);
            }
        }

        public void TriggerHeadpatCelebration(string customMsg)
        {
            WakeFromSleepIfNeeded();
            _lastHeadpatUtc = DateTime.UtcNow;
            TriggerJellySquash(0.22, 0.18, -110.0);
            _spSpin.Reset(0.0);
            _spSpin.Target = 360.0;
            _spinning = true;

            double cx = PadLeftDip + VisualWidthDip * 0.5;
            double cy = PadTopDip + VisualHeightDip * 0.25;
            _fx.EmitHeadpatLoveBurst(cx, cy);

            string msg = string.IsNullOrEmpty(customMsg)
                ? HeadpatQuotes[(_quoteIdx++) % HeadpatQuotes.Length]
                : customMsg;
            ShowSpeechBubble(msg, 2800);
        }

        private void OnChibiMouseEnter(object sender, MouseEventArgs e)
        {
            _hovering = true;
            _patLastX = -1.0;
            _patDir = 0;
            _patFlips = 0;
            _spHopY.Velocity -= 42.0;

            if (!IsCurrentlySleepy() && (DateTime.UtcNow - _lastHoverGreetUtc).TotalSeconds > 28.0)
            {
                _lastHoverGreetUtc = DateTime.UtcNow;
                if (_bubble.Visibility != Visibility.Visible)
                {
                    ShowSpeechBubble(HoverQuotes[(_quoteIdx++) % HoverQuotes.Length], 2100);
                }
            }
        }

        private void OnChibiMouseLeave(object sender, MouseEventArgs e)
        {
            _hovering = false;
            _patLastX = -1.0;
            _patDir = 0;
            _patFlips = 0;
        }

        private void OnChibiMouseMove(object sender, MouseEventArgs e)
        {
            if (_dragging) return;
            Point p = e.GetPosition(_chibiHost);
            double w = VisualWidthDip;
            double h = VisualHeightDip;
            if (w > 1) _hoverRelX = Math.Max(0.0, Math.Min(1.0, p.X / w));

            // Headpat rub detector: gentle horizontal petting over her head (top 55% of sprite)
            if (p.Y >= 0 && p.Y <= h * 0.56)
            {
                DateTime now = DateTime.UtcNow;
                if ((now - _patWindowStartUtc).TotalSeconds > 1.9)
                {
                    _patFlips = 0;
                    _patDir = 0;
                    _patWindowStartUtc = now;
                }
                if (_patLastX >= 0)
                {
                    double dx = p.X - _patLastX;
                    if (Math.Abs(dx) >= 4.5)
                    {
                        int dir = dx > 0 ? 1 : -1;
                        if (_patDir != 0 && dir != _patDir)
                        {
                            _patFlips++;
                            _spScaleX.Value += 0.045;
                            _spScaleY.Value -= 0.035;
                            if (_patFlips >= 3 && (now - _lastHeadpatUtc).TotalSeconds > 2.2)
                            {
                                _patFlips = 0;
                                TriggerHeadpatCelebration(null);
                            }
                        }
                        _patDir = dir;
                        _patLastX = p.X;
                    }
                }
                else
                {
                    _patLastX = p.X;
                    _patWindowStartUtc = now;
                }
            }
        }

        private void OnChibiMouseDown(object sender, MouseButtonEventArgs e)
        {
            _pointerDown = true;
            _dragging = false;
            _downPx = PointToScreen(e.GetPosition(this));
            _lastPx = _downPx;
            Mouse.Capture(this);
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_pointerDown || e.LeftButton != MouseButtonState.Pressed) return;
            Point cur = PointToScreen(e.GetPosition(this));
            if (!_dragging)
            {
                double dist = Math.Sqrt(Math.Pow(cur.X - _downPx.X, 2) + Math.Pow(cur.Y - _downPx.Y, 2));
                if (dist >= 5.0)
                {
                    _dragging = true;
                    WakeFromSleepIfNeeded();
                }
            }
            if (_dragging)
            {
                double dxDip = (cur.X - _lastPx.X) / _dpiScale;
                double dyDip = (cur.Y - _lastPx.Y) / _dpiScale;
                _lastPx = cur;

                // Picked-up swing physics proportional to horizontal drag speed
                double swing = Math.Max(-24.0, Math.Min(24.0, -dxDip * 1.8));
                _spTilt.Target = swing;

                _dragTrailAccum += Math.Abs(dxDip) + Math.Abs(dyDip);
                if (_dragTrailAccum >= 18.0)
                {
                    _dragTrailAccum = 0.0;
                    _fx.EmitDragTrail(PadLeftDip + VisualWidthDip * 0.5, PadTopDip + VisualHeightDip * 0.55);
                }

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
                // Soft elastic landing squash!
                TriggerJellySquash(0.18, 0.14, 35.0);
                if (DragCompleted != null) DragCompleted();
                return;
            }

            // Detect double-click for happy celebration spin!
            DateTime now = DateTime.UtcNow;
            bool isDoubleClick = (now - _lastClickUtc).TotalMilliseconds <= 360.0;
            _lastClickUtc = now;

            if (isDoubleClick)
            {
                TriggerHeadpatCelebration(null);
            }
            else
            {
                WakeFromSleepIfNeeded();
                TriggerJellySquash(0.18, 0.14, -55.0);
                _fx.EmitClickSparkles(PadLeftDip + VisualWidthDip * 0.5, PadTopDip + VisualHeightDip * 0.35);
            }

            if (BuddyClicked != null) BuddyClicked();
        }

        private void BuildContextMenu(FrameworkElement host)
        {
            ContextMenu menu = new ContextMenu();

            MenuItem mOpen = new MenuItem();
            mOpen.Header = "查看双模型池完整额度";
            mOpen.Click += delegate { if (BuddyClicked != null) BuddyClicked(); };
            menu.Items.Add(mOpen);

            MenuItem mPat = new MenuItem();
            mPat.Header = "摸摸头 · 触发开心彩蛋 ♥";
            mPat.Click += delegate { TriggerHeadpatCelebration(null); };
            menu.Items.Add(mPat);

            menu.Items.Add(new Separator());

            // Ambient Particles
            MenuItem mPart = new MenuItem();
            mPart.Header = "氛围粒子特效";
            _miPartSnow = MakeCheckItem("细雪（推荐 · 配雪边）", delegate { if (ParticleModeSelected != null) ParticleModeSelected("snow"); });
            _miPartStar = MakeCheckItem("星尘四芒星", delegate { if (ParticleModeSelected != null) ParticleModeSelected("stardust"); });
            _miPartSakura = MakeCheckItem("樱花花瓣", delegate { if (ParticleModeSelected != null) ParticleModeSelected("sakura"); });
            _miPartOff = MakeCheckItem("关闭常驻粒子", delegate { if (ParticleModeSelected != null) ParticleModeSelected("off"); });
            mPart.Items.Add(_miPartSnow); mPart.Items.Add(_miPartStar); mPart.Items.Add(_miPartSakura); mPart.Items.Add(_miPartOff);
            menu.Items.Add(mPart);

            // Vector Accessories
            MenuItem mAcc = new MenuItem();
            mAcc.Header = "精美矢量饰品";
            _miAccHalo = MakeCheckItem("星光光环（推荐）", delegate { if (AccessorySelected != null) AccessorySelected("halo"); });
            _miAccCrown = MakeCheckItem("星辰小皇冠", delegate { if (AccessorySelected != null) AccessorySelected("crown"); });
            _miAccRibbon = MakeCheckItem("玫瑰蝴蝶结", delegate { if (AccessorySelected != null) AccessorySelected("ribbon"); });
            _miAccGlasses = MakeCheckItem("星光小墨镜", delegate { if (AccessorySelected != null) AccessorySelected("glasses"); });
            _miAccNone = MakeCheckItem("原版无饰品", delegate { if (AccessorySelected != null) AccessorySelected("none"); });
            mAcc.Items.Add(_miAccHalo); mAcc.Items.Add(_miAccCrown); mAcc.Items.Add(_miAccRibbon); mAcc.Items.Add(_miAccGlasses); mAcc.Items.Add(_miAccNone);
            menu.Items.Add(mAcc);

            // Beijing Time Sleepy Mode
            MenuItem mSleep = new MenuItem();
            mSleep.Header = "深夜困困模式（北京时间）";
            _miSleepAuto = MakeCheckItem("自动（北京时间 23:30–06:00）", delegate { if (NightSleepModeSelected != null) NightSleepModeSelected("auto"); });
            _miSleepOn = MakeCheckItem("立即开启困困体验", delegate { if (NightSleepModeSelected != null) NightSleepModeSelected("on"); });
            _miSleepOff = MakeCheckItem("关闭深夜困困", delegate { if (NightSleepModeSelected != null) NightSleepModeSelected("off"); });
            mSleep.Items.Add(_miSleepAuto); mSleep.Items.Add(_miSleepOn); mSleep.Items.Add(_miSleepOff);
            menu.Items.Add(mSleep);

            _miAiFx = MakeCheckItem("AI 生成工作状态联动", delegate { if (AiActivityToggled != null) AiActivityToggled(!_aiActivityFx); });
            menu.Items.Add(_miAiFx);

            // Size
            MenuItem mSize = new MenuItem();
            mSize.Header = "猫娘体型";
            _miSizeSm = MakeCheckItem("小巧", delegate { if (ScaleSelected != null) ScaleSelected("sm"); });
            _miSizeMd = MakeCheckItem("标准（推荐）", delegate { if (ScaleSelected != null) ScaleSelected("md"); });
            _miSizeLg = MakeCheckItem("大号", delegate { if (ScaleSelected != null) ScaleSelected("lg"); });
            mSize.Items.Add(_miSizeSm); mSize.Items.Add(_miSizeMd); mSize.Items.Add(_miSizeLg);
            menu.Items.Add(mSize);

            menu.Items.Add(new Separator());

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

        private static MenuItem MakeCheckItem(string header, Action onClick)
        {
            MenuItem m = new MenuItem();
            m.Header = header;
            m.IsCheckable = false;
            m.Click += delegate { if (onClick != null) onClick(); };
            return m;
        }

        private void SyncMenuChecks()
        {
            if (_miPartSnow == null) return;
            _miPartSnow.IsChecked = _particleMode == "snow";
            _miPartStar.IsChecked = _particleMode == "stardust";
            _miPartSakura.IsChecked = _particleMode == "sakura";
            _miPartOff.IsChecked = _particleMode == "off";

            _miAccHalo.IsChecked = _accessory == "halo";
            _miAccCrown.IsChecked = _accessory == "crown";
            _miAccRibbon.IsChecked = _accessory == "ribbon";
            _miAccGlasses.IsChecked = _accessory == "glasses";
            _miAccNone.IsChecked = _accessory == "none";

            _miSleepAuto.IsChecked = _nightSleepMode == "auto";
            _miSleepOn.IsChecked = _nightSleepMode == "on";
            _miSleepOff.IsChecked = _nightSleepMode == "off";

            _miAiFx.IsChecked = _aiActivityFx;

            _miSizeSm.IsChecked = _scaleMode == "sm";
            _miSizeMd.IsChecked = _scaleMode == "md";
            _miSizeLg.IsChecked = _scaleMode == "lg";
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
            if (_scaleMode == "sm") { _chibiHost.Width = 50; _chibiHost.Height = 68; }
            else if (_scaleMode == "lg") { _chibiHost.Width = 74; _chibiHost.Height = 100; }
            else { _chibiHost.Width = 62; _chibiHost.Height = 84; }

            _fx.SetSpriteSize(_chibiHost.Width, _chibiHost.Height);
            SyncMenuChecks();
        }

        public void ApplyEffectsConfig(string particleMode, string accessory, string nightSleepMode, bool aiActivityFx)
        {
            _particleMode = (particleMode == "stardust" || particleMode == "sakura" || particleMode == "off") ? particleMode : "snow";
            _accessory = (accessory == "crown" || accessory == "ribbon" || accessory == "glasses" || accessory == "none") ? accessory : "halo";
            _nightSleepMode = (nightSleepMode == "on" || nightSleepMode == "off") ? nightSleepMode : "auto";
            _aiActivityFx = aiActivityFx;

            if (_nightSleepMode == "on") _wokenUntilUtc = DateTime.MinValue;
            _fx.SetParticleMode(_particleMode);
            _fx.SetAccessory(_accessory);
            SyncMenuChecks();
        }

        public void ApplyTheme(BuddyPalette palette)
        {
            _palette = palette;
            _bubble.Background = palette.BubbleBg;
            _bubble.BorderBrush = palette.BubbleBorder;
            _bubbleText.Foreground = palette.TextPrimary;
            _lastAuraKey = "";
            if (_lastSnap != null) RenderSnapshot(_lastSnap);
        }

        public void RenderSnapshot(BuddySnapshotDto snap)
        {
            if (snap == null) return;
            _lastSnap = snap;

            // 1. Update quota state + detect quota reset celebration + low-battery warning
            QuotaStateDto q = snap.Quota;
            if (string.IsNullOrEmpty(_demoState) && q != null && q.Available && q.FiveHour != null)
            {
                _hasOfficialQuota = true;
                double pct5 = Math.Max(0.0, Math.Min(100.0, q.FiveHour.RemainingPercent));

                // Quota reset celebration! (jumped up >= 18% to >= 85%)
                if (_prevRemaining5h >= 0.0 && (pct5 - _prevRemaining5h) >= 18.0 && pct5 >= 85.0)
                {
                    TriggerJellySquash(0.20, 0.16, -95.0);
                    _fx.EmitQuotaResetFirework(PadLeftDip + VisualWidthDip * 0.5, PadTopDip + VisualHeightDip * 0.25);
                    ShowSpeechBubble("满血复活啦！5H 额度已重置 ✦", 3600);
                }
                else if (pct5 <= 25.0 && (_prevRemaining5h > 25.0 || (DateTime.UtcNow - _lastLowWarnUtc).TotalMinutes > 15.0))
                {
                    _lastLowWarnUtc = DateTime.UtcNow;
                    if (!IsCurrentlySleepy())
                    {
                        ShowSpeechBubble(string.Format("5H 只剩 {0:0}% 快没电啦喵⚡", Math.Round(pct5)), 3000);
                    }
                }

                _prevRemaining5h = pct5;
                _curRemaining5h = pct5;

                string rst5 = string.IsNullOrEmpty(q.FiveHour.ResetShort) ? "" : (" · " + q.FiveHour.ResetShort + "后重置");
                double pct7 = q.SevenDay != null ? q.SevenDay.RemainingPercent : 100.0;
                string sleepNote = IsCurrentlySleepy()
                    ? string.Format("\n☾ 深夜困困中（北京时间 {0:HH:mm}）· 点我叫醒", DateTime.UtcNow.AddHours(8))
                    : "\n摸摸头 / 双击有彩蛋 · 右键可换饰品与粒子";
                _chibiHost.ToolTip = string.Format("Gemini 猫娘 · 点击展开双池完整额度\n当前池 5H 剩 {0:0.#}%{1} · 7D 剩 {2:0.#}%{3}",
                    pct5, rst5, pct7, sleepNote);
            }
            else if (string.IsNullOrEmpty(_demoState))
            {
                _hasOfficialQuota = false;
                _curRemaining5h = 100.0;
                _chibiHost.ToolTip = "Gemini 猫娘 · 点击查看完整模型额度\n摸摸头 / 双击有彩蛋 · 右键可换饰品与粒子";
            }

            // 2. Track lightweight AI working / reply finished animation pulse
            if (snap.Activity != null && string.IsNullOrEmpty(_demoState))
            {
                bool nowWorking = string.Equals(snap.Activity.State, "working", StringComparison.OrdinalIgnoreCase);
                if (_aiActivityFx && _prevPlannerCount >= 0 && !nowWorking && _isAiWorking && snap.Activity.PlannerCount > _prevPlannerCount)
                {
                    if (!IsCurrentlySleepy())
                    {
                        TriggerJellySquash(0.14, 0.11, -72.0);
                        _fx.EmitWorkDoneSpark(PadLeftDip + VisualWidthDip * 0.5, PadTopDip + VisualHeightDip * 0.28);
                    }
                }
                _isAiWorking = nowWorking;
                _prevPlannerCount = snap.Activity.PlannerCount;
            }
        }
    }
}
