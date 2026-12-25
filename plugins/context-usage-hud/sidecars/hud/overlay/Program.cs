using System;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace ContextUsageHud
{
    public static class Program
    {
        private const double DefaultRightInsetDip = 216.0;
        private const double DefaultTopInsetDip = 8.0;

        private static int _port = 0;
        private static string _token = "";
        private static int _parentPid = 0;
        private static bool _openPopoverOnStart = false;

        private static ApiClient _api;
        private static PillWindow _pill;
        private static PopoverWindow _popover;
        private static TrayManager _tray;

        private static SnapshotDto _latestSnap;
        private static TargetWindowInfo _lastTarget;
        private static string _lastWindowTitle = "";
        private static string _windowMode = "5h";
        private static string _themeMode = "dark";
        private static double _offsetX = 0.0;
        private static bool _userHidden = false;
        private static bool _pollInFlight = false;
        private static bool _configHydrated = false;
        private static bool _userRequestedExit = false;

        [STAThread]
        public static int Main(string[] args)
        {
            WindowTracker.EnablePerMonitorDpi();
            ParseArgs(args);

            if (_port <= 0)
            {
                return 1;
            }

            bool createdNew;
            using (Mutex singleInstance = new Mutex(true, "Local\\AntigravityContextUsageHudOverlay", out createdNew))
            {
                if (!createdNew)
                {
                    return 0;
                }

                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

                _api = new ApiClient(_port, _token);
                _pill = new PillWindow();
                _popover = new PopoverWindow();
                _tray = new TrayManager();

                WireEvents(app);

                // Start hidden until Antigravity window is located
                _pill.Show();
                _pill.Hide();

                // Fast window-tracking timer (~30Hz)
                DispatcherTimer trackTimer = new DispatcherTimer();
                trackTimer.Interval = TimeSpan.FromMilliseconds(35);
                trackTimer.Tick += delegate { TickTrackWindow(); };
                trackTimer.Start();

                // Telemetry poll timer (1.2s)
                DispatcherTimer pollTimer = new DispatcherTimer();
                pollTimer.Interval = TimeSpan.FromMilliseconds(1200);
                pollTimer.Tick += delegate { PollSnapshotAsync(false); };
                pollTimer.Start();

                // Parent-process watchdog (exits cleanly if sidecar stops)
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

                // Initial immediate tick & fetch
                TickTrackWindow();
                PollSnapshotAsync(false);

                app.Run();
                return _userRequestedExit ? 42 : 0;
            }
        }

        private static void ParseArgs(string[] args)
        {
            string envToken = Environment.GetEnvironmentVariable("HUD_TOKEN");
            if (!string.IsNullOrEmpty(envToken))
            {
                _token = envToken;
                try { Environment.SetEnvironmentVariable("HUD_TOKEN", null); } catch { }
            }

            if (args == null) return;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (a == "--port" && i + 1 < args.Length)
                {
                    int.TryParse(args[++i], out _port);
                }
                else if (a == "--parent-pid" && i + 1 < args.Length)
                {
                    int.TryParse(args[++i], out _parentPid);
                }
                else if (a == "--open-popover")
                {
                    _openPopoverOnStart = true;
                }
            }
        }

        private static void WireEvents(Application app)
        {
            _pill.CtxClicked += delegate { TogglePopover(); };

            _pill.WindowModeClicked += delegate (string requested)
            {
                string next = string.IsNullOrEmpty(requested)
                    ? (_windowMode == "5h" ? "7d" : "5h")
                    : (requested == "7d" ? "7d" : "5h");
                SetWindowMode(next);
            };

            _pill.DragOffsetDelta += delegate (double deltaDip)
            {
                _offsetX = Math.Max(-1400.0, Math.Min(180.0, _offsetX + deltaDip));
                PositionWindows(_lastTarget);
            };

            _pill.DragCompleted += delegate
            {
                PersistSettingsJson(string.Format("{{\"offsetX\":{0}}}", (int)Math.Round(_offsetX)));
            };

            _pill.ResetPositionRequested += delegate { ResetPosition(); };
            _pill.ToggleThemeRequested += delegate { ToggleTheme(); };
            _pill.RefreshRequested += delegate { PollSnapshotAsync(true); };
            _pill.HideRequested += delegate { ToggleHidden(); };

            _popover.WindowModeSelected += delegate (string mode) { SetWindowMode(mode); };
            _popover.ToggleThemeRequested += delegate { ToggleTheme(); };
            _popover.RefreshRequested += delegate { PollSnapshotAsync(true); };
            _popover.ResetPositionRequested += delegate { ResetPosition(); };

            _popover.ConversationSelected += delegate (string convId)
            {
                string pinWin = string.IsNullOrEmpty(convId) ? "" : _lastWindowTitle;
                string json = string.Format(
                    "{{\"pinnedConversationId\":\"{0}\",\"pinnedForWindowTitle\":\"{1}\"}}",
                    ApiClient.EscapeJson(convId ?? ""),
                    ApiClient.EscapeJson(pinWin ?? ""));
                PersistSettingsAndRefresh(json);
            };

            _popover.BudgetUpdated += delegate (string winMode, long tokens)
            {
                string key = winMode == "7d" ? "budget7dTokens" : "budget5hTokens";
                string json = string.Format("{{\"{0}\":{1}}}", key, tokens);
                PersistSettingsAndRefresh(json);
            };

            _popover.ContextLimitModeSelected += delegate (string limitMode)
            {
                string json = string.Format("{{\"contextLimitMode\":\"{0}\"}}", ApiClient.EscapeJson(limitMode ?? "auto"));
                PersistSettingsAndRefresh(json);
            };

            _tray.TogglePopoverRequested += delegate
            {
                if (_userHidden) ToggleHidden();
                TogglePopover();
            };
            _tray.ToggleWindowModeRequested += delegate { SetWindowMode(_windowMode == "5h" ? "7d" : "5h"); };
            _tray.ToggleThemeRequested += delegate { ToggleTheme(); };
            _tray.ResetPositionRequested += delegate { ResetPosition(); };
            _tray.ToggleVisibilityRequested += delegate { ToggleHidden(); };
            _tray.RefreshRequested += delegate { PollSnapshotAsync(true); };
            _tray.ExitRequested += delegate { ShutdownClean(app, true); };
        }

        private static void ShutdownClean(Application app, bool byUser)
        {
            _userRequestedExit = byUser;
            try { if (_tray != null) _tray.Dispose(); } catch { }
            try { if (_popover != null) _popover.Close(); } catch { }
            try { if (_pill != null) _pill.Close(); } catch { }
            try { app.Shutdown(); } catch { }
        }

        private static void SetWindowMode(string mode)
        {
            _windowMode = mode == "7d" ? "7d" : "5h";
            _pill.SetOptimisticWindowMode(_windowMode);
            if (_latestSnap != null && _popover.IsVisible)
            {
                _popover.RenderSnapshot(_latestSnap, _windowMode);
            }
            PersistSettingsJson(string.Format("{{\"windowMode\":\"{0}\"}}", _windowMode));
        }

        private static void ToggleTheme()
        {
            _themeMode = _themeMode == "light" ? "dark" : "light";
            HudPalette pal = _themeMode == "light" ? HudPalette.CreateLight() : HudPalette.CreateDark();
            _pill.ApplyTheme(pal);
            _popover.ApplyTheme(pal);
            PersistSettingsJson(string.Format("{{\"theme\":\"{0}\"}}", _themeMode));
        }

        private static void ResetPosition()
        {
            _offsetX = 0.0;
            PositionWindows(_lastTarget);
            PersistSettingsJson("{\"offsetX\":0}");
        }

        private static void ToggleHidden()
        {
            _userHidden = !_userHidden;
            _tray.SetHiddenState(_userHidden);
            if (_userHidden)
            {
                if (_popover.IsVisible) _popover.Hide();
                if (_pill.IsVisible) _pill.Hide();
            }
            else
            {
                TickTrackWindow();
            }
            PersistSettingsJson(string.Format("{{\"hidden\":{0}}}", _userHidden ? "true" : "false"));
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
                _popover.RenderSnapshot(_latestSnap, _windowMode);
            }
            PositionPopover();
            _popover.Show();
            _popover.Activate();
            PollSnapshotAsync(false);
        }

        private static async void PersistSettingsJson(string json)
        {
            try
            {
                await _api.PostSettingsJsonAsync(json);
            }
            catch { }
        }

        private static async void PersistSettingsAndRefresh(string json)
        {
            try
            {
                await _api.PostSettingsJsonAsync(json);
                PollSnapshotAsync(false);
            }
            catch { }
        }

        private static void TickTrackWindow()
        {
            IntPtr pillHwnd = new WindowInteropHelper(_pill).Handle;
            IntPtr popHwnd = new WindowInteropHelper(_popover).Handle;
            TargetWindowInfo target = WindowTracker.FindAntigravityWindow(pillHwnd, popHwnd);
            _lastTarget = target;

            if (!target.Found || !target.VisibleToUser || _userHidden)
            {
                if (_pill.IsVisible) _pill.Hide();
                if (_popover.IsVisible && !target.VisibleToUser) _popover.Hide();
                return;
            }

            _pill.SetDpiScale(target.DpiScale);

            if (!string.Equals(_lastWindowTitle, target.Title, StringComparison.Ordinal))
            {
                _lastWindowTitle = target.Title ?? "";
                PollSnapshotAsync(false);
            }

            PositionWindows(target);
            if (!_pill.IsVisible)
            {
                _pill.Show();
            }
        }

        private static void PositionWindows(TargetWindowInfo target)
        {
            if (!target.Found) return;

            double visualW = _pill.VisualWidthDip;
            double desiredVisualLeft = target.RightDip - DefaultRightInsetDip - visualW + _offsetX;

            double minVisualLeft = target.LeftDip + 120.0;
            double maxVisualLeft = target.RightDip - 150.0 - visualW;
            if (maxVisualLeft < minVisualLeft) maxVisualLeft = minVisualLeft;

            double clampedVisualLeft = Math.Max(minVisualLeft, Math.Min(maxVisualLeft, desiredVisualLeft));
            double visualTop = target.TopDip + DefaultTopInsetDip;

            double winLeft = clampedVisualLeft - PillWindow.ShadowLeftDip;
            double winTop = visualTop - PillWindow.ShadowTopDip;

            if (Math.Abs(_pill.Left - winLeft) > 0.4) _pill.Left = winLeft;
            if (Math.Abs(_pill.Top - winTop) > 0.4) _pill.Top = winTop;

            if (_popover.IsVisible)
            {
                PositionPopover();
            }
        }

        private static void PositionPopover()
        {
            if (!_lastTarget.Found) return;

            double pillVisualRight = _pill.Left + PillWindow.ShadowLeftDip + _pill.VisualWidthDip;
            double pillVisualBottom = _pill.Top + PillWindow.ShadowTopDip + PillWindow.CapsuleHeightDip;

            double popVisualLeft = pillVisualRight - PopoverWindow.CardWidthDip;
            double popVisualTop = pillVisualBottom + 6.0;

            double minLeft = _lastTarget.LeftDip + 8.0;
            double maxLeft = _lastTarget.RightDip - PopoverWindow.CardWidthDip - 8.0;
            if (maxLeft < minLeft) maxLeft = minLeft;
            popVisualLeft = Math.Max(minLeft, Math.Min(maxLeft, popVisualLeft));

            double targetLeft = popVisualLeft - PopoverWindow.ShadowMarginDip;
            double targetTop = popVisualTop - PopoverWindow.ShadowMarginDip;

            if (Math.Abs(_popover.Left - targetLeft) > 0.4) _popover.Left = targetLeft;
            if (Math.Abs(_popover.Top - targetTop) > 0.4) _popover.Top = targetTop;
        }

        private static async void PollSnapshotAsync(bool forceRefresh)
        {
            if (_pollInFlight && !forceRefresh) return;
            _pollInFlight = true;
            try
            {
                string titleSnapshot = _lastWindowTitle;
                SnapshotDto snap = forceRefresh
                    ? await _api.RefreshAsync(titleSnapshot)
                    : await _api.GetSnapshotAsync(titleSnapshot);

                if (snap == null) return;
                _latestSnap = snap;

                // Hydrate persisted config once at startup
                if (!_configHydrated && snap.Config != null)
                {
                    _configHydrated = true;
                    _windowMode = snap.Config.WindowMode == "7d" ? "7d" : "5h";
                    _offsetX = snap.Config.OffsetX;
                    _userHidden = snap.Config.Hidden;
                    _tray.SetHiddenState(_userHidden);
                    string cfgTheme = snap.Config.Theme == "light" ? "light" : "dark";
                    if (cfgTheme != _themeMode)
                    {
                        _themeMode = cfgTheme;
                        HudPalette pal = _themeMode == "light" ? HudPalette.CreateLight() : HudPalette.CreateDark();
                        _pill.ApplyTheme(pal);
                        _popover.ApplyTheme(pal);
                    }
                    PositionWindows(_lastTarget);
                }

                _pill.RenderSnapshot(snap, _windowMode);
                if (_openPopoverOnStart && _lastTarget.Found && !_popover.IsVisible)
                {
                    _openPopoverOnStart = false;
                    _popover.RenderSnapshot(snap, _windowMode);
                    PositionPopover();
                    _popover.Show();
                }
                else if (_popover.IsVisible)
                {
                    _popover.RenderSnapshot(snap, _windowMode);
                }
            }
            catch
            {
            }
            finally
            {
                _pollInFlight = false;
            }
        }
    }
}
