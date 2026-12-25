using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace ContextUsageHud
{
    public class HudPalette
    {
        public bool IsDark;
        public Brush PillBg;
        public Brush PillBorder;
        public Brush PillInnerHighlight;
        public Brush PillHoverBg;
        public Brush Divider;

        public Brush PopoverBg;
        public Brush PopoverBorder;
        public Brush CardBg;
        public Brush CardBorder;
        public Brush TrackBg;

        public Brush TextPrimary;
        public Brush TextSecondary;
        public Brush TextMuted;

        public Brush ToggleTrackBg;
        public Brush ToggleActiveBg;
        public Brush ToggleActiveBorder;
        public Brush ToggleActiveText;
        public Brush ToggleInactiveText;

        public Brush AccentPrimary;
        public Brush SuccessBg;
        public Brush SuccessText;
        public Brush WarningText;
        public Brush DangerText;
        public Brush RowHoverBg;
        public Brush RowActiveBg;
        public Brush ButtonBg;
        public Brush ButtonHoverBg;

        public Color ShadowColor;

        public static Color ParseHex(string hex, Color fallback)
        {
            if (string.IsNullOrEmpty(hex)) return fallback;
            try
            {
                object parsed = ColorConverter.ConvertFromString(hex);
                if (parsed is Color) return (Color)parsed;
            }
            catch { }
            return fallback;
        }

        public static SolidColorBrush Solid(string hex)
        {
            SolidColorBrush b = new SolidColorBrush(ParseHex(hex, Colors.White));
            b.Freeze();
            return b;
        }

        public static LinearGradientBrush Grad(string c1, string c2, double x1, double y1, double x2, double y2)
        {
            LinearGradientBrush g = new LinearGradientBrush(
                ParseHex(c1, Colors.White),
                ParseHex(c2, Colors.White),
                new Point(x1, y1),
                new Point(x2, y2));
            g.Freeze();
            return g;
        }

        public static HudPalette CreateDark()
        {
            // Harmonized directly with inori-yuzuriha dark rose palette (#2a201f / #332726 / #f09bb0)
            HudPalette p = new HudPalette();
            p.IsDark = true;
            p.PillBg = Grad("#E2332627", "#D8251C1D", 0, 0, 1, 1);
            p.PillBorder = Grad("#58F2C4CF", "#2E7DD3FC", 0, 0, 1, 1);
            p.PillInnerHighlight = Solid("#1AFCECF0");
            p.PillHoverBg = Solid("#1CF2C4CF");
            p.Divider = Grad("#08F2C4CF", "#3CF2C4CF", 0, 0, 0, 1);

            p.PopoverBg = Grad("#F22D2223", "#EE231A1B", 0, 0, 0, 1);
            p.PopoverBorder = Grad("#4EF2C4CF", "#26F2C4CF", 0, 0, 1, 1);
            p.CardBg = Solid("#6E392C2C");
            p.CardBorder = Solid("#22F2C4CF");
            p.TrackBg = Solid("#28FFFFFF");

            p.TextPrimary = Solid("#F5EBEC");
            p.TextSecondary = Solid("#D6C2C6");
            p.TextMuted = Solid("#9E888D");

            p.ToggleTrackBg = Solid("#681B1415");
            p.ToggleActiveBg = Grad("#68F09BB0", "#4CF2C68A", 0, 0, 1, 1);
            p.ToggleActiveBorder = Solid("#88F5B2C2");
            p.ToggleActiveText = Solid("#FFF6F8");
            p.ToggleInactiveText = Solid("#A69196");

            p.AccentPrimary = Solid("#F09BB0");
            p.SuccessBg = Solid("#269AD1B4");
            p.SuccessText = Solid("#9AD1B4");
            p.WarningText = Solid("#F2C68A");
            p.DangerText = Solid("#F07B8C");
            p.RowHoverBg = Solid("#1EF2C4CF");
            p.RowActiveBg = Solid("#2CF09BB0");
            p.ButtonBg = Solid("#24F2C4CF");
            p.ButtonHoverBg = Solid("#3CF09BB0");

            p.ShadowColor = Color.FromArgb(190, 10, 4, 6);
            return p;
        }

        public static HudPalette CreateLight()
        {
            // Harmonized directly with inori-light palette (#fdf6f4 / #f5e8e6 / #be4466)
            HudPalette p = new HudPalette();
            p.IsDark = false;
            p.PillBg = Grad("#F0FDF6F4", "#EAF4E7E4", 0, 0, 1, 1);
            p.PillBorder = Grad("#55BE4466", "#353C6E85", 0, 0, 1, 1);
            p.PillInnerHighlight = Solid("#80FFFFFF");
            p.PillHoverBg = Solid("#14BE4466");
            p.Divider = Solid("#308F5C69");

            p.PopoverBg = Grad("#F7FDF7F5", "#F5F4E9E6", 0, 0, 0, 1);
            p.PopoverBorder = Solid("#458F5C69");
            p.CardBg = Solid("#95FFFFFF");
            p.CardBorder = Solid("#268F5C69");
            p.TrackBg = Solid("#1E2E1F24");

            p.TextPrimary = Solid("#2E1F24");
            p.TextSecondary = Solid("#5D454D");
            p.TextMuted = Solid("#846971");

            p.ToggleTrackBg = Solid("#1A8F5C69");
            p.ToggleActiveBg = Grad("#D8BE4466", "#D8D66378", 0, 0, 1, 1);
            p.ToggleActiveBorder = Solid("#B0BE4466");
            p.ToggleActiveText = Solid("#FFF9FA");
            p.ToggleInactiveText = Solid("#7A5F68");

            p.AccentPrimary = Solid("#BE4466");
            p.SuccessBg = Solid("#222C7A57");
            p.SuccessText = Solid("#2C7A57");
            p.WarningText = Solid("#9E6B24");
            p.DangerText = Solid("#C43B52");
            p.RowHoverBg = Solid("#14BE4466");
            p.RowActiveBg = Solid("#22BE4466");
            p.ButtonBg = Solid("#18BE4466");
            p.ButtonHoverBg = Solid("#2EBE4466");

            p.ShadowColor = Color.FromArgb(90, 46, 31, 36);
            return p;
        }

        public static Brush ContextArcBrush(double percent, bool isDark)
        {
            if (percent >= 80.0)
            {
                return isDark
                    ? Grad("#F07B8C", "#FB7185", 0, 0, 1, 1)
                    : Grad("#C43B52", "#E11D48", 0, 0, 1, 1);
            }
            if (percent >= 60.0)
            {
                return isDark
                    ? Grad("#F2C68A", "#FB923C", 0, 0, 1, 1)
                    : Grad("#D97706", "#EA580C", 0, 0, 1, 1);
            }
            return isDark
                ? Grad("#7DD3FC", "#C084FC", 0, 0, 1, 1)
                : Grad("#0284C7", "#9333EA", 0, 0, 1, 1);
        }

        public static Color ContextGlowColor(double percent)
        {
            if (percent >= 80.0) return ParseHex("#F07B8C", Colors.Coral);
            if (percent >= 60.0) return ParseHex("#F2C68A", Colors.Gold);
            return ParseHex("#7DD3FC", Colors.DeepSkyBlue);
        }

        public static Brush QuotaArcBrush(double percent, bool isOfficialRemaining, bool isDark)
        {
            bool warn = isOfficialRemaining ? (percent <= 25.0) : (percent >= 85.0);
            bool mid = isOfficialRemaining ? (percent <= 50.0) : (percent >= 65.0);
            if (warn)
            {
                return isDark
                    ? Grad("#F07B8C", "#FB7185", 0, 0, 1, 1)
                    : Grad("#C43B52", "#E11D48", 0, 0, 1, 1);
            }
            if (mid)
            {
                return isDark
                    ? Grad("#F2C68A", "#FB923C", 0, 0, 1, 1)
                    : Grad("#D97706", "#EA580C", 0, 0, 1, 1);
            }
            return isDark
                ? Grad("#F09BB0", "#F2C68A", 0, 0, 1, 1)
                : Grad("#BE4466", "#D97706", 0, 0, 1, 1);
        }

        public static Color QuotaGlowColor(double percent, bool isOfficialRemaining)
        {
            bool warn = isOfficialRemaining ? (percent <= 25.0) : (percent >= 85.0);
            if (warn) return ParseHex("#F07B8C", Colors.Coral);
            return ParseHex("#F09BB0", Colors.HotPink);
        }

        public static Geometry BuildArcGeometry(double cx, double cy, double radius, double percent)
        {
            double clamped = Math.Max(0.0, Math.Min(100.0, percent));
            if (clamped <= 0.1) return Geometry.Empty;
            if (clamped >= 99.9) clamped = 99.9;

            double startAngle = -90.0;
            double sweep = (clamped / 100.0) * 360.0;
            double endAngle = startAngle + sweep;

            double startRad = startAngle * Math.PI / 180.0;
            double endRad = endAngle * Math.PI / 180.0;

            Point p1 = new Point(cx + radius * Math.Cos(startRad), cy + radius * Math.Sin(startRad));
            Point p2 = new Point(cx + radius * Math.Cos(endRad), cy + radius * Math.Sin(endRad));

            PathFigure fig = new PathFigure();
            fig.StartPoint = p1;
            fig.IsClosed = false;
            fig.Segments.Add(new ArcSegment(
                p2,
                new Size(radius, radius),
                0.0,
                sweep > 180.0,
                SweepDirection.Clockwise,
                true));

            PathGeometry geo = new PathGeometry();
            geo.Figures.Add(fig);
            geo.Freeze();
            return geo;
        }

        public static DropShadowEffect CreateGlow(Color color, double blur, double opacity)
        {
            DropShadowEffect e = new DropShadowEffect();
            e.Color = color;
            e.ShadowDepth = 0;
            e.BlurRadius = blur;
            e.Opacity = opacity;
            e.Freeze();
            return e;
        }
    }
}
