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

        // Right-click opens the dual-pool quota & settings popover; left-click is pure interaction!
        public event Action QuotaPanelRequested;
        public event Action<double, double> DragDeltaDip;
        public event Action DragCompleted;

        private static readonly string[] PokeQuotes = new string[]
        {
            "喵~ 有什么事嘛 ✦",
            "戳我一下，星光加满 ♥",
            "右键点我可以看双池额度哦 ✦",
            "嘿咻~ 弹性满分喵 ♪"
        };

        private static readonly string[] HeadpatQuotes = new string[]
        {
            "再摸头额度也不会涨哦~ ✦",
            "呼噜呼噜… 星光能量充能中 ♥",
            "好痒呀喵！帮你盯着 5H 额度呢 ✦",
            "哈吉米开心转圈圈 ♪",
            "摸够啦就继续写代码吧喵 ♥"
        };

        private static readonly string[] LateNightRestQuotes = new string[]
        {
            "已经北京时间 {0:HH:mm} 啦，快去抱被子睡觉觉喵 ☾",
            "都 {0:HH:mm} 啦~ 代码明天再写，熬夜会变累喵 ♥",
            "哈吉米都困成小团子啦（{0:HH:mm}），早点休息好不好 ☾",
            "深夜 {0:HH:mm} 提醒：喝口温水，准备钻被窝啦喵 ♪",
            "都熬到 {0:HH:mm} 啦，再不睡猫娘要监督你关电脑咯 ♥",
            "北京时间 {0:HH:mm} · 眼睛辛苦啦，快闭眼休息吧喵 ☾"
        };

        private static readonly string[] AiWorkingQuotes = new string[]
        {
            "正在全力思考中，请稍等一下喵 ✦",
            "敲敲键盘… 星光算力全开中 ♪",
            "哈吉米在帮你加速搬砖啦 ♥",
            "大脑高速运转中… 马上就好喵 ✦",
            "认真干活中，给主人端杯奶茶 ♪",
            "噼里啪啦… 灵感源源不断涌出来啦 ✦"
        };

        private static readonly string[] AiWorkDoneQuotes = new string[]
        {
            "大功告成啦！主人快来看看喵 ✦",
            "搞定咯~ 哈吉米是不是超棒的 ♥",
            "完成任务！求摸摸头夸夸喵 ♪",
            "写完啦！热腾腾的回复出炉 ✦",
            "叮咚~ 干完活啦，好耶 ♥",
            "圆满完成！随时准备下一轮喵 ♪"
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
        private DateTime _lastLowWarnUtc = DateTime.MinValue;
        private DateTime _lastNightRemindUtc = DateTime.MinValue;
        private DateTime _lastWorkChatUtc = DateTime.MinValue;
        private DateTime _workStartUtc = DateTime.MinValue;
        private DateTime _wokenUntilUtc = DateTime.MinValue;
        private int _nightQuoteIdx = 0;
        private int _workQuoteIdx = 0;
        private int _doneQuoteIdx = 0;

        // Headpat rub detector (horizontal back-and-forth over top half of head)
        private double _patLastX = -1.0;
        private int _patDir = 0;
        private int _patFlips = 0;
        private DateTime _patWindowStartUtc = DateTime.MinValue;
        private DateTime _lastHeadpatUtc = DateTime.MinValue;
        private int _quoteIdx = 0;
        private int _pokeIdx = 0;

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
        private bool _workSessionHadNewReply = false;
        private string _lastAuraKey = "";

        private string _demoState = "";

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

            _particleCanvas = new Canvas();
            _particleCanvas.IsHitTestVisible = false;
            _particleCanvas.ClipToBounds = false;
            _rootGrid.Children.Add(_particleCanvas);

            Grid inner = new Grid();
            inner.Margin = new Thickness(PadLeftDip, PadTopDip, PadRightDip, PadBottomDip);
            inner.ClipToBounds = false;

            // Standalone Gemini Catgirl Chibi Companion (NO hover tooltip text, NO default card)
            _chibiHost = new Grid();
            _chibiHost.Width = 62;
            _chibiHost.Height = 84;
            _chibiHost.VerticalAlignment = VerticalAlignment.Bottom;
            _chibiHost.HorizontalAlignment = HorizontalAlignment.Center;
            _chibiHost.Cursor = Cursors.Hand;
            _chibiHost.ClipToBounds = false;
            _chibiHost.ToolTip = null;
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

            _charOverlayCanvas = new Canvas();
            _charOverlayCanvas.IsHitTestVisible = false;
            _charOverlayCanvas.ClipToBounds = false;
            _chibiHost.Children.Add(_charOverlayCanvas);

            _fx = new BuddyEffectsLayer(_particleCanvas, _charOverlayCanvas);

            // Brief frosted speech bubble (ONLY on explicit click/headpat/quota alerts — NEVER on hover!)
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
            _chibiHost.MouseRightButtonUp += OnChibiRightClick;

            inner.Children.Add(_chibiHost);
            inner.Children.Add(_bubble);
            _rootGrid.Children.Add(inner);
            Content = _rootGrid;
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
            // Strictly 23:00 to 05:00 Beijing Time (UTC+8)
            return (bj.Hour >= 23) || (bj.Hour < 5);
        }

        private string NextLateNightQuote()
        {
            DateTime bj = DateTime.UtcNow.AddHours(8);
            string tpl = LateNightRestQuotes[(_nightQuoteIdx++) % LateNightRestQuotes.Length];
            return string.Format(tpl, bj);
        }

        private void MaybeShowLateNightReminder(double cooldownSeconds)
        {
            if (!IsBeijingLateNight() && _demoState != "sleep") return;
            DateTime now = DateTime.UtcNow;
            if ((now - _lastNightRemindUtc).TotalSeconds < cooldownSeconds) return;
            _lastNightRemindUtc = now;
            ShowSpeechBubble(NextLateNightQuote(), 4200);
        }

        private bool IsCurrentlySleepy()
        {
            if (_demoState == "sleep") return true;
            if (_demoState == "low" || _demoState == "caution" || _demoState == "working" || _demoState == "celebrate") return false;
            if (!IsBeijingLateNight()) return false;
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

            double targetSx = 1.0;
            double targetSy = 1.0;
            double targetHop = 0.0;
            double targetTilt = 0.0;

            if (_dragging)
            {
                targetSx = 0.93;
                targetSy = 1.07;
                targetHop = -5.0;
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
                double slow = Math.Sin(_elapsed * 1.6);
                targetSx = 1.0 + 0.015 * slow;
                targetSy = 0.985 - 0.020 * slow;
                targetHop = 1.2 + 0.8 * slow;
                double nodCycle = (_elapsed * 0.28) % 1.0;
                targetTilt = nodCycle < 0.78 ? (nodCycle / 0.78) * 5.8 : (5.8 * (1.0 - (nodCycle - 0.78) / 0.22));
            }
            else if (working)
            {
                // Distinct, energetic happy typing/cheering rhythm while AI is working!
                double beat = Math.Sin(_elapsed * 6.4);
                targetSx = 1.0 - 0.036 * beat;
                targetSy = 1.0 + 0.042 * beat;
                targetHop = -2.2 - Math.Abs(beat) * 4.4;
                targetTilt = Math.Sin(_elapsed * 3.2) * 4.5;
            }
            else
            {
                double br = Math.Sin(_elapsed * 2.2);
                targetSx = 1.0 - 0.014 * br;
                targetSy = 1.0 + 0.018 * br;
                targetHop = -1.8 + (-1.8 * br);
                targetTilt = Math.Sin(_elapsed * 1.4) * 1.8;
            }

            double shiverX = 0.0;
            if (isLow && !_dragging)
            {
                double cyc = _elapsed % 3.2;
                if (cyc < 0.45) shiverX = Math.Sin(_elapsed * 58.0) * 1.4;
            }

            _spScaleX.Target = targetSx;
            _spScaleY.Target = targetSy;
            _spHopY.Target = targetHop;
            if (!_dragging) _spTilt.Target = targetTilt;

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

            bool recentPat = (now - _lastHeadpatUtc).TotalSeconds < 3.5;
            _fx.SetBlushTarget(recentPat ? 0.92 : (_hovering ? 0.48 : (sleepy ? 0.25 : 0.0)));

            // Sync aura glow color smoothly (only recreate frozen effect on state change)
            UpdateAuraEffect(sleepy, working);

            // Gentle periodic rest reminder while actively using Antigravity during Beijing 23:00-05:00
            if (IsVisible && IsBeijingLateNight() && _elapsed > 3.0)
            {
                MaybeShowLateNightReminder(720.0); // Every 12 minutes while awake in foreground
            }

            // Periodic cute working chatter while AI is actively working (every ~12s)
            if (IsVisible && working && !sleepy && !_dragging && _workStartUtc > DateTime.MinValue)
            {
                double workingSecs = (now - _workStartUtc).TotalSeconds;
                double sinceChat = (now - _lastWorkChatUtc).TotalSeconds;
                if (workingSecs >= 1.5 && sinceChat >= 12.0 && _bubble.Visibility != Visibility.Visible)
                {
                    _lastWorkChatUtc = now;
                    TriggerJellySquash(0.08, 0.06, -34.0);
                    ShowSpeechBubble(AiWorkingQuotes[(_workQuoteIdx++) % AiWorkingQuotes.Length], 3200);
                }
            }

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
                c = BuddyPalette.Hex("#38BDF8", Colors.DeepSkyBlue);
                blur = 16.0;
                op = _palette.IsDark ? 0.84 : 0.45;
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

        public void TriggerJellySquash(double sxBoost, double syDrop, double hopVel)
        {
            _spScaleX.Value += sxBoost;
            _spScaleY.Value -= syDrop;
            _spHopY.Velocity += hopVel;
        }

        private bool WakeFromSleepIfNeeded()
        {
            if (IsBeijingLateNight() || _demoState == "sleep")
            {
                _wokenUntilUtc = DateTime.UtcNow.AddSeconds(45);
                _lastNightRemindUtc = DateTime.UtcNow;
                ShowSpeechBubble(NextLateNightQuote(), 3800);
                return true;
            }
            return false;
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
            ShowSpeechBubble(msg, 2600);
        }

        private void OnChibiMouseEnter(object sender, MouseEventArgs e)
        {
            // Pure visual response on hover — ZERO hover text / tooltip!
            _hovering = true;
            _patLastX = -1.0;
            _patDir = 0;
            _patFlips = 0;
            _spHopY.Velocity -= 42.0;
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

            // Headpat rub detector: gentle horizontal petting over her head (top 56% of sprite)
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

        private void OnChibiRightClick(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            HideSpeechBubble();
            TriggerJellySquash(0.10, 0.08, -32.0);
            if (QuotaPanelRequested != null) QuotaPanelRequested();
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
                TriggerJellySquash(0.18, 0.14, 35.0);
                if (DragCompleted != null) DragCompleted();
                return;
            }

            // Left-click is PURE INTERACTION (never opens quota popover!)
            DateTime now = DateTime.UtcNow;
            bool isDoubleClick = (now - _lastClickUtc).TotalMilliseconds <= 360.0;
            _lastClickUtc = now;

            if (isDoubleClick)
            {
                TriggerHeadpatCelebration(null);
            }
            else
            {
                bool woke = WakeFromSleepIfNeeded();
                TriggerJellySquash(0.20, 0.16, -70.0);
                _fx.EmitClickSparkles(PadLeftDip + VisualWidthDip * 0.5, PadTopDip + VisualHeightDip * 0.35);
                if (!woke)
                {
                    ShowSpeechBubble(PokeQuotes[(_pokeIdx++) % PokeQuotes.Length], 1900);
                }
            }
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

        public void HideSpeechBubble()
        {
            if (_bubbleTimer != null) _bubbleTimer.Stop();
            if (_bubble != null) _bubble.Visibility = Visibility.Collapsed;
        }

        public void ApplyScale(string mode)
        {
            _scaleMode = (mode == "sm" || mode == "lg") ? mode : "md";
            if (_scaleMode == "sm") { _chibiHost.Width = 50; _chibiHost.Height = 68; }
            else if (_scaleMode == "lg") { _chibiHost.Width = 74; _chibiHost.Height = 100; }
            else { _chibiHost.Width = 62; _chibiHost.Height = 84; }

            _fx.SetSpriteSize(_chibiHost.Width, _chibiHost.Height);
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

            QuotaStateDto q = snap.Quota;
            if (string.IsNullOrEmpty(_demoState) && q != null && q.Available && q.FiveHour != null)
            {
                _hasOfficialQuota = true;
                double pct5 = Math.Max(0.0, Math.Min(100.0, q.FiveHour.RemainingPercent));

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
            }
            else if (string.IsNullOrEmpty(_demoState))
            {
                _hasOfficialQuota = false;
                _curRemaining5h = 100.0;
            }

            if (snap.Activity != null && string.IsNullOrEmpty(_demoState))
            {
                bool nowWorking = string.Equals(snap.Activity.State, "working", StringComparison.OrdinalIgnoreCase);
                bool gotNewReply = _prevPlannerCount >= 0 && snap.Activity.PlannerCount > _prevPlannerCount;
                if (gotNewReply) _workSessionHadNewReply = true;

                if (nowWorking && !_isAiWorking)
                {
                    _workStartUtc = DateTime.UtcNow;
                    if (IsBeijingLateNight())
                    {
                        MaybeShowLateNightReminder(480.0);
                    }
                    else if ((DateTime.UtcNow - _lastWorkChatUtc).TotalSeconds >= 8.0)
                    {
                        _lastWorkChatUtc = DateTime.UtcNow;
                        TriggerJellySquash(0.10, 0.08, -42.0);
                        ShowSpeechBubble(AiWorkingQuotes[(_workQuoteIdx++) % AiWorkingQuotes.Length], 3000);
                    }
                }
                else if (nowWorking && IsBeijingLateNight())
                {
                    MaybeShowLateNightReminder(480.0);
                }

                // Transition from working -> idle (or instant finish) after a real reply: BIG celebration + cute completion line!
                if (_aiActivityFx && !nowWorking && _workSessionHadNewReply)
                {
                    _workSessionHadNewReply = false;
                    _workStartUtc = DateTime.MinValue;
                    _lastHeadpatUtc = DateTime.UtcNow; // Rosy proud blush for 3.5s
                    TriggerJellySquash(0.22, 0.17, -108.0);
                    _spSpin.Reset(0.0);
                    _spSpin.Target = 360.0;
                    _spinning = true;
                    _fx.EmitWorkDoneSpark(PadLeftDip + VisualWidthDip * 0.5, PadTopDip + VisualHeightDip * 0.26);

                    if (IsBeijingLateNight())
                    {
                        _lastNightRemindUtc = DateTime.UtcNow;
                        ShowSpeechBubble(NextLateNightQuote(), 4000);
                    }
                    else
                    {
                        ShowSpeechBubble(AiWorkDoneQuotes[(_doneQuoteIdx++) % AiWorkDoneQuotes.Length], 3600);
                    }
                }
                else if (!nowWorking)
                {
                    _workStartUtc = DateTime.MinValue;
                }

                _isAiWorking = nowWorking;
                _prevPlannerCount = snap.Activity.PlannerCount;
            }
        }
    }
}
