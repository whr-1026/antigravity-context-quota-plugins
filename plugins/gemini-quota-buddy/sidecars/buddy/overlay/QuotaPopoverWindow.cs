using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace GeminiQuotaBuddy
{
    internal class ChipItem
    {
        public string Key;
        public Border Box;
        public TextBlock Label;
        public bool Hovering;
    }

    public class QuotaPopoverWindow : Window
    {
        public const double ShadowMarginDip = 10.0;
        public const double CardWidthDip = 326.0;

        public event Action ToggleThemeRequested;
        public event Action RefreshRequested;
        public event Action ResetPositionRequested;
        public event Action HideRequested;
        public event Action<string> ScaleSelected;          // "sm" | "md" | "lg"
        public event Action<string> ParticleModeSelected;   // "snow" | "stardust" | "sakura" | "off"
        public event Action<string> AccessorySelected;      // "halo" | "crown" | "ribbon" | "glasses" | "none"
        public event Action<string> NightSleepModeSelected; // "auto" | "on" | "off"
        public event Action<bool> AiActivityToggled;

        public bool IsPinned { get; private set; }

        private BuddyPalette _palette;
        private Border _cardBorder;
        private Border _poolsCard;
        private Border _modelsCard;
        private Border _prefsCard;

        private TextBlock _titleText;
        private Ellipse _liveDot;
        private Border _btnTheme;
        private TextBlock _txtThemeIcon;
        private Border _btnRefresh;
        private Border _btnResetPos;
        private Border _btnPin;
        private TextBlock _txtPinIcon;
        private Border _btnClose;

        private TextBlock _poolsHeader;
        private StackPanel _poolsList;
        private TextBlock _poolsStatusHint;

        private TextBlock _modelsHeader;
        private Border _segWrap;
        private Border _seg5h;
        private Border _seg7d;
        private TextBlock _segTxt5h;
        private TextBlock _segTxt7d;
        private TextBlock _usageSummary;
        private StackPanel _modelsList;

        // Persistent chip groups (created ONCE — zero DOM rebuild flicker, 0ms instant switching!)
        private readonly List<ChipItem> _accChips = new List<ChipItem>();
        private readonly List<ChipItem> _partChips = new List<ChipItem>();
        private readonly List<ChipItem> _sleepChips = new List<ChipItem>();
        private readonly List<ChipItem> _aiChips = new List<ChipItem>();
        private readonly List<ChipItem> _scaleChips = new List<ChipItem>();
        private readonly List<TextBlock> _prefLabels = new List<TextBlock>();
        private Border _btnHideBuddy;
        private TextBlock _txtHideBuddy;
        private TextBlock _footerHint;

        private string _curAccessory = "halo";
        private string _curParticle = "snow";
        private string _curSleep = "auto";
        private bool _curAiFx = true;
        private string _curScale = "md";
        private DateTime _localPrefGuardUntilUtc = DateTime.MinValue;

        private BuddySnapshotDto _lastSnap;
        private string _detailWindow = "5h";

        public QuotaPopoverWindow()
        {
            _palette = BuddyPalette.CreateDark();

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.Height;
            Width = CardWidthDip + ShadowMarginDip * 2;

            BuildUi();
            ApplyTheme(_palette);

            SourceInitialized += delegate
            {
                WindowTracker.ApplyOverlayWindowStyles(this, false);
            };

            KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) { Hide(); e.Handled = true; }
            };

            Deactivated += delegate
            {
                if (!IsPinned && IsVisible) Hide();
            };
        }

        private Border MakeIconBtn(string glyph, string tip, out TextBlock glyphOut, Action onClick)
        {
            Border b = new Border();
            b.Width = 24; b.Height = 24;
            b.CornerRadius = new CornerRadius(7);
            b.Background = Brushes.Transparent;
            b.Cursor = Cursors.Hand;
            b.ToolTip = tip;
            b.Margin = new Thickness(2, 0, 0, 0);

            TextBlock t = new TextBlock();
            t.Text = glyph;
            t.FontFamily = new FontFamily("Segoe UI Symbol, Segoe UI");
            t.FontSize = 12;
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.VerticalAlignment = VerticalAlignment.Center;
            b.Child = t;
            glyphOut = t;

            b.MouseEnter += delegate { b.Background = _palette.ButtonHoverBg; };
            b.MouseLeave += delegate { b.Background = (b == _btnPin && IsPinned) ? _palette.ActivePoolBg : Brushes.Transparent; };
            b.MouseLeftButtonDown += delegate (object s, MouseButtonEventArgs e)
            {
                if (onClick != null) onClick();
                e.Handled = true;
            };
            return b;
        }

        private void BuildUi()
        {
            Grid root = new Grid();
            root.Margin = new Thickness(ShadowMarginDip);

            _cardBorder = new Border();
            _cardBorder.CornerRadius = new CornerRadius(15);
            _cardBorder.BorderThickness = new Thickness(1);
            _cardBorder.Padding = new Thickness(12, 10, 12, 10);
            _cardBorder.SnapsToDevicePixels = true;

            DropShadowEffect sh = new DropShadowEffect();
            sh.Color = _palette.ShadowColor;
            sh.BlurRadius = 22;
            sh.ShadowDepth = 6;
            sh.Opacity = 0.65;
            _cardBorder.Effect = sh;

            StackPanel main = new StackPanel();

            // 1. Header
            DockPanel header = new DockPanel();
            header.Margin = new Thickness(0, 0, 0, 9);

            StackPanel rightBtns = new StackPanel();
            rightBtns.Orientation = Orientation.Horizontal;
            DockPanel.SetDock(rightBtns, Dock.Right);

            TextBlock tmp;
            _btnTheme = MakeIconBtn("☀", "切换深色 / 浅色玻璃", out _txtThemeIcon, delegate { if (ToggleThemeRequested != null) ToggleThemeRequested(); });
            _btnRefresh = MakeIconBtn("↻", "立即刷新官方配额", out tmp, delegate { if (RefreshRequested != null) RefreshRequested(); });
            _btnResetPos = MakeIconBtn("⌖", "重置到输入框右上角", out tmp, delegate { if (ResetPositionRequested != null) ResetPositionRequested(); });
            _btnPin = MakeIconBtn("📌", "固定浮层", out _txtPinIcon, delegate
            {
                IsPinned = !IsPinned;
                _btnPin.Background = IsPinned ? _palette.ActivePoolBg : Brushes.Transparent;
                _txtPinIcon.Foreground = IsPinned ? _palette.AccentPrimary : _palette.TextSecondary;
            });
            _btnClose = MakeIconBtn("✕", "关闭浮层", out tmp, delegate
            {
                IsPinned = false;
                _btnPin.Background = Brushes.Transparent;
                Hide();
            });

            rightBtns.Children.Add(_btnTheme);
            rightBtns.Children.Add(_btnRefresh);
            rightBtns.Children.Add(_btnResetPos);
            rightBtns.Children.Add(_btnPin);
            rightBtns.Children.Add(_btnClose);
            header.Children.Add(rightBtns);

            StackPanel leftTitle = new StackPanel();
            leftTitle.Orientation = Orientation.Horizontal;
            leftTitle.VerticalAlignment = VerticalAlignment.Center;
            _liveDot = new Ellipse();
            _liveDot.Width = 7; _liveDot.Height = 7;
            _liveDot.Margin = new Thickness(0, 0, 7, 0);
            leftTitle.Children.Add(_liveDot);

            _titleText = new TextBlock();
            _titleText.Text = "Gemini 猫娘 · 完整额度";
            _titleText.FontFamily = new FontFamily("Microsoft YaHei UI Semibold, Segoe UI Semibold");
            _titleText.FontSize = 12.5;
            leftTitle.Children.Add(_titleText);
            header.Children.Add(leftTitle);
            main.Children.Add(header);

            // 2. Complete Official Quota Pools Card (ALL pools, BOTH 5H and 7D bars!)
            _poolsCard = new Border();
            _poolsCard.CornerRadius = new CornerRadius(11);
            _poolsCard.BorderThickness = new Thickness(1);
            _poolsCard.Padding = new Thickness(10, 9, 10, 9);
            _poolsCard.Margin = new Thickness(0, 0, 0, 8);

            StackPanel pStack = new StackPanel();
            _poolsHeader = new TextBlock();
            _poolsHeader.Text = "官方模型池完整剩余额度";
            _poolsHeader.FontFamily = new FontFamily("Microsoft YaHei UI Semibold, Segoe UI Semibold");
            _poolsHeader.FontSize = 11.5;
            _poolsHeader.Margin = new Thickness(0, 0, 0, 7);
            pStack.Children.Add(_poolsHeader);

            _poolsList = new StackPanel();
            pStack.Children.Add(_poolsList);

            _poolsStatusHint = new TextBlock();
            _poolsStatusHint.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            _poolsStatusHint.FontSize = 10;
            _poolsStatusHint.Margin = new Thickness(0, 6, 0, 0);
            pStack.Children.Add(_poolsStatusHint);

            _poolsCard.Child = pStack;
            main.Children.Add(_poolsCard);

            // 3. Per-Model Consumption Breakdown Card (5H / 7D)
            _modelsCard = new Border();
            _modelsCard.CornerRadius = new CornerRadius(11);
            _modelsCard.BorderThickness = new Thickness(1);
            _modelsCard.Padding = new Thickness(10, 9, 10, 9);
            _modelsCard.Margin = new Thickness(0, 0, 0, 8);

            StackPanel mStack = new StackPanel();
            DockPanel mHeader = new DockPanel();
            mHeader.Margin = new Thickness(0, 0, 0, 5);

            _segWrap = new Border();
            _segWrap.CornerRadius = new CornerRadius(8);
            _segWrap.Padding = new Thickness(1.5);
            _segWrap.Height = 20;
            DockPanel.SetDock(_segWrap, Dock.Right);

            StackPanel segRow = new StackPanel();
            segRow.Orientation = Orientation.Horizontal;
            _seg5h = MakeSeg("5H", out _segTxt5h, delegate { _detailWindow = "5h"; UpdateSegVisual(); if (_lastSnap != null) RenderSnapshot(_lastSnap); });
            _seg7d = MakeSeg("7D", out _segTxt7d, delegate { _detailWindow = "7d"; UpdateSegVisual(); if (_lastSnap != null) RenderSnapshot(_lastSnap); });
            segRow.Children.Add(_seg5h);
            segRow.Children.Add(_seg7d);
            _segWrap.Child = segRow;
            mHeader.Children.Add(_segWrap);

            _modelsHeader = new TextBlock();
            _modelsHeader.Text = "模型用量明细（近 5H）";
            _modelsHeader.FontFamily = new FontFamily("Microsoft YaHei UI Semibold, Segoe UI Semibold");
            _modelsHeader.FontSize = 11.5;
            _modelsHeader.VerticalAlignment = VerticalAlignment.Center;
            mHeader.Children.Add(_modelsHeader);
            mStack.Children.Add(mHeader);

            _usageSummary = new TextBlock();
            _usageSummary.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            _usageSummary.FontSize = 10.5;
            _usageSummary.Margin = new Thickness(0, 0, 0, 6);
            mStack.Children.Add(_usageSummary);

            _modelsList = new StackPanel();
            mStack.Children.Add(_modelsList);

            _modelsCard.Child = mStack;
            main.Children.Add(_modelsCard);

            // 4. Zero-Latency Persistent Prefs Card (chips built ONCE, instant optimistic switching!)
            _prefsCard = new Border();
            _prefsCard.CornerRadius = new CornerRadius(11);
            _prefsCard.BorderThickness = new Thickness(1);
            _prefsCard.Padding = new Thickness(10, 8, 10, 8);

            StackPanel prefStack = new StackPanel();
            prefStack.Children.Add(BuildChipRow("精美饰品",
                new string[] { "halo", "crown", "ribbon", "glasses", "none" },
                new string[] { "光环", "皇冠", "蝴蝶结", "墨镜", "无" },
                _accChips, false,
                delegate (string v)
                {
                    _curAccessory = v;
                    _localPrefGuardUntilUtc = DateTime.UtcNow.AddSeconds(2.5);
                    UpdateAllChipVisuals();
                    if (AccessorySelected != null) AccessorySelected(v);
                }));

            prefStack.Children.Add(BuildChipRow("氛围粒子",
                new string[] { "snow", "stardust", "sakura", "off" },
                new string[] { "细雪", "星尘", "樱花", "关" },
                _partChips, true,
                delegate (string v)
                {
                    _curParticle = v;
                    _localPrefGuardUntilUtc = DateTime.UtcNow.AddSeconds(2.5);
                    UpdateAllChipVisuals();
                    if (ParticleModeSelected != null) ParticleModeSelected(v);
                }));

            prefStack.Children.Add(BuildChipRow("深夜困困",
                new string[] { "auto", "on", "off" },
                new string[] { "北京时间", "困困", "关" },
                _sleepChips, true,
                delegate (string v)
                {
                    _curSleep = v;
                    _localPrefGuardUntilUtc = DateTime.UtcNow.AddSeconds(2.5);
                    UpdateAllChipVisuals();
                    if (NightSleepModeSelected != null) NightSleepModeSelected(v);
                }));

            prefStack.Children.Add(BuildChipRow("AI 联动",
                new string[] { "on", "off" },
                new string[] { "开启", "关闭" },
                _aiChips, true,
                delegate (string v)
                {
                    bool on = (v == "on");
                    _curAiFx = on;
                    _localPrefGuardUntilUtc = DateTime.UtcNow.AddSeconds(2.5);
                    UpdateAllChipVisuals();
                    if (AiActivityToggled != null) AiActivityToggled(on);
                }));

            prefStack.Children.Add(BuildChipRow("猫娘体型",
                new string[] { "sm", "md", "lg" },
                new string[] { "小", "中", "大" },
                _scaleChips, true,
                delegate (string v)
                {
                    _curScale = v;
                    _localPrefGuardUntilUtc = DateTime.UtcNow.AddSeconds(2.5);
                    UpdateAllChipVisuals();
                    if (ScaleSelected != null) ScaleSelected(v);
                }));

            // Dedicated "Temporarily Hide / Close Buddy" button right inside the panel
            _btnHideBuddy = new Border();
            _btnHideBuddy.CornerRadius = new CornerRadius(8);
            _btnHideBuddy.BorderThickness = new Thickness(0.8);
            _btnHideBuddy.Padding = new Thickness(8, 5, 8, 5);
            _btnHideBuddy.Margin = new Thickness(0, 8, 0, 0);
            _btnHideBuddy.Cursor = Cursors.Hand;
            _txtHideBuddy = new TextBlock();
            _txtHideBuddy.Text = "暂时关闭显示猫娘（右下角托盘图标可恢复）";
            _txtHideBuddy.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            _txtHideBuddy.FontSize = 10.5;
            _txtHideBuddy.HorizontalAlignment = HorizontalAlignment.Center;
            _btnHideBuddy.Child = _txtHideBuddy;
            _btnHideBuddy.MouseEnter += delegate { _btnHideBuddy.Background = _palette.ButtonHoverBg; };
            _btnHideBuddy.MouseLeave += delegate { _btnHideBuddy.Background = _palette.ButtonBg; };
            _btnHideBuddy.MouseLeftButtonDown += delegate (object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                IsPinned = false;
                _btnPin.Background = Brushes.Transparent;
                if (HideRequested != null) HideRequested();
            };
            prefStack.Children.Add(_btnHideBuddy);

            _footerHint = new TextBlock();
            _footerHint.Text = "左键：互动 / 摸头彩蛋 / 拖拽   ·   右键：开关本面板";
            _footerHint.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            _footerHint.FontSize = 9.5;
            _footerHint.HorizontalAlignment = HorizontalAlignment.Center;
            _footerHint.Margin = new Thickness(0, 5, 0, 0);
            prefStack.Children.Add(_footerHint);

            _prefsCard.Child = prefStack;
            main.Children.Add(_prefsCard);

            _cardBorder.Child = main;
            root.Children.Add(_cardBorder);
            Content = root;
        }

        private DockPanel BuildChipRow(string label, string[] keys, string[] labels, List<ChipItem> store, bool topGap, Action<string> onPick)
        {
            DockPanel row = new DockPanel();
            if (topGap) row.Margin = new Thickness(0, 5.5, 0, 0);

            TextBlock lbl = new TextBlock();
            lbl.Text = label;
            lbl.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            lbl.FontSize = 10.5;
            lbl.VerticalAlignment = VerticalAlignment.Center;
            _prefLabels.Add(lbl);
            row.Children.Add(lbl);

            StackPanel wrap = new StackPanel();
            wrap.Orientation = Orientation.Horizontal;
            wrap.HorizontalAlignment = HorizontalAlignment.Right;
            DockPanel.SetDock(wrap, Dock.Right);

            for (int i = 0; i < keys.Length; i++)
            {
                string k = keys[i];
                ChipItem item = new ChipItem();
                item.Key = k;

                Border c = new Border();
                c.CornerRadius = new CornerRadius(6);
                c.Padding = new Thickness(7.5, 2.2, 7.5, 2.2);
                c.Margin = new Thickness(4, 0, 0, 0);
                c.Cursor = Cursors.Hand;
                c.BorderThickness = new Thickness(0.8);

                TextBlock t = new TextBlock();
                t.Text = labels[i];
                t.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
                t.FontSize = 10;
                c.Child = t;

                item.Box = c;
                item.Label = t;
                store.Add(item);

                c.MouseEnter += delegate { item.Hovering = true; UpdateAllChipVisuals(); };
                c.MouseLeave += delegate { item.Hovering = false; UpdateAllChipVisuals(); };
                // Use MouseLeftButtonDown for 0ms snappy feel (no missed up-events!)
                c.MouseLeftButtonDown += delegate (object s, MouseButtonEventArgs e)
                {
                    e.Handled = true;
                    if (onPick != null) onPick(k);
                };

                wrap.Children.Add(c);
            }

            row.Children.Add(wrap);
            return row;
        }

        private void UpdateChipGroup(List<ChipItem> list, string activeKey)
        {
            for (int i = 0; i < list.Count; i++)
            {
                ChipItem item = list[i];
                bool sel = item.Key == activeKey;
                item.Box.Background = sel ? _palette.ToggleActiveBg : (item.Hovering ? _palette.ButtonHoverBg : _palette.ButtonBg);
                item.Box.BorderBrush = sel ? _palette.ToggleActiveBorder : Brushes.Transparent;
                item.Label.Foreground = sel ? _palette.ToggleActiveText : _palette.TextSecondary;
            }
        }

        private void UpdateAllChipVisuals()
        {
            UpdateChipGroup(_accChips, _curAccessory);
            UpdateChipGroup(_partChips, _curParticle);
            UpdateChipGroup(_sleepChips, _curSleep);
            UpdateChipGroup(_aiChips, _curAiFx ? "on" : "off");
            UpdateChipGroup(_scaleChips, _curScale);
        }

        public void SyncLocalPrefs(string accessory, string particle, string sleep, bool aiFx, string scale)
        {
            _curAccessory = accessory;
            _curParticle = particle;
            _curSleep = sleep;
            _curAiFx = aiFx;
            _curScale = scale;
            UpdateAllChipVisuals();
        }

        private Border MakeSeg(string label, out TextBlock txt, Action onClick)
        {
            Border b = new Border();
            b.CornerRadius = new CornerRadius(6.5);
            b.Padding = new Thickness(7, 0, 7, 0);
            b.BorderThickness = new Thickness(0.75);
            b.Cursor = Cursors.Hand;
            txt = new TextBlock();
            txt.Text = label;
            txt.FontFamily = new FontFamily("Segoe UI Semibold");
            txt.FontSize = 10;
            txt.VerticalAlignment = VerticalAlignment.Center;
            b.Child = txt;
            b.MouseLeftButtonDown += delegate (object s, MouseButtonEventArgs e)
            {
                if (onClick != null) onClick();
                e.Handled = true;
            };
            return b;
        }

        private void UpdateSegVisual()
        {
            bool is5 = _detailWindow != "7d";
            _seg5h.Background = is5 ? _palette.ToggleActiveBg : Brushes.Transparent;
            _seg5h.BorderBrush = is5 ? _palette.ToggleActiveBorder : Brushes.Transparent;
            _segTxt5h.Foreground = is5 ? _palette.ToggleActiveText : _palette.ToggleInactiveText;

            _seg7d.Background = !is5 ? _palette.ToggleActiveBg : Brushes.Transparent;
            _seg7d.BorderBrush = !is5 ? _palette.ToggleActiveBorder : Brushes.Transparent;
            _segTxt7d.Foreground = !is5 ? _palette.ToggleActiveText : _palette.ToggleInactiveText;
        }

        public void ApplyTheme(BuddyPalette palette)
        {
            _palette = palette;
            _cardBorder.Background = palette.PopoverBg;
            _cardBorder.BorderBrush = palette.PopoverBorder;
            DropShadowEffect sh = _cardBorder.Effect as DropShadowEffect;
            if (sh != null) sh.Color = palette.ShadowColor;

            _titleText.Foreground = palette.TextPrimary;
            _liveDot.Fill = palette.SuccessText;
            _txtThemeIcon.Text = palette.IsDark ? "☀" : "☾";
            SetFg(_btnTheme, palette.TextSecondary);
            SetFg(_btnRefresh, palette.TextSecondary);
            SetFg(_btnResetPos, palette.TextSecondary);
            SetFg(_btnPin, IsPinned ? palette.AccentPrimary : palette.TextSecondary);
            SetFg(_btnClose, palette.TextSecondary);

            _poolsCard.Background = palette.CardBg; _poolsCard.BorderBrush = palette.CardBorder;
            _modelsCard.Background = palette.CardBg; _modelsCard.BorderBrush = palette.CardBorder;
            _prefsCard.Background = palette.CardBg; _prefsCard.BorderBrush = palette.CardBorder;

            _poolsHeader.Foreground = palette.TextPrimary;
            _poolsStatusHint.Foreground = palette.TextMuted;
            _modelsHeader.Foreground = palette.TextPrimary;
            _segWrap.Background = palette.ToggleTrackBg;
            _usageSummary.Foreground = palette.TextSecondary;

            for (int i = 0; i < _prefLabels.Count; i++)
            {
                _prefLabels[i].Foreground = palette.TextMuted;
            }

            _btnHideBuddy.Background = palette.ButtonBg;
            _btnHideBuddy.BorderBrush = palette.CardBorder;
            _txtHideBuddy.Foreground = palette.TextSecondary;
            _footerHint.Foreground = palette.TextMuted;

            UpdateSegVisual();
            UpdateAllChipVisuals();
            if (_lastSnap != null) RenderSnapshot(_lastSnap);
        }

        private void SetFg(Border b, Brush br)
        {
            TextBlock t = b.Child as TextBlock;
            if (t != null) t.Foreground = br;
        }

        public void RenderSnapshot(BuddySnapshotDto snap)
        {
            if (snap == null) return;
            _lastSnap = snap;
            UpdateSegVisual();

            double barW = CardWidthDip - 64.0;

            // 1. Official pools (ALL pools with BOTH 5H and 7D bars!)
            _poolsList.Children.Clear();
            QuotaStateDto q = snap.Quota;
            if (q != null && q.Available && q.Groups != null && q.Groups.Count > 0)
            {
                for (int i = 0; i < q.Groups.Count; i++)
                {
                    QuotaGroupDto g = q.Groups[i];
                    bool isMatch = g.Id == q.ActiveGroupId;

                    Border box = new Border();
                    box.CornerRadius = new CornerRadius(9);
                    box.Padding = new Thickness(9, 7, 9, 7);
                    box.Margin = new Thickness(0, i == 0 ? 0 : 6, 0, 0);
                    box.Background = isMatch ? _palette.ActivePoolBg : _palette.ToggleTrackBg;
                    box.BorderThickness = new Thickness(isMatch ? 0.9 : 0);
                    box.BorderBrush = isMatch ? _palette.ToggleActiveBorder : Brushes.Transparent;

                    StackPanel gs = new StackPanel();
                    TextBlock gTitle = new TextBlock();
                    gTitle.Text = (isMatch ? "✦ " : "· ") + (g.ShortName ?? g.Name);
                    gTitle.FontFamily = new FontFamily("Microsoft YaHei UI Semibold, Segoe UI Semibold");
                    gTitle.FontSize = 11.5;
                    gTitle.Foreground = isMatch ? _palette.TextPrimary : _palette.TextSecondary;
                    gTitle.Margin = new Thickness(0, 0, 0, 5);
                    if (!string.IsNullOrEmpty(g.Description)) gTitle.ToolTip = g.Description;
                    gs.Children.Add(gTitle);

                    if (g.FiveHour != null)
                        gs.Children.Add(BuildPoolBarRow("5H", g.FiveHour, false, barW));
                    if (g.SevenDay != null)
                        gs.Children.Add(BuildPoolBarRow("7D", g.SevenDay, true, barW));

                    box.Child = gs;
                    _poolsList.Children.Add(box);
                }
                _poolsStatusHint.Text = "官方 agy CLI 实时双池配额（每 60s 同步，点击 ↻ 立即更新）";
            }
            else
            {
                TextBlock wait = new TextBlock();
                wait.Text = (q != null && !string.IsNullOrEmpty(q.Message)) ? q.Message : "正在读取官方 agy 配额...";
                wait.FontSize = 11;
                wait.Foreground = _palette.TextMuted;
                _poolsList.Children.Add(wait);
                _poolsStatusHint.Text = "";
            }

            // 2. Per-model breakdown (5H / 7D)
            _modelsHeader.Text = _detailWindow == "7d" ? "模型用量明细（近 7D）" : "模型用量明细（近 5H）";
            WindowUsageDto win = snap.Usage != null
                ? (_detailWindow == "7d" ? snap.Usage.SevenDay : snap.Usage.FiveHour)
                : null;

            _usageSummary.Text = win != null
                ? string.Format("总计 {0} · 有效 {1} · {2} 次调用 · 缓存 {3}%", win.TotalFormatted, win.ActiveFormatted, win.Requests, win.CacheHitRate)
                : "暂无调用记录";

            _modelsList.Children.Clear();
            double modelBarW = CardWidthDip - 46.0;
            List<ModelUsageDto> models = (win != null && win.Models != null) ? win.Models : new List<ModelUsageDto>();
            if (models.Count == 0)
            {
                TextBlock empty = new TextBlock();
                empty.Text = "该窗口暂无模型调用记录";
                empty.FontSize = 10.5;
                empty.Foreground = _palette.TextMuted;
                _modelsList.Children.Add(empty);
            }
            else
            {
                int lim = Math.Min(4, models.Count);
                for (int i = 0; i < lim; i++)
                {
                    ModelUsageDto m = models[i];
                    StackPanel mr = new StackPanel();
                    mr.Margin = new Thickness(0, i == 0 ? 0 : 5, 0, 0);

                    DockPanel top = new DockPanel();
                    top.Margin = new Thickness(0, 0, 0, 2.5);
                    TextBlock v = new TextBlock();
                    v.Text = string.Format("{0} · {1}%", m.TotalFormatted ?? "0", m.SharePercent);
                    v.FontFamily = new FontFamily("Consolas, Segoe UI");
                    v.FontSize = 10.5;
                    v.Foreground = _palette.TextSecondary;
                    DockPanel.SetDock(v, Dock.Right);
                    top.Children.Add(v);

                    StackPanel left = new StackPanel();
                    left.Orientation = Orientation.Horizontal;
                    Ellipse dot = new Ellipse();
                    dot.Width = 6.5; dot.Height = 6.5;
                    dot.Fill = BuddyPalette.Solid(m.Color);
                    dot.Margin = new Thickness(0, 0, 6, 0);
                    left.Children.Add(dot);
                    TextBlock nm = new TextBlock();
                    nm.Text = m.Label ?? m.Family;
                    nm.FontFamily = new FontFamily("Segoe UI");
                    nm.FontSize = 11;
                    nm.Foreground = _palette.TextPrimary;
                    left.Children.Add(nm);
                    top.Children.Add(left);
                    mr.Children.Add(top);

                    Border tr = new Border();
                    tr.Height = 4; tr.CornerRadius = new CornerRadius(2);
                    tr.Background = _palette.TrackBg; tr.ClipToBounds = true;
                    Border fl = new Border();
                    fl.Height = 4; fl.CornerRadius = new CornerRadius(2);
                    fl.HorizontalAlignment = HorizontalAlignment.Left;
                    fl.Background = BuddyPalette.Solid(m.Color);
                    fl.Width = Math.Max(m.SharePercent > 0 ? 5.0 : 0.0, modelBarW * (m.SharePercent / 100.0));
                    tr.Child = fl;
                    mr.Children.Add(tr);
                    _modelsList.Children.Add(mr);
                }
            }

            // 3. Sync chip highlights only when not inside a fresh local click guard (zero flicker!)
            if (snap.Config != null && DateTime.UtcNow >= _localPrefGuardUntilUtc)
            {
                _curAccessory = !string.IsNullOrEmpty(snap.Config.Accessory) ? snap.Config.Accessory : "halo";
                _curParticle = !string.IsNullOrEmpty(snap.Config.ParticleMode) ? snap.Config.ParticleMode : "snow";
                _curSleep = !string.IsNullOrEmpty(snap.Config.NightSleepMode) ? snap.Config.NightSleepMode : "auto";
                _curAiFx = snap.Config.AiActivityFx;
                _curScale = !string.IsNullOrEmpty(snap.Config.Scale) ? snap.Config.Scale : "md";
                UpdateAllChipVisuals();
            }
        }

        private StackPanel BuildPoolBarRow(string tag, QuotaBucketDto b, bool is7d, double fullW)
        {
            double rem = Math.Max(0.0, Math.Min(100.0, b.RemainingPercent));
            StackPanel sp = new StackPanel();
            sp.Margin = new Thickness(0, is7d ? 5 : 0, 0, 0);

            DockPanel row = new DockPanel();
            row.Margin = new Thickness(0, 0, 0, 3);

            TextBlock val = new TextBlock();
            string rst = string.IsNullOrEmpty(b.ResetText) ? "满额" : b.ResetText;
            val.Text = string.Format("剩 {0:0.#}% · {1}", rem, rst);
            val.FontFamily = new FontFamily("Segoe UI Semibold, Microsoft YaHei UI");
            val.FontSize = 10.5;
            val.Foreground = rem <= 25.0 ? _palette.DangerText : (rem <= 50.0 ? _palette.WarningText : _palette.TextPrimary);
            DockPanel.SetDock(val, Dock.Right);
            row.Children.Add(val);

            Border tagChip = new Border();
            tagChip.CornerRadius = new CornerRadius(4);
            tagChip.Padding = new Thickness(5, 0.5, 5, 0.5);
            tagChip.Background = is7d ? _palette.Badge7dBg : _palette.Badge5hBg;
            TextBlock tt = new TextBlock();
            tt.Text = tag;
            tt.FontFamily = new FontFamily("Segoe UI Semibold");
            tt.FontSize = 9.5;
            tt.Foreground = is7d ? _palette.Badge7dText : _palette.Badge5hText;
            tagChip.Child = tt;
            row.Children.Add(tagChip);
            sp.Children.Add(row);

            Border track = new Border();
            track.Height = 6;
            track.CornerRadius = new CornerRadius(3);
            track.Background = _palette.TrackBg;
            track.ClipToBounds = true;

            Border fill = new Border();
            fill.Height = 6;
            fill.CornerRadius = new CornerRadius(3);
            fill.HorizontalAlignment = HorizontalAlignment.Left;
            fill.Background = is7d ? BuddyPalette.Quota7dBarBrush(rem, _palette.IsDark) : BuddyPalette.QuotaBarBrush(rem, _palette.IsDark);
            fill.Width = Math.Max(rem > 0 ? 5.0 : 0.0, fullW * (rem / 100.0));
            track.Child = fill;
            sp.Children.Add(track);
            return sp;
        }
    }
}
