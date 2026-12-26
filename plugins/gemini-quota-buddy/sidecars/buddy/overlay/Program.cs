using System;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace GeminiQuotaBuddy
{
    public static class Program
    {
        // Anchored directly to the top-right snow ledge of Antigravity's chat composer box
        private const double SidebarEstimateDip = 10.0;
        private const double ComposerHalfWidthDip = 374.0;
        private const double ComposerTopFromBottomDip = 120.0;

        private static int _port = 0;
        private static string _token = "";
        private static int _parentPid = 0;
        private static bool _openPopoverOnStart = false;
        private static string _demoState = "";
        private static string _demoAccessory = "";
        private static string _demoParticle = "";

        private static BuddyApiClient _api;
        private static BuddyWindow _buddy;
        private static QuotaPopoverWindow _popover;
        private static TrayManager _tray;

        private static BuddySnapshotDto _latestSnap;
        private static TargetWindowInfo _lastTarget;
        private static string _themeMode = "dark";
        private static string _scaleMode = "md";
        private static string _particleMode = "snow";
        private static string _accessory = "halo";
        private static string _nightSleepMode = "auto";
        private static bool _aiActivityFx = true;
        private static double _offsetX = 0.0;
        private static double _offsetY = 0.0;
        private static bool _userHidden = false;
        private static bool _pollInFlight = false;
        private static bool _hydrated = false;
        private static bool _userExited = false;

        [STAThread]
        public static int Main(string[] args)
        {
            WindowTracker.EnablePerMonitorDpi();
            ParseArgs(args);
            if (_port <= 0) return 1;

            bool createdNew;
            using (Mutex single = new Mutex(true, "Local\\AntigravityGeminiQuotaBuddyOverlay", out createdNew))
            {
                if (!createdNew) return 0;

                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

                _api = new BuddyApiClient(_port, _token);
                _buddy = new BuddyWindow();
                _popover = new QuotaPopoverWindow();
                _tray = new TrayManager();

                WireEvents(app);

                if (!string.IsNullOrEmpty(_demoAccessory)) _accessory = _demoAccessory;
                if (!string.IsNullOrEmpty(_demoParticle)) _particleMode = _demoParticle;
                _buddy.ApplyEffectsConfig(_particleMode, _accessory, _nightSleepMode, _aiActivityFx);
                if (!string.IsNullOrEmpty(_demoState)) _buddy.SetDemoState(_demoState);

                _buddy.Show();
                _buddy.Hide();

                DispatcherTimer trackTimer = new DispatcherTimer();
                trackTimer.Interval = TimeSpan.FromMilliseconds(35);
                trackTimer.Tick += delegate { TickTrack(); };
                trackTimer.Start();

                DispatcherTimer pollTimer = new DispatcherTimer();
                pollTimer.Interval = TimeSpan.FromMilliseconds(2000);
                pollTimer.Tick += delegate { PollAsync(false); };
                pollTimer.Start();

                DispatcherTimer watchdog = new DispatcherTimer();
                watchdog.Interval = TimeSpan.FromMilliseconds(2000);
                watchdog.Tick += delegate
                {
                    if (_parentPid > 0 && !WindowTracker.IsProcessAlive(_parentPid))
                    {
                        ShutdownClean(app, false);
                    }
                };
                watchdog.Start();

                TickTrack();
                PollAsync(false);

                app.Run();
                return _userExited ? 42 : 0;
            }
        }

        private static void ParseArgs(string[] args)
        {
            string envToken = Environment.GetEnvironmentVariable("BUDDY_TOKEN");
            if (!string.IsNullOrEmpty(envToken))
            {
                _token = envToken;
                try { Environment.SetEnvironmentVariable("BUDDY_TOKEN", null); } catch { }
            }

            if (args == null) return;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (a == "--port" && i + 1 < args.Length) int.TryParse(args[++i], out _port);
                else if (a == "--parent-pid" && i + 1 < args.Length) int.TryParse(args[++i], out _parentPid);
                else if (a == "--open-popover") _openPopoverOnStart = true;
                else if (a == "--demo-state" && i + 1 < args.Length) _demoState = args[++i];
                else if (a == "--demo-accessory" && i + 1 < args.Length) _demoAccessory = args[++i];
                else if (a == "--demo-particle" && i + 1 < args.Length) _demoParticle = args[++i];
            }
        }

        private static void WireEvents(Application app)
        {
            _buddy.BuddyClicked += delegate { TogglePopover(); };
            _buddy.DragDeltaDip += delegate (double dx, double dy)
            {
                _offsetX = Math.Max(-1400.0, Math.Min(1400.0, _offsetX + dx));
                _offsetY = Math.Max(-900.0, Math.Min(200.0, _offsetY + dy));
                PositionWindows(_lastTarget);
            };
            _buddy.DragCompleted += delegate
            {
                PersistJson(string.Format("{{\"offsetX\":{0},\"offsetY\":{1}}}", (int)Math.Round(_offsetX), (int)Math.Round(_offsetY)));
            };
            _buddy.ResetPositionRequested += delegate { ResetPosition(); };
            _buddy.ToggleThemeRequested += delegate { ToggleTheme(); };
            _buddy.RefreshRequested += delegate { PollAsync(true); };
            _buddy.HideRequested += delegate { ToggleHidden(); };
            _buddy.ScaleSelected += delegate (string sc) { SetScale(sc); };
            _buddy.ParticleModeSelected += delegate (string pm) { SetParticleMode(pm); };
            _buddy.AccessorySelected += delegate (string acc) { SetAccessory(acc); };
            _buddy.NightSleepModeSelected += delegate (string ns) { SetNightSleepMode(ns); };
            _buddy.AiActivityToggled += delegate (bool on) { SetAiActivityFx(on); };

            _popover.ToggleThemeRequested += delegate { ToggleTheme(); };
            _popover.RefreshRequested += delegate { PollAsync(true); };
            _popover.ResetPositionRequested += delegate { ResetPosition(); };
            _popover.ScaleSelected += delegate (string sc) { SetScale(sc); };
            _popover.ParticleModeSelected += delegate (string pm) { SetParticleMode(pm); };
            _popover.AccessorySelected += delegate (string acc) { SetAccessory(acc); };
            _popover.NightSleepModeSelected += delegate (string ns) { SetNightSleepMode(ns); };

            _tray.TogglePopoverRequested += delegate
            {
                if (_userHidden) ToggleHidden();
                TogglePopover();
            };
            _tray.HeadpatRequested += delegate
            {
                if (_userHidden) ToggleHidden();
                _buddy.TriggerHeadpatCelebration(null);
            };
            _tray.ToggleThemeRequested += delegate { ToggleTheme(); };
            _tray.ResetPositionRequested += delegate { ResetPosition(); };
            _tray.ToggleVisibilityRequested += delegate { ToggleHidden(); };
            _tray.RefreshRequested += delegate { PollAsync(true); };
            _tray.ExitRequested += delegate { ShutdownClean(app, true); };
        }

        private static void ShutdownClean(Application app, bool byUser)
        {
            _userExited = byUser;
            try { if (_tray != null) _tray.Dispose(); } catch { }
            try { if (_popover != null) _popover.Close(); } catch { }
            try { if (_buddy != null) _buddy.Close(); } catch { }
            try { app.Shutdown(); } catch { }
        }

        private static void SetScale(string sc)
        {
            _scaleMode = (sc == "sm" || sc == "lg") ? sc : "md";
            _buddy.ApplyScale(_scaleMode);
            PositionWindows(_lastTarget);
            PersistAndRefresh(string.Format("{{\"scale\":\"{0}\"}}", _scaleMode));
        }

        private static void SetParticleMode(string pm)
        {
            _particleMode = (pm == "stardust" || pm == "sakura" || pm == "off") ? pm : "snow";
            _buddy.ApplyEffectsConfig(_particleMode, _accessory, _nightSleepMode, _aiActivityFx);
            string label = _particleMode == "snow" ? "已切换：细雪飘落 ❄"
                : (_particleMode == "sakura" ? "已切换：樱花漫舞 🌸"
                : (_particleMode == "stardust" ? "已切换：星尘四芒星 ✦" : "已关闭常驻粒子"));
            _buddy.ShowSpeechBubble(label, 2000);
            PersistAndRefresh(string.Format("{{\"particleMode\":\"{0}\"}}", _particleMode));
        }

        private static void SetAccessory(string acc)
        {
            _accessory = (acc == "crown" || acc == "ribbon" || acc == "glasses" || acc == "none") ? acc : "halo";
            _buddy.ApplyEffectsConfig(_particleMode, _accessory, _nightSleepMode, _aiActivityFx);
            string label = _accessory == "halo" ? "戴上星光光环啦 ✦"
                : (_accessory == "crown" ? "戴上星辰小皇冠 ♛"
                : (_accessory == "ribbon" ? "别上玫瑰蝴蝶结 🎀"
                : (_accessory == "glasses" ? "酷酷星光墨镜就位 😎" : "恢复原版造型喵")));
            _buddy.ShowSpeechBubble(label, 2100);
            PersistAndRefresh(string.Format("{{\"accessory\":\"{0}\"}}", _accessory));
        }

        private static void SetNightSleepMode(string ns)
        {
            _nightSleepMode = (ns == "on" || ns == "off") ? ns : "auto";
            _buddy.ApplyEffectsConfig(_particleMode, _accessory, _nightSleepMode, _aiActivityFx);
            DateTime bj = DateTime.UtcNow.AddHours(8);
            string label = _nightSleepMode == "on" ? "呼呼…进入困困待机 ☾"
                : (_nightSleepMode == "off" ? "深夜困困模式已关闭"
                : string.Format("自动深夜模式（北京时间 {0:HH:mm}）☾", bj));
            _buddy.ShowSpeechBubble(label, 2300);
            PersistAndRefresh(string.Format("{{\"nightSleepMode\":\"{0}\"}}", _nightSleepMode));
        }

        private static void SetAiActivityFx(bool on)
        {
            _aiActivityFx = on;
            _buddy.ApplyEffectsConfig(_particleMode, _accessory, _nightSleepMode, _aiActivityFx);
            _buddy.ShowSpeechBubble(on ? "已开启 AI 干活联动 ✦" : "已关闭 AI 干活联动", 1900);
            PersistAndRefresh(string.Format("{{\"aiActivityFx\":{0}}}", on ? "true" : "false"));
        }

        private static void ToggleTheme()
        {
            _themeMode = _themeMode == "light" ? "dark" : "light";
            BuddyPalette pal = _themeMode == "light" ? BuddyPalette.CreateLight() : BuddyPalette.CreateDark();
            _buddy.ApplyTheme(pal);
            _popover.ApplyTheme(pal);
            PersistJson(string.Format("{{\"theme\":\"{0}\"}}", _themeMode));
        }

        private static void ResetPosition()
        {
            _offsetX = 0.0;
            _offsetY = 0.0;
            PositionWindows(_lastTarget);
            PersistJson("{\"offsetX\":0,\"offsetY\":0}");
        }

        private static void ToggleHidden()
        {
            _userHidden = !_userHidden;
            _tray.SetHiddenState(_userHidden);
            if (_userHidden)
            {
                if (_popover.IsVisible) _popover.Hide();
                if (_buddy.IsVisible) _buddy.Hide();
            }
            else
            {
                TickTrack();
            }
            PersistJson(string.Format("{{\"hidden\":{0}}}", _userHidden ? "true" : "false"));
        }

        private static void TogglePopover()
        {
            if (_popover.IsVisible)
            {
                _popover.Hide();
                return;
            }
            if (_latestSnap != null)
            {
                _popover.RenderSnapshot(_latestSnap);
                if (_latestSnap.Quota != null && _latestSnap.Quota.Available && _latestSnap.Quota.FiveHour != null)
                {
                    double p5 = _latestSnap.Quota.FiveHour.RemainingPercent;
                    string msg = p5 <= 25.0
                        ? string.Format("5H 只剩 {0:0}% 啦喵⚡", Math.Round(p5))
                        : string.Format("5H 剩 {0:0}% · 算力充足喵✦", Math.Round(p5));
                    _buddy.ShowSpeechBubble(msg, 2400);
                }
            }
            _popover.Show();
            _popover.UpdateLayout();
            PositionPopover();
            _popover.Activate();
            PollAsync(false);
        }

        private static async void PersistJson(string json)
        {
            try { await _api.PostSettingsJsonAsync(json); } catch { }
        }

        private static async void PersistAndRefresh(string json)
        {
            try
            {
                await _api.PostSettingsJsonAsync(json);
                PollAsync(false);
            }
            catch { }
        }

        private static void TickTrack()
        {
            IntPtr bh = new WindowInteropHelper(_buddy).Handle;
            IntPtr ph = new WindowInteropHelper(_popover).Handle;
            TargetWindowInfo target = WindowTracker.FindAntigravityWindow(bh, ph);
            _lastTarget = target;

            if (!target.Found || !target.VisibleToUser || _userHidden)
            {
                if (_buddy.IsVisible) _buddy.Hide();
                if (_popover.IsVisible && !target.VisibleToUser) _popover.Hide();
                return;
            }

            _buddy.SetDpiScale(target.DpiScale);
            PositionWindows(target);
            if (!_buddy.IsVisible) _buddy.Show();
        }

        private static void PositionWindows(TargetWindowInfo target)
        {
            if (!target.Found) return;

            double sidebar = target.WidthDip >= 880.0 ? SidebarEstimateDip : 0.0;
            double chatAreaW = Math.Max(320.0, target.WidthDip - sidebar);
            double chatCenterX = target.LeftDip + sidebar + (chatAreaW / 2.0);
            double halfComposer = Math.Min(ComposerHalfWidthDip, Math.Max(180.0, (chatAreaW - 48.0) / 2.0));
            double composerRightX = chatCenterX + halfComposer;

            double visW = _buddy.VisualWidthDip;
            double visH = _buddy.VisualHeightDip;

            double desiredVisualLeft = composerRightX - visW - 10.0 + _offsetX;
            double desiredVisualTop = target.BottomDip - ComposerTopFromBottomDip - visH + _offsetY;

            double minL = target.LeftDip + 12.0;
            double maxL = target.RightDip - visW - 12.0;
            if (maxL < minL) maxL = minL;
            double minT = target.TopDip + 44.0;
            double maxT = target.BottomDip - visH - 6.0;
            if (maxT < minT) maxT = minT;

            double clampedL = Math.Max(minL, Math.Min(maxL, desiredVisualLeft));
            double clampedT = Math.Max(minT, Math.Min(maxT, desiredVisualTop));

            double winL = clampedL - BuddyWindow.PadLeftDip;
            double winT = clampedT - BuddyWindow.PadTopDip;

            if (Math.Abs(_buddy.Left - winL) > 0.4) _buddy.Left = winL;
            if (Math.Abs(_buddy.Top - winT) > 0.4) _buddy.Top = winT;

            if (_popover.IsVisible) PositionPopover();
        }

        private static void PositionPopover()
        {
            if (!_lastTarget.Found) return;

            double buddyRight = _buddy.Left + BuddyWindow.PadLeftDip + _buddy.VisualWidthDip;
            double buddyTop = _buddy.Top + BuddyWindow.PadTopDip;
            double popH = _popover.ActualHeight > 60 ? (_popover.ActualHeight - QuotaPopoverWindow.ShadowMarginDip * 2) : 440.0;

            double popVisualLeft = buddyRight - QuotaPopoverWindow.CardWidthDip;
            double popVisualTop = buddyTop - popH - 12.0;

            double minL = _lastTarget.LeftDip + 10.0;
            double maxL = _lastTarget.RightDip - QuotaPopoverWindow.CardWidthDip - 10.0;
            if (maxL < minL) maxL = minL;
            popVisualLeft = Math.Max(minL, Math.Min(maxL, popVisualLeft));

            double minT = _lastTarget.TopDip + 44.0;
            if (popVisualTop < minT) popVisualTop = minT;

            double targetL = popVisualLeft - QuotaPopoverWindow.ShadowMarginDip;
            double targetT = popVisualTop - QuotaPopoverWindow.ShadowMarginDip;

            if (Math.Abs(_popover.Left - targetL) > 0.4) _popover.Left = targetL;
            if (Math.Abs(_popover.Top - targetT) > 0.4) _popover.Top = targetT;
        }

        private static async void PollAsync(bool force)
        {
            if (_pollInFlight && !force) return;
            _pollInFlight = true;
            try
            {
                BuddySnapshotDto snap = force ? await _api.RefreshAsync() : await _api.GetSnapshotAsync();
                if (snap == null) return;
                _latestSnap = snap;

                if (!_hydrated && snap.Config != null)
                {
                    _hydrated = true;
                    _offsetX = snap.Config.OffsetX;
                    _offsetY = snap.Config.OffsetY;
                    _userHidden = snap.Config.Hidden;
                    _tray.SetHiddenState(_userHidden);

                    string sc = snap.Config.Scale ?? "md";
                    if (sc != _scaleMode)
                    {
                        _scaleMode = sc;
                        _buddy.ApplyScale(_scaleMode);
                    }

                    if (string.IsNullOrEmpty(_demoParticle) && !string.IsNullOrEmpty(snap.Config.ParticleMode))
                        _particleMode = snap.Config.ParticleMode;
                    if (string.IsNullOrEmpty(_demoAccessory) && !string.IsNullOrEmpty(snap.Config.Accessory))
                        _accessory = snap.Config.Accessory;
                    if (string.IsNullOrEmpty(_demoState) && !string.IsNullOrEmpty(snap.Config.NightSleepMode))
                        _nightSleepMode = snap.Config.NightSleepMode;
                    _aiActivityFx = snap.Config.AiActivityFx;

                    _buddy.ApplyEffectsConfig(_particleMode, _accessory, _nightSleepMode, _aiActivityFx);

                    string th = snap.Config.Theme == "light" ? "light" : "dark";
                    if (th != _themeMode)
                    {
                        _themeMode = th;
                        BuddyPalette pal = _themeMode == "light" ? BuddyPalette.CreateLight() : BuddyPalette.CreateDark();
                        _buddy.ApplyTheme(pal);
                        _popover.ApplyTheme(pal);
                    }
                    PositionWindows(_lastTarget);
                }

                _buddy.RenderSnapshot(snap);
                if (_openPopoverOnStart && _lastTarget.Found && !_popover.IsVisible)
                {
                    _openPopoverOnStart = false;
                    _popover.RenderSnapshot(snap);
                    _popover.Show();
                    _popover.UpdateLayout();
                    PositionPopover();
                }
                else if (_popover.IsVisible)
                {
                    _popover.RenderSnapshot(snap);
                    PositionPopover();
                }
            }
            catch { }
            finally { _pollInFlight = false; }
        }
    }
}
