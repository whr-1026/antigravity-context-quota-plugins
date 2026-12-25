using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace GeminiQuotaBuddy
{
    public class BuddyPalette
    {
        public bool IsDark;
        public Brush DockBg;
        public Brush DockBorder;
        public Brush DockHighlight;
        public Brush BubbleBg;
        public Brush BubbleBorder;

        public Brush PopoverBg;
        public Brush PopoverBorder;
        public Brush CardBg;
        public Brush CardBorder;
        public Brush TrackBg;

        public Brush TextPrimary;
        public Brush TextSecondary;
        public Brush TextMuted;

        public Brush Badge5hBg;
        public Brush Badge5hText;
        public Brush Badge7dBg;
        public Brush Badge7dText;

        public Brush ToggleTrackBg;
        public Brush ToggleActiveBg;
        public Brush ToggleActiveBorder;
        public Brush ToggleActiveText;
        public Brush ToggleInactiveText;

        public Brush AccentPrimary;
        public Brush SuccessText;
        public Brush WarningText;
        public Brush DangerText;
        public Brush ButtonBg;
        public Brush ButtonHoverBg;
        public Brush ActivePoolBg;

        public Color ShadowColor;

        public static Color Hex(string hex, Color fallback)
        {
            if (string.IsNullOrEmpty(hex)) return fallback;
            try
            {
                object o = ColorConverter.ConvertFromString(hex);
                if (o is Color) return (Color)o;
            }
            catch { }
            return fallback;
        }

        public static SolidColorBrush Solid(string hex)
        {
            SolidColorBrush b = new SolidColorBrush(Hex(hex, Colors.White));
            b.Freeze();
            return b;
        }

        public static LinearGradientBrush Grad(string c1, string c2, double x1, double y1, double x2, double y2)
        {
            LinearGradientBrush g = new LinearGradientBrush(Hex(c1, Colors.White), Hex(c2, Colors.White), new Point(x1, y1), new Point(x2, y2));
            g.Freeze();
            return g;
        }

        public static BuddyPalette CreateDark()
        {
            // Starry violet-rose glass harmonized with inori-dark (#2a201f) + Gemini Catgirl (#7c8cff / #f09bb0)
            BuddyPalette p = new BuddyPalette();
            p.IsDark = true;
            p.DockBg = Grad("#E22F2329", "#DA231A21", 0, 0, 1, 1);
            p.DockBorder = Grad("#66C8A2FF", "#48F09BB0", 0, 0, 1, 1);
            p.DockHighlight = Solid("#1EFFF2F8");
            p.BubbleBg = Grad("#F0342632", "#EA261C25", 0, 0, 1, 1);
            p.BubbleBorder = Grad("#70D8B4FE", "#55F09BB0", 0, 0, 1, 1);

            p.PopoverBg = Grad("#F32B2127", "#EF211920", 0, 0, 0, 1);
            p.PopoverBorder = Grad("#58D8B4FE", "#36F09BB0", 0, 0, 1, 1);
            p.CardBg = Solid("#72382B33");
            p.CardBorder = Solid("#28E0B8FF");
            p.TrackBg = Solid("#28FFFFFF");

            p.TextPrimary = Solid("#F7EEF3");
            p.TextSecondary = Solid("#D7C4D0");
            p.TextMuted = Solid("#9E8A98");

            p.Badge5hBg = Grad("#4C818CF8", "#4CF09BB0", 0, 0, 1, 1);
            p.Badge5hText = Solid("#FFF4FA");
            p.Badge7dBg = Grad("#48C084FC", "#48F2C68A", 0, 0, 1, 1);
            p.Badge7dText = Solid("#FFF7EB");

            p.ToggleTrackBg = Solid("#68191218");
            p.ToggleActiveBg = Grad("#70A78BFA", "#58F09BB0", 0, 0, 1, 1);
            p.ToggleActiveBorder = Solid("#90D8B4FE");
            p.ToggleActiveText = Solid("#FFFFFF");
            p.ToggleInactiveText = Solid("#A895A2");

            p.AccentPrimary = Solid("#D8B4FE");
            p.SuccessText = Solid("#9AD1B4");
            p.WarningText = Solid("#F2C68A");
            p.DangerText = Solid("#F07B8C");
            p.ButtonBg = Solid("#26E0B8FF");
            p.ButtonHoverBg = Solid("#42D8B4FE");
            p.ActivePoolBg = Solid("#30C084FC");

            p.ShadowColor = Color.FromArgb(200, 10, 4, 14);
            return p;
        }

        public static BuddyPalette CreateLight()
        {
            BuddyPalette p = new BuddyPalette();
            p.IsDark = false;
            p.DockBg = Grad("#F2FDF7FA", "#ECF4EAF2", 0, 0, 1, 1);
            p.DockBorder = Grad("#689333EA", "#50BE4466", 0, 0, 1, 1);
            p.DockHighlight = Solid("#90FFFFFF");
            p.BubbleBg = Solid("#F6FFF9FC");
            p.BubbleBorder = Solid("#609333EA");

            p.PopoverBg = Grad("#F8FDF8FB", "#F5F4ECF3", 0, 0, 0, 1);
            p.PopoverBorder = Solid("#488F5C85");
            p.CardBg = Solid("#A8FFFFFF");
            p.CardBorder = Solid("#288F5C85");
            p.TrackBg = Solid("#1E2E1F2A");

            p.TextPrimary = Solid("#2B1D28");
            p.TextSecondary = Solid("#5B4456");
            p.TextMuted = Solid("#82687C");

            p.Badge5hBg = Solid("#267C3AED");
            p.Badge5hText = Solid("#5B21B6");
            p.Badge7dBg = Solid("#24BE4466");
            p.Badge7dText = Solid("#9D174D");

            p.ToggleTrackBg = Solid("#187C3AED");
            p.ToggleActiveBg = Grad("#D07C3AED", "#D0BE4466", 0, 0, 1, 1);
            p.ToggleActiveBorder = Solid("#A07C3AED");
            p.ToggleActiveText = Solid("#FFFFFF");
            p.ToggleInactiveText = Solid("#6E566A");

            p.AccentPrimary = Solid("#7C3AED");
            p.SuccessText = Solid("#2C7A57");
            p.WarningText = Solid("#B45309");
            p.DangerText = Solid("#C43B52");
            p.ButtonBg = Solid("#187C3AED");
            p.ButtonHoverBg = Solid("#2E7C3AED");
            p.ActivePoolBg = Solid("#1E7C3AED");

            p.ShadowColor = Color.FromArgb(95, 45, 25, 55);
            return p;
        }

        public static Brush QuotaBarBrush(double remainingPct, bool isDark)
        {
            if (remainingPct <= 25.0)
            {
                return isDark ? Grad("#F07B8C", "#FB7185", 0, 0, 1, 0) : Grad("#C43B52", "#E11D48", 0, 0, 1, 0);
            }
            if (remainingPct <= 50.0)
            {
                return isDark ? Grad("#F2C68A", "#FB923C", 0, 0, 1, 0) : Grad("#D97706", "#EA580C", 0, 0, 1, 0);
            }
            return isDark ? Grad("#7DD3FC", "#D8B4FE", 0, 0, 1, 0) : Grad("#3B82F6", "#9333EA", 0, 0, 1, 0);
        }

        public static Brush Quota7dBarBrush(double remainingPct, bool isDark)
        {
            if (remainingPct <= 25.0)
            {
                return isDark ? Grad("#F07B8C", "#FB7185", 0, 0, 1, 0) : Grad("#C43B52", "#E11D48", 0, 0, 1, 0);
            }
            if (remainingPct <= 50.0)
            {
                return isDark ? Grad("#F2C68A", "#FB923C", 0, 0, 1, 0) : Grad("#D97706", "#EA580C", 0, 0, 1, 0);
            }
            return isDark ? Grad("#F09BB0", "#F2C68A", 0, 0, 1, 0) : Grad("#DB2777", "#D97706", 0, 0, 1, 0);
        }

        public static Color AuraColor(double remaining5hPct)
        {
            if (remaining5hPct <= 25.0) return Hex("#F07B8C", Colors.Coral);
            if (remaining5hPct <= 50.0) return Hex("#F2C68A", Colors.Gold);
            return Hex("#C084FC", Colors.MediumPurple);
        }

        public static DropShadowEffect Glow(Color c, double blur, double opacity)
        {
            DropShadowEffect e = new DropShadowEffect();
            e.Color = c;
            e.ShadowDepth = 0;
            e.BlurRadius = blur;
            e.Opacity = opacity;
            e.Freeze();
            return e;
        }
    }
}
