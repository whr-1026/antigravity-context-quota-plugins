using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace ContextUsageHud
{
    public class PopoverWindow : Window
    {
        public const double ShadowMarginDip = 10.0;
        public const double CardWidthDip = 324.0;

        public event Action<string> WindowModeSelected;
        public event Action ToggleThemeRequested;
        public event Action RefreshRequested;
        public event Action ResetPositionRequested;
        public event Action<string> ConversationSelected; // "" => auto-follow
        public event Action<string, long> BudgetUpdated;  // ("5h"|"7d", tokens)
        public event Action<string> ContextLimitModeSelected; // "auto" | "256k" | "200k"

        public bool IsPinned { get; private set; }

        private HudPalette _palette;
        private Border _cardBorder;
        private Border _ctxCard;
        private Border _usageCard;
        private Border _recentCard;

        // Header controls
        private TextBlock _titleText;
        private Ellipse _liveDot;
        private Border _btnTheme;
        private TextBlock _txtThemeIcon;
        private Border _btnRefresh;
        private Border _btnResetPos;
        private Border _btnPin;
        private TextBlock _txtPinIcon;
        private Border _btnClose;

        // Context card controls
        private TextBlock _convTitleText;
        private Border _wsBadge;
        private TextBlock _wsBadgeText;
        private Border _matchBadge;
        private TextBlock _matchBadgeText;
        private Ellipse _modelDot;
        private TextBlock _modelLabelText;
        private Border _warmBadge;
        private TextBlock _warmBadgeText;
        private Border _ctxBarTrack;
        private Border _ctxBarFill;
        private TextBlock _ctxRatioText;
        private Border _btnCompact;
        private TextBlock _txtCompact;
        private TextBlock _ctxCacheLine;
        private TextBlock _ctxBreakdownText;
        private DockPanel _ctxMetaRow;
        private TextBlock _compactionHintText;
        private Border _btnLimitMode;
        private TextBlock _txtLimitMode;

        // Usage card controls
        private TextBlock _usageHeaderText;
        private Border _segWrap;
        private Border _seg5h;
        private Border _seg7d;
        private TextBlock _segTxt5h;
        private TextBlock _segTxt7d;
        private StackPanel _officialPoolsPanel;
        private TextBlock _usageSummaryText;
        private Border _btnBudget;
        private TextBlock _txtBudget;
        private Border _usageBarTrack;
        private Border _usageBarFill;
        private WrapPanel _budgetPresetsPanel;
        private StackPanel _modelsList;
        private TextBlock _sourceHintText;

        // Recent conversations card
        private TextBlock _recentHeaderText;
        private TextBlock _recentSubText;
        private StackPanel _recentList;

        private SnapshotDto _lastSnap;
        private string _windowMode = "5h";
        private bool _budgetEditorOpen = false;
        private DispatcherTimer _compactResetTimer;

        public PopoverWindow()
        {
            _palette = HudPalette.CreateDark();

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
                if (e.Key == Key.Escape)
                {
                    Hide();
                    e.Handled = true;
                }
            };

            Deactivated += delegate
            {
                if (!IsPinned && IsVisible)
                {
                    Hide();
                }
            };
        }

        private Border MakeIconBtn(string glyph, string tooltip, out TextBlock glyphOut, Action onClick)
        {
            Border b = new Border();
            b.Width = 24;
            b.Height = 24;
            b.CornerRadius = new CornerRadius(7);
            b.Background = Brushes.Transparent;
            b.Cursor = Cursors.Hand;
            b.ToolTip = tooltip;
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
            b.MouseLeave += delegate { UpdateIconBtnIdle(b); };
            b.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                if (onClick != null) onClick();
                e.Handled = true;
            };
            return b;
        }

        private void UpdateIconBtnIdle(Border b)
        {
            if (b == _btnPin && IsPinned)
            {
                b.Background = _palette.RowActiveBg;
            }
            else
            {
                b.Background = Brushes.Transparent;
            }
        }

        private void BuildUi()
        {
            Grid root = new Grid();
            root.Margin = new Thickness(ShadowMarginDip);

            _cardBorder = new Border();
            _cardBorder.CornerRadius = new CornerRadius(15);
            _cardBorder.BorderThickness = new Thickness(1);
            _cardBorder.Padding = new Thickness(12, 10, 12, 12);
            _cardBorder.SnapsToDevicePixels = true;

            DropShadowEffect sh = new DropShadowEffect();
            sh.Color = _palette.ShadowColor;
            sh.BlurRadius = 22;
            sh.ShadowDepth = 6;
            sh.Opacity = 0.65;
            _cardBorder.Effect = sh;

            StackPanel main = new StackPanel();

            // ================= 1. HEADER =================
            DockPanel header = new DockPanel();
            header.Margin = new Thickness(0, 0, 0, 9);

            StackPanel rightBtns = new StackPanel();
            rightBtns.Orientation = Orientation.Horizontal;
            DockPanel.SetDock(rightBtns, Dock.Right);

            TextBlock tmp;
            _btnTheme = MakeIconBtn("☀", "切换深色 / 浅色玻璃", out _txtThemeIcon, delegate
            {
                if (ToggleThemeRequested != null) ToggleThemeRequested();
            });
            _btnRefresh = MakeIconBtn("↻", "刷新数据与 agy 官方配额", out tmp, delegate
            {
                if (RefreshRequested != null) RefreshRequested();
            });
            _btnResetPos = MakeIconBtn("⌖", "重置顶栏水平位置", out tmp, delegate
            {
                if (ResetPositionRequested != null) ResetPositionRequested();
            });
            _btnPin = MakeIconBtn("📌", "固定浮层（失焦不自动收起）", out _txtPinIcon, delegate
            {
                IsPinned = !IsPinned;
                UpdateIconBtnIdle(_btnPin);
                _txtPinIcon.Foreground = IsPinned ? _palette.AccentPrimary : _palette.TextSecondary;
            });
            _btnClose = MakeIconBtn("✕", "关闭浮层", out tmp, delegate
            {
                IsPinned = false;
                UpdateIconBtnIdle(_btnPin);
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
            _liveDot.Width = 7;
            _liveDot.Height = 7;
            _liveDot.Margin = new Thickness(0, 0, 7, 0);
            _liveDot.VerticalAlignment = VerticalAlignment.Center;
            leftTitle.Children.Add(_liveDot);

            _titleText = new TextBlock();
            _titleText.Text = "Context & Usage";
            _titleText.FontFamily = new FontFamily("Segoe UI Semibold, Microsoft YaHei UI");
            _titleText.FontSize = 13;
            _titleText.VerticalAlignment = VerticalAlignment.Center;
            leftTitle.Children.Add(_titleText);

            header.Children.Add(leftTitle);
            main.Children.Add(header);

            // ================= 2. CONTEXT CARD =================
            _ctxCard = new Border();
            _ctxCard.CornerRadius = new CornerRadius(11);
            _ctxCard.BorderThickness = new Thickness(1);
            _ctxCard.Padding = new Thickness(10, 9, 10, 9);
            _ctxCard.Margin = new Thickness(0, 0, 0, 8);

            StackPanel ctxStack = new StackPanel();

            // Row 1: Title + Workspace + Match/Pin badge
            DockPanel titleRow = new DockPanel();
            titleRow.Margin = new Thickness(0, 0, 0, 6);

            StackPanel badgesRight = new StackPanel();
            badgesRight.Orientation = Orientation.Horizontal;
            DockPanel.SetDock(badgesRight, Dock.Right);

            _wsBadge = new Border();
            _wsBadge.CornerRadius = new CornerRadius(5);
            _wsBadge.Padding = new Thickness(5, 1, 5, 1);
            _wsBadge.Margin = new Thickness(4, 0, 0, 0);
            _wsBadgeText = new TextBlock();
            _wsBadgeText.FontSize = 10;
            _wsBadgeText.FontFamily = new FontFamily("Segoe UI");
            _wsBadge.Child = _wsBadgeText;
            badgesRight.Children.Add(_wsBadge);

            _matchBadge = new Border();
            _matchBadge.CornerRadius = new CornerRadius(5);
            _matchBadge.Padding = new Thickness(5, 1, 5, 1);
            _matchBadge.Margin = new Thickness(4, 0, 0, 0);
            _matchBadge.Cursor = Cursors.Hand;
            _matchBadgeText = new TextBlock();
            _matchBadgeText.FontSize = 10;
            _matchBadgeText.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            _matchBadge.Child = _matchBadgeText;
            _matchBadge.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                if (_lastSnap != null && _lastSnap.ActiveConversation != null && _lastSnap.ActiveConversation.IsPinned)
                {
                    if (ConversationSelected != null) ConversationSelected("");
                }
                e.Handled = true;
            };
            badgesRight.Children.Add(_matchBadge);
            titleRow.Children.Add(badgesRight);

            _convTitleText = new TextBlock();
            _convTitleText.Text = "等待活跃对话";
            _convTitleText.FontFamily = new FontFamily("Microsoft YaHei UI Semibold, Segoe UI Semibold");
            _convTitleText.FontSize = 12;
            _convTitleText.TextTrimming = TextTrimming.CharacterEllipsis;
            _convTitleText.VerticalAlignment = VerticalAlignment.Center;
            titleRow.Children.Add(_convTitleText);
            ctxStack.Children.Add(titleRow);

            // Row 2: Model + 5-min Prompt Cache Warm Countdown pill
            DockPanel modelRow = new DockPanel();
            modelRow.Margin = new Thickness(0, 0, 0, 7);

            _warmBadge = new Border();
            _warmBadge.CornerRadius = new CornerRadius(6);
            _warmBadge.Padding = new Thickness(6, 1.5, 6, 1.5);
            _warmBadge.ToolTip = "Prompt Cache 5 分钟保温倒计时：热态内发消息可大幅命中缓存省额度";
            DockPanel.SetDock(_warmBadge, Dock.Right);
            _warmBadgeText = new TextBlock();
            _warmBadgeText.Text = "缓存已冷";
            _warmBadgeText.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI Semibold");
            _warmBadgeText.FontSize = 10;
            _warmBadge.Child = _warmBadgeText;
            modelRow.Children.Add(_warmBadge);

            StackPanel modelLeft = new StackPanel();
            modelLeft.Orientation = Orientation.Horizontal;
            modelLeft.VerticalAlignment = VerticalAlignment.Center;
            _modelDot = new Ellipse();
            _modelDot.Width = 7;
            _modelDot.Height = 7;
            _modelDot.Margin = new Thickness(0, 0, 6, 0);
            modelLeft.Children.Add(_modelDot);
            _modelLabelText = new TextBlock();
            _modelLabelText.Text = "-";
            _modelLabelText.FontFamily = new FontFamily("Segoe UI");
            _modelLabelText.FontSize = 11;
            modelLeft.Children.Add(_modelLabelText);
            modelRow.Children.Add(modelLeft);
            ctxStack.Children.Add(modelRow);

            // Row 3: Context progress bar
            _ctxBarTrack = new Border();
            _ctxBarTrack.Height = 7;
            _ctxBarTrack.CornerRadius = new CornerRadius(3.5);
            _ctxBarTrack.Margin = new Thickness(0, 0, 0, 7);
            _ctxBarTrack.ClipToBounds = true;

            _ctxBarFill = new Border();
            _ctxBarFill.Height = 7;
            _ctxBarFill.CornerRadius = new CornerRadius(3.5);
            _ctxBarFill.HorizontalAlignment = HorizontalAlignment.Left;
            _ctxBarFill.Width = 0;
            _ctxBarTrack.Child = _ctxBarFill;
            ctxStack.Children.Add(_ctxBarTrack);

            // Row 4: Ratio + Copy /compact
            DockPanel ratioRow = new DockPanel();
            ratioRow.Margin = new Thickness(0, 0, 0, 5);

            _btnCompact = new Border();
            _btnCompact.CornerRadius = new CornerRadius(7);
            _btnCompact.Padding = new Thickness(7, 2.5, 7, 2.5);
            _btnCompact.Cursor = Cursors.Hand;
            _btnCompact.ToolTip = "复制 /compact 到剪贴板以压缩当前对话上下文";
            DockPanel.SetDock(_btnCompact, Dock.Right);
            _txtCompact = new TextBlock();
            _txtCompact.Text = "复制 /compact";
            _txtCompact.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            _txtCompact.FontSize = 10.5;
            _btnCompact.Child = _txtCompact;
            _btnCompact.MouseEnter += delegate { _btnCompact.Background = _palette.ButtonHoverBg; };
            _btnCompact.MouseLeave += delegate { _btnCompact.Background = _palette.ButtonBg; };
            _btnCompact.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                CopyCompactCommand();
                e.Handled = true;
            };
            ratioRow.Children.Add(_btnCompact);

            _ctxRatioText = new TextBlock();
            _ctxRatioText.Text = "0 / 1M · 0%";
            _ctxRatioText.FontFamily = new FontFamily("Consolas, Segoe UI Semibold");
            _ctxRatioText.FontSize = 12;
            _ctxRatioText.VerticalAlignment = VerticalAlignment.Center;
            ratioRow.Children.Add(_ctxRatioText);
            ctxStack.Children.Add(ratioRow);

            // Row 5: Dual Cache line (Turn cache vs Session cumulative weighted cache)
            _ctxCacheLine = new TextBlock();
            _ctxCacheLine.Text = "本轮缓存 — · 累计缓存 —";
            _ctxCacheLine.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            _ctxCacheLine.FontSize = 10.5;
            _ctxCacheLine.Margin = new Thickness(0, 0, 0, 3);
            ctxStack.Children.Add(_ctxCacheLine);

            // Row 6: Token breakdown
            _ctxBreakdownText = new TextBlock();
            _ctxBreakdownText.Text = "输入 0 · 缓存 0 · 输出 0";
            _ctxBreakdownText.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            _ctxBreakdownText.FontSize = 10.5;
            _ctxBreakdownText.Margin = new Thickness(0, 0, 0, 5);
            ctxStack.Children.Add(_ctxBreakdownText);

            // Row 7: Learned compaction headroom + Clickable ceiling denominator toggle (auto / 256K / 200K)
            _ctxMetaRow = new DockPanel();

            _btnLimitMode = new Border();
            _btnLimitMode.CornerRadius = new CornerRadius(6);
            _btnLimitMode.Padding = new Thickness(6, 1.5, 6, 1.5);
            _btnLimitMode.Cursor = Cursors.Hand;
            _btnLimitMode.ToolTip = "点击切换百分比分母上限：自动(模型上限) → 256K → 200K";
            DockPanel.SetDock(_btnLimitMode, Dock.Right);
            _txtLimitMode = new TextBlock();
            _txtLimitMode.Text = "分母: 自动 ↻";
            _txtLimitMode.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            _txtLimitMode.FontSize = 10;
            _btnLimitMode.Child = _txtLimitMode;
            _btnLimitMode.MouseEnter += delegate { _btnLimitMode.Background = _palette.ButtonHoverBg; };
            _btnLimitMode.MouseLeave += delegate { _btnLimitMode.Background = _palette.ButtonBg; };
            _btnLimitMode.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                string cur = (_lastSnap != null && _lastSnap.Config != null) ? (_lastSnap.Config.ContextLimitMode ?? "auto") : "auto";
                string next = cur == "auto" ? "256k" : (cur == "256k" ? "200k" : "auto");
                if (ContextLimitModeSelected != null) ContextLimitModeSelected(next);
                e.Handled = true;
            };
            _ctxMetaRow.Children.Add(_btnLimitMode);

            _compactionHintText = new TextBlock();
            _compactionHintText.Text = "";
            _compactionHintText.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            _compactionHintText.FontSize = 10;
            _compactionHintText.VerticalAlignment = VerticalAlignment.Center;
            _ctxMetaRow.Children.Add(_compactionHintText);
            ctxStack.Children.Add(_ctxMetaRow);

            _ctxCard.Child = ctxStack;
            main.Children.Add(_ctxCard);

            // ================= 3. MODEL QUOTA & USAGE CARD (5H / 7D) =================
            _usageCard = new Border();
            _usageCard.CornerRadius = new CornerRadius(11);
            _usageCard.BorderThickness = new Thickness(1);
            _usageCard.Padding = new Thickness(10, 9, 10, 9);
            _usageCard.Margin = new Thickness(0, 0, 0, 8);

            StackPanel uStack = new StackPanel();

            DockPanel uHeader = new DockPanel();
            uHeader.Margin = new Thickness(0, 0, 0, 7);

            _segWrap = new Border();
            _segWrap.CornerRadius = new CornerRadius(8.5);
            _segWrap.Padding = new Thickness(1.5);
            _segWrap.Height = 21;
            DockPanel.SetDock(_segWrap, Dock.Right);

            StackPanel segPanel = new StackPanel();
            segPanel.Orientation = Orientation.Horizontal;

            _seg5h = new Border();
            _seg5h.CornerRadius = new CornerRadius(7);
            _seg5h.Padding = new Thickness(8, 0, 8, 0);
            _seg5h.BorderThickness = new Thickness(0.75);
            _seg5h.Cursor = Cursors.Hand;
            _segTxt5h = new TextBlock();
            _segTxt5h.Text = "5H";
            _segTxt5h.FontFamily = new FontFamily("Segoe UI Semibold");
            _segTxt5h.FontSize = 10.5;
            _segTxt5h.VerticalAlignment = VerticalAlignment.Center;
            _seg5h.Child = _segTxt5h;
            _seg5h.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                if (WindowModeSelected != null) WindowModeSelected("5h");
                e.Handled = true;
            };

            _seg7d = new Border();
            _seg7d.CornerRadius = new CornerRadius(7);
            _seg7d.Padding = new Thickness(8, 0, 8, 0);
            _seg7d.BorderThickness = new Thickness(0.75);
            _seg7d.Cursor = Cursors.Hand;
            _segTxt7d = new TextBlock();
            _segTxt7d.Text = "7D";
            _segTxt7d.FontFamily = new FontFamily("Segoe UI Semibold");
            _segTxt7d.FontSize = 10.5;
            _segTxt7d.VerticalAlignment = VerticalAlignment.Center;
            _seg7d.Child = _segTxt7d;
            _seg7d.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                if (WindowModeSelected != null) WindowModeSelected("7d");
                e.Handled = true;
            };

            segPanel.Children.Add(_seg5h);
            segPanel.Children.Add(_seg7d);
            _segWrap.Child = segPanel;
            uHeader.Children.Add(_segWrap);

            _usageHeaderText = new TextBlock();
            _usageHeaderText.Text = "模型配额与用量（5H）";
            _usageHeaderText.FontFamily = new FontFamily("Microsoft YaHei UI Semibold, Segoe UI Semibold");
            _usageHeaderText.FontSize = 12;
            _usageHeaderText.VerticalAlignment = VerticalAlignment.Center;
            uHeader.Children.Add(_usageHeaderText);
            uStack.Children.Add(uHeader);

            // Official agy CLI quota pools container (Gemini pool + Claude/GPT pool)
            _officialPoolsPanel = new StackPanel();
            _officialPoolsPanel.Margin = new Thickness(0, 0, 0, 6);
            _officialPoolsPanel.Visibility = Visibility.Collapsed;
            uStack.Children.Add(_officialPoolsPanel);

            // Local summary + optional budget edit chip (shown in local fallback mode)
            DockPanel uSummaryRow = new DockPanel();
            uSummaryRow.Margin = new Thickness(0, 0, 0, 5);

            _btnBudget = new Border();
            _btnBudget.CornerRadius = new CornerRadius(6);
            _btnBudget.Padding = new Thickness(6, 1.5, 6, 1.5);
            _btnBudget.Cursor = Cursors.Hand;
            _btnBudget.ToolTip = "点击调整当前周期的本地参考预算上限";
            DockPanel.SetDock(_btnBudget, Dock.Right);
            _txtBudget = new TextBlock();
            _txtBudget.Text = "预算 25M ✎";
            _txtBudget.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            _txtBudget.FontSize = 10;
            _btnBudget.Child = _txtBudget;
            _btnBudget.MouseEnter += delegate { _btnBudget.Background = _palette.ButtonHoverBg; };
            _btnBudget.MouseLeave += delegate { _btnBudget.Background = _palette.ButtonBg; };
            _btnBudget.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
            {
                _budgetEditorOpen = !_budgetEditorOpen;
                _budgetPresetsPanel.Visibility = _budgetEditorOpen ? Visibility.Visible : Visibility.Collapsed;
                e.Handled = true;
            };
            uSummaryRow.Children.Add(_btnBudget);

            _usageSummaryText = new TextBlock();
            _usageSummaryText.Text = "总计 0";
            _usageSummaryText.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            _usageSummaryText.FontSize = 11;
            _usageSummaryText.VerticalAlignment = VerticalAlignment.Center;
            uSummaryRow.Children.Add(_usageSummaryText);
            uStack.Children.Add(uSummaryRow);

            // Local budget bar (only shown when official CLI is unavailable)
            _usageBarTrack = new Border();
            _usageBarTrack.Height = 5.5;
            _usageBarTrack.CornerRadius = new CornerRadius(3);
            _usageBarTrack.Margin = new Thickness(0, 0, 0, 7);
            _usageBarTrack.ClipToBounds = true;
            _usageBarFill = new Border();
            _usageBarFill.Height = 5.5;
            _usageBarFill.CornerRadius = new CornerRadius(3);
            _usageBarFill.HorizontalAlignment = HorizontalAlignment.Left;
            _usageBarFill.Width = 0;
            _usageBarTrack.Child = _usageBarFill;
            uStack.Children.Add(_usageBarTrack);

            _budgetPresetsPanel = new WrapPanel();
            _budgetPresetsPanel.Margin = new Thickness(0, 0, 0, 7);
            _budgetPresetsPanel.Visibility = Visibility.Collapsed;
            uStack.Children.Add(_budgetPresetsPanel);

            // Per-model breakdown list
            _modelsList = new StackPanel();
            uStack.Children.Add(_modelsList);

            _sourceHintText = new TextBlock();
            _sourceHintText.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            _sourceHintText.FontSize = 10;
            _sourceHintText.Margin = new Thickness(0, 6, 0, 0);
            _sourceHintText.TextWrapping = TextWrapping.Wrap;
            uStack.Children.Add(_sourceHintText);

            _usageCard.Child = uStack;
            main.Children.Add(_usageCard);

            // ================= 4. RECENT CONVERSATIONS =================
            _recentCard = new Border();
            _recentCard.CornerRadius = new CornerRadius(11);
            _recentCard.BorderThickness = new Thickness(1);
            _recentCard.Padding = new Thickness(10, 8, 10, 8);

            StackPanel recStack = new StackPanel();
            DockPanel recHeader = new DockPanel();
            recHeader.Margin = new Thickness(0, 0, 0, 5);

            _recentSubText = new TextBlock();
            _recentSubText.Text = "点选可切换查看";
            _recentSubText.FontSize = 10;
            _recentSubText.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            DockPanel.SetDock(_recentSubText, Dock.Right);
            recHeader.Children.Add(_recentSubText);

            _recentHeaderText = new TextBlock();
            _recentHeaderText.Text = "最近对话";
            _recentHeaderText.FontFamily = new FontFamily("Microsoft YaHei UI Semibold, Segoe UI Semibold");
            _recentHeaderText.FontSize = 11.5;
            recHeader.Children.Add(_recentHeaderText);
            recStack.Children.Add(recHeader);

            _recentList = new StackPanel();
            recStack.Children.Add(_recentList);

            _recentCard.Child = recStack;
            main.Children.Add(_recentCard);

            _cardBorder.Child = main;
            root.Children.Add(_cardBorder);
            Content = root;
        }

        private void CopyCompactCommand()
        {
            try
            {
                Clipboard.SetText("/compact");
                _txtCompact.Text = "✓ 已复制";
                _txtCompact.Foreground = _palette.SuccessText;
                if (_compactResetTimer == null)
                {
                    _compactResetTimer = new DispatcherTimer();
                    _compactResetTimer.Interval = TimeSpan.FromMilliseconds(1500);
                    _compactResetTimer.Tick += delegate
                    {
                        _compactResetTimer.Stop();
                        _txtCompact.Text = "复制 /compact";
                        _txtCompact.Foreground = _palette.TextPrimary;
                    };
                }
                _compactResetTimer.Stop();
                _compactResetTimer.Start();
            }
            catch { }
        }

        private void RebuildBudgetPresets()
        {
            _budgetPresetsPanel.Children.Clear();
            long[] presets = _windowMode == "7d"
                ? new long[] { 50000000L, 100000000L, 200000000L, 350000000L, 500000000L }
                : new long[] { 5000000L, 10000000L, 25000000L, 50000000L, 100000000L };

            string[] labels = _windowMode == "7d"
                ? new string[] { "50M", "100M", "200M", "350M", "500M" }
                : new string[] { "5M", "10M", "25M", "50M", "100M" };

            long curBudget = 0;
            if (_lastSnap != null && _lastSnap.Config != null)
            {
                curBudget = _windowMode == "7d" ? _lastSnap.Config.Budget7dTokens : _lastSnap.Config.Budget5hTokens;
            }

            for (int i = 0; i < presets.Length; i++)
            {
                long val = presets[i];
                bool isSel = val == curBudget;
                Border chip = new Border();
                chip.CornerRadius = new CornerRadius(6);
                chip.Padding = new Thickness(7, 2.5, 7, 2.5);
                chip.Margin = new Thickness(0, 0, 5, 4);
                chip.Cursor = Cursors.Hand;
                chip.Background = isSel ? _palette.ToggleActiveBg : _palette.ButtonBg;
                chip.BorderThickness = new Thickness(0.75);
                chip.BorderBrush = isSel ? _palette.ToggleActiveBorder : Brushes.Transparent;

                TextBlock t = new TextBlock();
                t.Text = labels[i];
                t.FontFamily = new FontFamily("Segoe UI Semibold");
                t.FontSize = 10;
                t.Foreground = isSel ? _palette.ToggleActiveText : _palette.TextSecondary;
                chip.Child = t;

                chip.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
                {
                    if (BudgetUpdated != null) BudgetUpdated(_windowMode, val);
                    _budgetEditorOpen = false;
                    _budgetPresetsPanel.Visibility = Visibility.Collapsed;
                    e.Handled = true;
                };
                _budgetPresetsPanel.Children.Add(chip);
            }
        }

        public void ApplyTheme(HudPalette palette)
        {
            _palette = palette;
            _cardBorder.Background = palette.PopoverBg;
            _cardBorder.BorderBrush = palette.PopoverBorder;
            DropShadowEffect sh = _cardBorder.Effect as DropShadowEffect;
            if (sh != null) sh.Color = palette.ShadowColor;

            _titleText.Foreground = palette.TextPrimary;
            _liveDot.Fill = palette.SuccessText;
            _txtThemeIcon.Text = palette.IsDark ? "☀" : "☾";

            SetIconFg(_btnTheme, palette.TextSecondary);
            SetIconFg(_btnRefresh, palette.TextSecondary);
            SetIconFg(_btnResetPos, palette.TextSecondary);
            SetIconFg(_btnPin, IsPinned ? palette.AccentPrimary : palette.TextSecondary);
            SetIconFg(_btnClose, palette.TextSecondary);

            _ctxCard.Background = palette.CardBg;
            _ctxCard.BorderBrush = palette.CardBorder;
            _usageCard.Background = palette.CardBg;
            _usageCard.BorderBrush = palette.CardBorder;
            _recentCard.Background = palette.CardBg;
            _recentCard.BorderBrush = palette.CardBorder;

            _convTitleText.Foreground = palette.TextPrimary;
            _wsBadge.Background = palette.ButtonBg;
            _wsBadgeText.Foreground = palette.TextSecondary;
            _matchBadge.Background = palette.ButtonBg;
            _matchBadgeText.Foreground = palette.TextMuted;
            _modelLabelText.Foreground = palette.TextSecondary;
            _ctxBarTrack.Background = palette.TrackBg;
            _ctxRatioText.Foreground = palette.TextPrimary;
            _btnCompact.Background = palette.ButtonBg;
            _txtCompact.Foreground = palette.TextPrimary;
            _ctxCacheLine.Foreground = palette.TextSecondary;
            _ctxBreakdownText.Foreground = palette.TextMuted;
            _compactionHintText.Foreground = palette.TextMuted;
            _btnLimitMode.Background = palette.ButtonBg;
            _txtLimitMode.Foreground = palette.TextSecondary;

            _usageHeaderText.Foreground = palette.TextPrimary;
            _segWrap.Background = palette.ToggleTrackBg;
            _usageSummaryText.Foreground = palette.TextSecondary;
            _btnBudget.Background = palette.ButtonBg;
            _txtBudget.Foreground = palette.TextSecondary;
            _usageBarTrack.Background = palette.TrackBg;
            _sourceHintText.Foreground = palette.TextMuted;

            _recentHeaderText.Foreground = palette.TextPrimary;
            _recentSubText.Foreground = palette.TextMuted;

            UpdateSegmentVisual();
            if (_lastSnap != null) RenderSnapshot(_lastSnap, _windowMode);
        }

        private void SetIconFg(Border b, Brush brush)
        {
            TextBlock t = b.Child as TextBlock;
            if (t != null) t.Foreground = brush;
        }

        private void UpdateSegmentVisual()
        {
            bool is5h = _windowMode != "7d";
            _seg5h.Background = is5h ? _palette.ToggleActiveBg : Brushes.Transparent;
            _seg5h.BorderBrush = is5h ? _palette.ToggleActiveBorder : Brushes.Transparent;
            _segTxt5h.Foreground = is5h ? _palette.ToggleActiveText : _palette.ToggleInactiveText;

            _seg7d.Background = !is5h ? _palette.ToggleActiveBg : Brushes.Transparent;
            _seg7d.BorderBrush = !is5h ? _palette.ToggleActiveBorder : Brushes.Transparent;
            _segTxt7d.Foreground = !is5h ? _palette.ToggleActiveText : _palette.ToggleInactiveText;
        }

        public void RenderSnapshot(SnapshotDto snap, string windowMode)
        {
            if (snap == null) return;
            _lastSnap = snap;
            _windowMode = windowMode == "7d" ? "7d" : "5h";
            UpdateSegmentVisual();

            double barFullWidth = CardWidthDip - 46.0;

            // 1. Active conversation
            ActiveConversationDto ac = snap.ActiveConversation;
            if (ac != null)
            {
                _convTitleText.Text = string.IsNullOrEmpty(ac.Title) ? "当前对话" : ac.Title;
                _convTitleText.ToolTip = ac.Title;

                if (!string.IsNullOrEmpty(ac.WorkspaceName))
                {
                    _wsBadge.Visibility = Visibility.Visible;
                    _wsBadgeText.Text = ac.WorkspaceName;
                }
                else
                {
                    _wsBadge.Visibility = Visibility.Collapsed;
                }

                if (ac.IsPinned)
                {
                    _matchBadgeText.Text = "已固定 ×";
                    _matchBadgeText.Foreground = _palette.AccentPrimary;
                    _matchBadge.ToolTip = "点击恢复自动跟随当前 Antigravity 对话";
                }
                else
                {
                    _matchBadgeText.Text = "自动同步";
                    _matchBadgeText.Foreground = _palette.TextMuted;
                    _matchBadge.ToolTip = "自动跟踪当前活跃的 Antigravity 对话";
                }

                _modelDot.Fill = HudPalette.Solid(ac.ModelColor);
                _modelLabelText.Text = string.IsNullOrEmpty(ac.ModelLabel) ? "-" : ac.ModelLabel;

                // 5-minute Prompt Cache warm countdown badge
                int warmSec = ac.CacheWarmRemainingSec;
                if (warmSec > 0)
                {
                    int wm = warmSec / 60;
                    int ws = warmSec % 60;
                    _warmBadge.Background = _palette.SuccessBg;
                    _warmBadgeText.Foreground = _palette.SuccessText;
                    _warmBadgeText.Text = string.Format("保温 {0}:{1:00}", wm, ws);
                }
                else
                {
                    _warmBadge.Background = _palette.ButtonBg;
                    _warmBadgeText.Foreground = _palette.TextMuted;
                    _warmBadgeText.Text = "缓存已冷";
                }

                double pct = Math.Max(0.0, Math.Min(100.0, ac.ContextPercent));
                string pctStr = !string.IsNullOrEmpty(ac.ContextPercentText) ? ac.ContextPercentText : string.Format("{0:0.#}%", pct);
                _ctxBarFill.Background = HudPalette.ContextArcBrush(pct, _palette.IsDark);
                _ctxBarFill.Width = Math.Max(pct > 0 ? 6.0 : 0.0, barFullWidth * (pct / 100.0));

                _ctxRatioText.Text = string.Format("{0} / {1} · {2}",
                    ac.ContextFormatted ?? "0", ac.LimitFormatted ?? "1M", pctStr);
                if (pct >= 80.0) _ctxRatioText.Foreground = _palette.DangerText;
                else if (pct >= 60.0) _ctxRatioText.Foreground = _palette.WarningText;
                else _ctxRatioText.Foreground = _palette.TextPrimary;

                // Dual cache line (turn vs cumulative weighted)
                string turnC = !string.IsNullOrEmpty(ac.TurnCacheHitText) ? ac.TurnCacheHitText : "—";
                string sessC = !string.IsNullOrEmpty(ac.SessionCacheHitText) ? ac.SessionCacheHitText : "—";
                if (turnC == sessC)
                {
                    _ctxCacheLine.Text = "本轮缓存 " + turnC + "（与累计一致）";
                }
                else
                {
                    _ctxCacheLine.Text = "本轮缓存 " + turnC + " · 累计缓存 " + sessC;
                }

                string cw = ac.LastCacheCreationTokens > 0 ? (" · 写缓 " + FormatCompact(ac.LastCacheCreationTokens)) : "";
                string cp = ac.CheckpointCount > 0 ? string.Format(" · 已压缩 {0} 次", ac.CheckpointCount) : "";
                _ctxBreakdownText.Text = string.Format("输入 {0} · 读缓 {1}{2} · 输出 {3} · {4} 轮{5}",
                    FormatCompact(ac.LastInputTokens),
                    FormatCompact(ac.LastCacheReadTokens),
                    cw,
                    FormatCompact(ac.LastOutputTokens),
                    ac.RequestCount,
                    cp);

                // Compaction line + switchable ceiling badge
                string mode = ac.ContextLimitMode ?? "auto";
                _txtLimitMode.Text = mode == "256k" ? "分母: 256K ↻"
                    : (mode == "200k" ? "分母: 200K ↻" : string.Format("分母: 自动({0}) ↻", ac.LimitFormatted ?? "1M"));

                if (ac.CompactionLineTokens > 0)
                {
                    bool nearCompact = ac.DistanceToCompactionTokens <= (ac.CompactionLineTokens * 0.15);
                    _compactionHintText.Foreground = nearCompact ? _palette.WarningText : _palette.TextMuted;
                    _compactionHintText.Text = ac.DistanceToCompactionTokens > 0
                        ? string.Format("距压缩线(~{0}) 剩 {1}", ac.CompactionLineFormatted, ac.DistanceToCompactionFormatted)
                        : string.Format("已达参考压缩线 (~{0})", ac.CompactionLineFormatted);
                }
                else
                {
                    _compactionHintText.Foreground = _palette.TextMuted;
                    _compactionHintText.Text = string.Format("剩余可用 {0}", FormatCompact(Math.Max(0, ac.ContextLimit - ac.ContextTokens)));
                }
            }

            // 2. 5H / 7D Quota & Usage Card
            WindowUsageDto win = null;
            if (snap.Usage != null)
            {
                win = _windowMode == "7d" ? snap.Usage.SevenDay : snap.Usage.FiveHour;
            }
            bool hasOfficial = snap.OfficialQuota != null && snap.OfficialQuota.Available && snap.OfficialQuota.Groups != null && snap.OfficialQuota.Groups.Count > 0;
            _usageHeaderText.Text = _windowMode == "7d" ? "模型配额与用量（7D）" : "模型配额与用量（5H）";

            if (hasOfficial)
            {
                _officialPoolsPanel.Children.Clear();
                _officialPoolsPanel.Visibility = Visibility.Visible;
                _btnBudget.Visibility = Visibility.Collapsed;
                _budgetPresetsPanel.Visibility = Visibility.Collapsed;
                _usageBarTrack.Visibility = Visibility.Collapsed;

                string activeGroupName = snap.OfficialQuota.ActiveGroupName ?? "";

                for (int i = 0; i < snap.OfficialQuota.Groups.Count; i++)
                {
                    OfficialGroupDto g = snap.OfficialQuota.Groups[i];
                    OfficialBucketDto b = _windowMode == "7d" ? g.SevenDay : g.FiveHour;
                    if (b == null) continue;

                    bool isMatch = !string.IsNullOrEmpty(activeGroupName) && g.ShortName == activeGroupName;
                    double rem = Math.Max(0.0, Math.Min(100.0, b.RemainingPercent));

                    Border poolBox = new Border();
                    poolBox.CornerRadius = new CornerRadius(8);
                    poolBox.Padding = new Thickness(8, 6, 8, 6);
                    poolBox.Margin = new Thickness(0, i == 0 ? 0 : 5, 0, 0);
                    poolBox.Background = isMatch ? _palette.RowActiveBg : _palette.ToggleTrackBg;
                    poolBox.BorderThickness = new Thickness(isMatch ? 0.8 : 0);
                    poolBox.BorderBrush = isMatch ? _palette.ToggleActiveBorder : Brushes.Transparent;

                    StackPanel pStack = new StackPanel();
                    DockPanel pRow = new DockPanel();
                    pRow.Margin = new Thickness(0, 0, 0, 4);

                    TextBlock pVal = new TextBlock();
                    string resetPart = string.IsNullOrEmpty(b.ResetText) ? "满额" : b.ResetText;
                    pVal.Text = string.Format("剩 {0:0}% · {1}", Math.Round(rem), resetPart);
                    pVal.FontFamily = new FontFamily("Segoe UI Semibold, Microsoft YaHei UI");
                    pVal.FontSize = 10.5;
                    pVal.Foreground = rem <= 25.0 ? _palette.DangerText : (rem <= 50.0 ? _palette.WarningText : _palette.TextPrimary);
                    DockPanel.SetDock(pVal, Dock.Right);
                    pRow.Children.Add(pVal);

                    TextBlock pName = new TextBlock();
                    pName.Text = (isMatch ? "● " : "") + (g.ShortName ?? g.Name);
                    pName.FontFamily = new FontFamily("Microsoft YaHei UI Semibold, Segoe UI Semibold");
                    pName.FontSize = 11;
                    pName.Foreground = isMatch ? _palette.TextPrimary : _palette.TextSecondary;
                    pRow.Children.Add(pName);
                    pStack.Children.Add(pRow);

                    Border pTrack = new Border();
                    pTrack.Height = 5;
                    pTrack.CornerRadius = new CornerRadius(2.5);
                    pTrack.Background = _palette.TrackBg;
                    pTrack.ClipToBounds = true;

                    Border pFill = new Border();
                    pFill.Height = 5;
                    pFill.CornerRadius = new CornerRadius(2.5);
                    pFill.HorizontalAlignment = HorizontalAlignment.Left;
                    pFill.Background = HudPalette.QuotaArcBrush(rem, true, _palette.IsDark);
                    pFill.Width = Math.Max(rem > 0 ? 5.0 : 0.0, (barFullWidth - 16.0) * (rem / 100.0));
                    pTrack.Child = pFill;
                    pStack.Children.Add(pTrack);

                    poolBox.Child = pStack;
                    _officialPoolsPanel.Children.Add(poolBox);
                }

                _usageSummaryText.Text = string.Format("本地消耗 {0} · 有效 {1} · {2} 次",
                    win != null ? win.TotalFormatted : "0",
                    win != null ? win.ActiveFormatted : "0",
                    win != null ? win.Requests : 0);
                _sourceHintText.Text = "官方配额已通过 agy CLI 自动同步（每 60s 刷新，点击 ↻ 可立即更新）";
            }
            else
            {
                _officialPoolsPanel.Visibility = Visibility.Collapsed;
                _usageBarTrack.Visibility = Visibility.Visible;
                _btnBudget.Visibility = Visibility.Visible;

                double bPct = win != null ? win.BudgetPercent : 0.0;
                _usageSummaryText.Text = string.Format("总计 {0} · 有效 {1} · {2} 次",
                    win != null ? win.TotalFormatted : "0",
                    win != null ? win.ActiveFormatted : "0",
                    win != null ? win.Requests : 0);
                _txtBudget.Text = string.Format("预算 {0} ✎", win != null ? win.BudgetFormatted : "25M");
                _usageBarFill.Background = HudPalette.QuotaArcBrush(bPct, false, _palette.IsDark);
                _usageBarFill.Width = Math.Max(bPct > 0 ? 6.0 : 0.0, barFullWidth * (bPct / 100.0));
                _sourceHintText.Text = (snap.OfficialQuota != null && !string.IsNullOrEmpty(snap.OfficialQuota.Message))
                    ? snap.OfficialQuota.Message
                    : "本地精确 Token 统计 · 安装 agy CLI 后可自动显示官方配额%";
            }

            if (_budgetEditorOpen && !hasOfficial) RebuildBudgetPresets();

            // Render per-model bars
            _modelsList.Children.Clear();
            List<ModelUsageDto> models = (win != null && win.Models != null) ? win.Models : new List<ModelUsageDto>();
            if (models.Count == 0)
            {
                TextBlock empty = new TextBlock();
                empty.Text = "该时间窗口暂无模型调用记录";
                empty.FontSize = 11;
                empty.Foreground = _palette.TextMuted;
                empty.Margin = new Thickness(0, 2, 0, 2);
                _modelsList.Children.Add(empty);
            }
            else
            {
                int limit = Math.Min(4, models.Count);
                for (int i = 0; i < limit; i++)
                {
                    ModelUsageDto m = models[i];
                    StackPanel row = new StackPanel();
                    row.Margin = new Thickness(0, i == 0 ? 1 : 5, 0, 0);

                    DockPanel top = new DockPanel();
                    top.Margin = new Thickness(0, 0, 0, 2.5);

                    TextBlock val = new TextBlock();
                    val.Text = string.Format("{0} · {1}%", m.TotalFormatted ?? "0", m.SharePercent);
                    val.FontFamily = new FontFamily("Consolas, Segoe UI");
                    val.FontSize = 10.5;
                    val.Foreground = _palette.TextSecondary;
                    DockPanel.SetDock(val, Dock.Right);
                    top.Children.Add(val);

                    StackPanel left = new StackPanel();
                    left.Orientation = Orientation.Horizontal;
                    Ellipse dot = new Ellipse();
                    dot.Width = 6.5;
                    dot.Height = 6.5;
                    dot.Fill = HudPalette.Solid(m.Color);
                    dot.Margin = new Thickness(0, 0, 6, 0);
                    left.Children.Add(dot);

                    TextBlock lbl = new TextBlock();
                    lbl.Text = m.Label ?? m.Family;
                    lbl.FontFamily = new FontFamily("Segoe UI");
                    lbl.FontSize = 11;
                    lbl.Foreground = _palette.TextPrimary;
                    left.Children.Add(lbl);
                    top.Children.Add(left);
                    row.Children.Add(top);

                    Border track = new Border();
                    track.Height = 4;
                    track.CornerRadius = new CornerRadius(2);
                    track.Background = _palette.TrackBg;
                    track.ClipToBounds = true;

                    Border fill = new Border();
                    fill.Height = 4;
                    fill.CornerRadius = new CornerRadius(2);
                    fill.HorizontalAlignment = HorizontalAlignment.Left;
                    fill.Background = HudPalette.Solid(m.Color);
                    fill.Width = Math.Max(m.SharePercent > 0 ? 5.0 : 0.0, barFullWidth * (m.SharePercent / 100.0));
                    track.Child = fill;
                    row.Children.Add(track);

                    row.ToolTip = string.Format("{0}: 总计 {1} (有效 {2} · {3} 次调用)",
                        m.Label, m.TotalFormatted, m.ActiveFormatted, m.Requests);
                    _modelsList.Children.Add(row);
                }
            }

            // 3. Recent conversations quick switcher
            _recentList.Children.Clear();
            List<RecentConversationDto> recents = snap.RecentConversations ?? new List<RecentConversationDto>();
            int maxRec = Math.Min(4, recents.Count);
            for (int i = 0; i < maxRec; i++)
            {
                RecentConversationDto rc = recents[i];
                string targetId = rc.Id;

                Border item = new Border();
                item.CornerRadius = new CornerRadius(7);
                item.Padding = new Thickness(6, 4, 6, 4);
                item.Margin = new Thickness(0, 1, 0, 1);
                item.Cursor = Cursors.Hand;
                item.Background = rc.IsActive ? _palette.RowActiveBg : Brushes.Transparent;

                DockPanel line = new DockPanel();

                TextBlock pct = new TextBlock();
                string rcPctStr = !string.IsNullOrEmpty(rc.ContextPercentText)
                    ? rc.ContextPercentText
                    : string.Format("{0:0.#}%", rc.ContextPercent);
                pct.Text = string.Format("{0} · {1}", rcPctStr, rc.ContextFormatted ?? "0");
                pct.FontFamily = new FontFamily("Consolas, Segoe UI");
                pct.FontSize = 10;
                pct.Foreground = rc.ContextPercent >= 80.0 ? _palette.DangerText
                    : (rc.ContextPercent >= 60.0 ? _palette.WarningText : _palette.TextSecondary);
                pct.Margin = new Thickness(6, 0, 0, 0);
                pct.VerticalAlignment = VerticalAlignment.Center;
                DockPanel.SetDock(pct, Dock.Right);
                line.Children.Add(pct);

                StackPanel nameRow = new StackPanel();
                nameRow.Orientation = Orientation.Horizontal;
                nameRow.VerticalAlignment = VerticalAlignment.Center;

                Ellipse dot = new Ellipse();
                dot.Width = 5.5;
                dot.Height = 5.5;
                dot.Margin = new Thickness(0, 0, 6, 0);
                dot.Fill = rc.IsActive ? _palette.AccentPrimary : _palette.TrackBg;
                nameRow.Children.Add(dot);

                TextBlock t = new TextBlock();
                t.Text = string.IsNullOrEmpty(rc.Title) ? rc.Id.Substring(0, 8) : rc.Title;
                t.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
                t.FontSize = 11;
                t.Foreground = rc.IsActive ? _palette.TextPrimary : _palette.TextSecondary;
                t.TextTrimming = TextTrimming.CharacterEllipsis;
                t.MaxWidth = 180;
                nameRow.Children.Add(t);

                line.Children.Add(nameRow);
                item.Child = line;

                bool isAct = rc.IsActive;
                item.MouseEnter += delegate { if (!isAct) item.Background = _palette.RowHoverBg; };
                item.MouseLeave += delegate { item.Background = isAct ? _palette.RowActiveBg : Brushes.Transparent; };
                item.MouseLeftButtonUp += delegate (object s, MouseButtonEventArgs e)
                {
                    if (ConversationSelected != null) ConversationSelected(targetId);
                    e.Handled = true;
                };
                _recentList.Children.Add(item);
            }
        }

        private static string FormatCompact(long v)
        {
            if (v >= 1000000) return string.Format("{0:0.0}M", v / 1000000.0);
            if (v >= 10000) return string.Format("{0:0}K", Math.Round(v / 1000.0));
            if (v >= 1000) return string.Format("{0:0.0}K", v / 1000.0);
            return v.ToString();
        }
    }
}
