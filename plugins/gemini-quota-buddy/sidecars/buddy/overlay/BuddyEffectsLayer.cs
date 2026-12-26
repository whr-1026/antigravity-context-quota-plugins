using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace GeminiQuotaBuddy
{
    internal enum ParticleKind
    {
        Snow,
        Stardust,
        Sakura,
        Heart,
        BurstStar,
        Zzz,
        SparkMote
    }

    internal class FxParticle
    {
        public UIElement Visual;
        public TranslateTransform Pos;
        public RotateTransform Rot;
        public ScaleTransform Scale;
        public ParticleKind Kind;
        public double X;
        public double Y;
        public double Vx;
        public double Vy;
        public double Gravity;
        public double Drag;
        public double Angle;
        public double Spin;
        public double SwayAmp;
        public double SwayFreq;
        public double SwayPhase;
        public double BaseScale;
        public double Age;
        public double MaxAge;
        public double MaxOpacity;
    }

    /// <summary>
    /// High-craft vector accessory, expression sticker, aura, and 60 FPS particle engine
    /// aligned to the exact anatomy of gemini-chibi.png (normalized 100 x 138 coordinate frame).
    /// </summary>
    public class BuddyEffectsLayer
    {
        private static readonly Geometry GeoStar4 = FreezeGeo("M 6,0 L 7.35,4.65 L 12,6 L 7.35,7.35 L 6,12 L 4.65,7.35 L 0,6 L 4.65,4.65 Z");
        private static readonly Geometry GeoHeart = FreezeGeo("M 6,10.6 C 6,10.6 1,7.3 1,3.9 C 1,2.1 2.4,0.8 4.0,0.8 C 5.0,0.8 5.7,1.4 6.0,2.1 C 6.3,1.4 7.0,0.8 8.0,0.8 C 9.6,0.8 11,2.1 11,3.9 C 11,7.3 6,10.6 6,10.6 Z");
        private static readonly Geometry GeoPetal = FreezeGeo("M 5,0 C 8.4,1.6 9.5,5.8 6.8,9.6 C 5.9,10.7 5.3,10.2 5,9.0 C 4.7,10.2 4.1,10.7 3.2,9.6 C 0.5,5.8 1.6,1.6 5,0 Z");
        private static readonly Geometry GeoSnow = FreezeGeo("M 5,0.4 L 5,9.6 M 0.9,2.7 L 9.1,7.3 M 9.1,2.7 L 0.9,7.3");
        private static readonly Geometry GeoCrescent = FreezeGeo("M 8.5,1.2 A 6.2,6.2 0 1,0 13.8,10.2 A 4.9,4.9 0 1,1 8.5,1.2 Z");

        private readonly Random _rng = new Random();
        private readonly List<FxParticle> _particles = new List<FxParticle>();

        private readonly Canvas _particleCanvas;
        private readonly Canvas _charCanvas;
        private readonly ScaleTransform _charScale;

        // Character-attached layers (all in 100 x 138 normalized space)
        private Canvas _blushGroup;
        private Canvas _accHalo;
        private TranslateTransform _haloOrbPos;
        private Canvas _accCrown;
        private Canvas _accRibbon;
        private Canvas _accGlasses;

        private Canvas _sweatGroup;
        private TranslateTransform _sweatDropPos;
        private Canvas _lowBattGroup;
        private Rectangle _lowBattBar;
        private Canvas _workGroup;
        private RotateTransform _workOrbitRot;
        private RotateTransform _workOuterRot;
        private RotateTransform _workPrismRot;
        private Canvas _sleepMoonGroup;
        private double _workSparkAccum = 0.0;

        private System.Windows.Shapes.Path _orbitStar1;
        private System.Windows.Shapes.Path _orbitStar2;
        private TranslateTransform _orbitStar1Pos;
        private TranslateTransform _orbitStar2Pos;

        private string _particleMode = "snow";
        private string _accessory = "halo";
        private double _ambientAccum = 0.0;
        private double _zzzAccum = 0.0;
        private double _blushCurrent = 0.0;
        private double _blushTarget = 0.0;
        private double _sweatPhase = 0.0;

        public BuddyEffectsLayer(Canvas particleCanvas, Canvas charOverlayCanvas)
        {
            _particleCanvas = particleCanvas;
            _charCanvas = charOverlayCanvas;
            _charScale = new ScaleTransform(0.62, 0.62);
            _charCanvas.RenderTransform = _charScale;
            BuildCharacterOverlays();
        }

        private static Geometry FreezeGeo(string pathData)
        {
            Geometry g = Geometry.Parse(pathData);
            if (g.CanFreeze) g.Freeze();
            return g;
        }

        public void SetSpriteSize(double widthDip, double heightDip)
        {
            double sx = widthDip / 100.0;
            double sy = heightDip / 138.0;
            double s = Math.Min(sx, sy);
            _charScale.ScaleX = s;
            _charScale.ScaleY = s;
        }

        public void SetParticleMode(string mode)
        {
            string next = (mode == "stardust" || mode == "sakura" || mode == "off") ? mode : "snow";
            bool changed = next != _particleMode;
            _particleMode = next;
            if (!changed) return;

            // Immediately clear old ambient particles so switching feels crisp and instant
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                ParticleKind k = _particles[i].Kind;
                if (k == ParticleKind.Snow || k == ParticleKind.Stardust || k == ParticleKind.Sakura)
                {
                    _particleCanvas.Children.Remove(_particles[i].Visual);
                    _particles.RemoveAt(i);
                }
            }
            _ambientAccum = 0.0;
            _needImmediateSeed = (_particleMode != "off");
        }

        private bool _needImmediateSeed = false;

        public void SetAccessory(string acc)
        {
            _accessory = (acc == "crown" || acc == "ribbon" || acc == "glasses" || acc == "none") ? acc : "halo";
            _accHalo.Visibility = _accessory == "halo" ? Visibility.Visible : Visibility.Collapsed;
            _accCrown.Visibility = _accessory == "crown" ? Visibility.Visible : Visibility.Collapsed;
            _accRibbon.Visibility = _accessory == "ribbon" ? Visibility.Visible : Visibility.Collapsed;
            _accGlasses.Visibility = _accessory == "glasses" ? Visibility.Visible : Visibility.Collapsed;
        }

        public void SetBlushTarget(double target)
        {
            _blushTarget = Math.Max(0.0, Math.Min(1.0, target));
        }

        private void BuildCharacterOverlays()
        {
            // 1. Dual orbiting Gemini 4-point sparkles
            _orbitStar1 = new System.Windows.Shapes.Path();
            _orbitStar1.Data = GeoStar4;
            _orbitStar1.Fill = BuddyPalette.Grad("#7DD3FC", "#F09BB0", 0, 0, 1, 1);
            _orbitStar1.Effect = BuddyPalette.Glow(BuddyPalette.Hex("#7DD3FC", Colors.SkyBlue), 7.0, 0.75);
            _orbitStar1Pos = new TranslateTransform(80, 6);
            TransformGroup tg1 = new TransformGroup();
            tg1.Children.Add(new ScaleTransform(1.05, 1.05));
            tg1.Children.Add(_orbitStar1Pos);
            _orbitStar1.RenderTransform = tg1;
            _charCanvas.Children.Add(_orbitStar1);

            _orbitStar2 = new System.Windows.Shapes.Path();
            _orbitStar2.Data = GeoStar4;
            _orbitStar2.Fill = BuddyPalette.Grad("#F2C68A", "#D8B4FE", 0, 0, 1, 1);
            _orbitStar2.Effect = BuddyPalette.Glow(BuddyPalette.Hex("#F2C68A", Colors.Gold), 6.0, 0.70);
            _orbitStar2Pos = new TranslateTransform(4, 18);
            TransformGroup tg2 = new TransformGroup();
            tg2.Children.Add(new ScaleTransform(0.75, 0.75));
            tg2.Children.Add(_orbitStar2Pos);
            _orbitStar2.RenderTransform = tg2;
            _charCanvas.Children.Add(_orbitStar2);

            // 2. Anatomical Rosy Cheek Blushes (aligned to chibi's -21 deg tilted cheeks)
            _blushGroup = new Canvas();
            _blushGroup.Opacity = 0.0;
            RadialGradientBrush blushBrush = new RadialGradientBrush();
            blushBrush.GradientStops.Add(new GradientStop(Color.FromArgb(195, 255, 118, 158), 0.0));
            blushBrush.GradientStops.Add(new GradientStop(Color.FromArgb(95, 255, 145, 180), 0.55));
            blushBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 145, 180), 1.0));
            blushBrush.Freeze();

            Ellipse bLeft = new Ellipse();
            bLeft.Width = 14; bLeft.Height = 7.5;
            bLeft.Fill = blushBrush;
            bLeft.RenderTransformOrigin = new Point(0.5, 0.5);
            bLeft.RenderTransform = new RotateTransform(-21);
            Canvas.SetLeft(bLeft, 32.5); Canvas.SetTop(bLeft, 54.5);
            _blushGroup.Children.Add(bLeft);

            Ellipse bRight = new Ellipse();
            bRight.Width = 14; bRight.Height = 7.5;
            bRight.Fill = blushBrush;
            bRight.RenderTransformOrigin = new Point(0.5, 0.5);
            bRight.RenderTransform = new RotateTransform(-21);
            Canvas.SetLeft(bRight, 57.5); Canvas.SetTop(bRight, 46.5);
            _blushGroup.Children.Add(bRight);

            // Tiny cute anime blush slash lines
            Pen slashPen = new Pen(BuddyPalette.Solid("#B8FF6B9C"), 0.85);
            slashPen.StartLineCap = PenLineCap.Round;
            slashPen.EndLineCap = PenLineCap.Round;
            slashPen.Freeze();
            System.Windows.Shapes.Path slashes = new System.Windows.Shapes.Path();
            slashes.Stroke = slashPen.Brush;
            slashes.StrokeThickness = 0.85;
            slashes.StrokeStartLineCap = PenLineCap.Round;
            slashes.StrokeEndLineCap = PenLineCap.Round;
            slashes.Data = FreezeGeo("M 37.5,58.8 L 39.2,56.5 M 40.2,58.0 L 41.9,55.7 M 62.5,50.8 L 64.2,48.5 M 65.2,50.0 L 66.9,47.7");
            _blushGroup.Children.Add(slashes);
            _charCanvas.Children.Add(_blushGroup);

            // 3. Accessory: Celestial Halo (星光光环)
            _accHalo = new Canvas();
            _accHalo.RenderTransform = new RotateTransform(-12, 46, -2);
            Ellipse haloOuter = new Ellipse();
            haloOuter.Width = 46; haloOuter.Height = 12;
            haloOuter.Stroke = BuddyPalette.Grad("#E9D5FF", "#7DD3FC", 0, 0, 1, 0);
            haloOuter.StrokeThickness = 2.2;
            haloOuter.Effect = BuddyPalette.Glow(BuddyPalette.Hex("#D8B4FE", Colors.Violet), 8.0, 0.85);
            Canvas.SetLeft(haloOuter, 23); Canvas.SetTop(haloOuter, -8);
            _accHalo.Children.Add(haloOuter);

            Ellipse haloInner = new Ellipse();
            haloInner.Width = 46; haloInner.Height = 12;
            haloInner.Stroke = BuddyPalette.Solid("#DDFDF4FF");
            haloInner.StrokeThickness = 0.85;
            Canvas.SetLeft(haloInner, 23); Canvas.SetTop(haloInner, -8);
            _accHalo.Children.Add(haloInner);

            System.Windows.Shapes.Path haloGem = new System.Windows.Shapes.Path();
            haloGem.Data = GeoStar4;
            haloGem.Fill = BuddyPalette.Grad("#FFFBEB", "#F9A8D4", 0, 0, 1, 1);
            haloGem.Effect = BuddyPalette.Glow(BuddyPalette.Hex("#FDE68A", Colors.Gold), 5.0, 0.9);
            _haloOrbPos = new TranslateTransform(46, -8);
            TransformGroup htg = new TransformGroup();
            htg.Children.Add(new ScaleTransform(0.65, 0.65));
            htg.Children.Add(_haloOrbPos);
            haloGem.RenderTransform = htg;
            _accHalo.Children.Add(haloGem);
            _charCanvas.Children.Add(_accHalo);

            // 4. Accessory: Starlight Mini Tiara / Crown (星辰小皇冠)
            _accCrown = new Canvas();
            _accCrown.RenderTransform = new RotateTransform(-16, 44, 12);
            System.Windows.Shapes.Path crownBody = new System.Windows.Shapes.Path();
            crownBody.Data = FreezeGeo("M 31,15.5 L 33.5,5.5 L 39.5,10.5 L 44.5,2.2 L 49.5,10.5 L 55.5,5.5 L 58,15.5 Q 44.5,18.2 31,15.5 Z");
            crownBody.Fill = BuddyPalette.Grad("#FDE68A", "#F59E0B", 0, 0, 0, 1);
            crownBody.Stroke = BuddyPalette.Solid("#FFFBEB");
            crownBody.StrokeThickness = 0.9;
            crownBody.Effect = BuddyPalette.Glow(BuddyPalette.Hex("#FBBF24", Colors.Gold), 6.0, 0.65);
            _accCrown.Children.Add(crownBody);

            // Center Gemini prism jewel in crown
            System.Windows.Shapes.Path crownGem = new System.Windows.Shapes.Path();
            crownGem.Data = FreezeGeo("M 44.5,8.0 L 47.0,11.6 L 44.5,15.0 L 42.0,11.6 Z");
            crownGem.Fill = BuddyPalette.Grad("#7DD3FC", "#F472B6", 0, 0, 1, 1);
            crownGem.Stroke = BuddyPalette.Solid("#FFFFFF");
            crownGem.StrokeThickness = 0.55;
            _accCrown.Children.Add(crownGem);

            // Delicate pearl tips
            double[] px = { 33.5, 44.5, 55.5 };
            double[] py = { 4.8, 1.6, 4.8 };
            for (int i = 0; i < 3; i++)
            {
                Ellipse pearl = new Ellipse();
                pearl.Width = 2.8; pearl.Height = 2.8;
                pearl.Fill = BuddyPalette.Solid("#FFFDF7");
                Canvas.SetLeft(pearl, px[i] - 1.4);
                Canvas.SetTop(pearl, py[i] - 1.4);
                _accCrown.Children.Add(pearl);
            }
            _charCanvas.Children.Add(_accCrown);

            // 5. Accessory: Rose-Gold Cat-Ear Ribbon Bow (玫瑰蝴蝶结) perched on viewer-left ear
            _accRibbon = new Canvas();
            _accRibbon.RenderTransform = new RotateTransform(-28, 22, 23);
            System.Windows.Shapes.Path ribTails = new System.Windows.Shapes.Path();
            ribTails.Data = FreezeGeo("M 21,24 L 15.5,33 L 19.5,31.5 L 22,26 M 23,24 L 28.5,33 L 24.5,31.5 L 22,26");
            ribTails.Fill = BuddyPalette.Grad("#F472B6", "#BE185D", 0, 0, 0, 1);
            ribTails.Stroke = BuddyPalette.Solid("#FDE68A");
            ribTails.StrokeThickness = 0.6;
            _accRibbon.Children.Add(ribTails);

            System.Windows.Shapes.Path ribLeft = new System.Windows.Shapes.Path();
            ribLeft.Data = FreezeGeo("M 22,23 C 14,16 8.5,19 10.5,25.5 C 12,30 18.5,27 22,24 Z");
            ribLeft.Fill = BuddyPalette.Grad("#FBCFE8", "#EC4899", 0, 0, 1, 1);
            ribLeft.Stroke = BuddyPalette.Solid("#FFF1F2");
            ribLeft.StrokeThickness = 0.75;
            _accRibbon.Children.Add(ribLeft);

            System.Windows.Shapes.Path ribRight = new System.Windows.Shapes.Path();
            ribRight.Data = FreezeGeo("M 22,23 C 30,16 35.5,19 33.5,25.5 C 32,30 25.5,27 22,24 Z");
            ribRight.Fill = BuddyPalette.Grad("#FBCFE8", "#EC4899", 1, 0, 0, 1);
            ribRight.Stroke = BuddyPalette.Solid("#FFF1F2");
            ribRight.StrokeThickness = 0.75;
            _accRibbon.Children.Add(ribRight);

            Ellipse ribKnot = new Ellipse();
            ribKnot.Width = 5.2; ribKnot.Height = 5.2;
            ribKnot.Fill = BuddyPalette.Grad("#FEF08A", "#F59E0B", 0, 0, 1, 1);
            ribKnot.Stroke = BuddyPalette.Solid("#FFFBEB");
            ribKnot.StrokeThickness = 0.6;
            Canvas.SetLeft(ribKnot, 19.4); Canvas.SetTop(ribKnot, 21.0);
            _accRibbon.Children.Add(ribKnot);
            _accRibbon.Effect = BuddyPalette.Glow(BuddyPalette.Hex("#F472B6", Colors.HotPink), 5.0, 0.45);
            _charCanvas.Children.Add(_accRibbon);

            // 6. Accessory: Starlight Tinted Sunglasses (星光小墨镜) aligned to tilted chibi eyes
            _accGlasses = new Canvas();
            _accGlasses.RenderTransform = new RotateTransform(-21, 51.2, 48.7);
            Brush lensFill = BuddyPalette.Grad("#D83B1D5A", "#D01E1B4B", 0, 0, 1, 1);
            Brush frameStroke = BuddyPalette.Grad("#FDE68A", "#F472B6", 0, 0, 1, 0);

            Border lensL = new Border();
            lensL.Width = 17.5; lensL.Height = 11.5;
            lensL.CornerRadius = new CornerRadius(5.5, 5.5, 7.5, 7.5);
            lensL.Background = lensFill;
            lensL.BorderBrush = frameStroke;
            lensL.BorderThickness = new Thickness(1.3);
            Canvas.SetLeft(lensL, 32.0); Canvas.SetTop(lensL, 42.8);
            _accGlasses.Children.Add(lensL);

            Border lensR = new Border();
            lensR.Width = 17.5; lensR.Height = 11.5;
            lensR.CornerRadius = new CornerRadius(5.5, 5.5, 7.5, 7.5);
            lensR.Background = lensFill;
            lensR.BorderBrush = frameStroke;
            lensR.BorderThickness = new Thickness(1.3);
            Canvas.SetLeft(lensR, 52.8); Canvas.SetTop(lensR, 42.8);
            _accGlasses.Children.Add(lensR);

            // Gold bridge + diagonal glossy lens reflections
            System.Windows.Shapes.Path glBridge = new System.Windows.Shapes.Path();
            glBridge.Data = FreezeGeo("M 49.2,47.2 Q 51.1,45.2 53.0,47.2");
            glBridge.Stroke = BuddyPalette.Solid("#FDE68A");
            glBridge.StrokeThickness = 1.3;
            _accGlasses.Children.Add(glBridge);

            System.Windows.Shapes.Path glShine = new System.Windows.Shapes.Path();
            glShine.Data = FreezeGeo("M 35.5,51.2 L 40.5,45.2 M 39.2,51.5 L 42.2,47.8 M 56.3,51.2 L 61.3,45.2 M 60.0,51.5 L 63.0,47.8");
            glShine.Stroke = BuddyPalette.Solid("#90FFFFFF");
            glShine.StrokeThickness = 1.1;
            glShine.StrokeStartLineCap = PenLineCap.Round;
            glShine.StrokeEndLineCap = PenLineCap.Round;
            _accGlasses.Children.Add(glShine);

            // Star glint on right temple of sunglasses
            System.Windows.Shapes.Path glStar = new System.Windows.Shapes.Path();
            glStar.Data = GeoStar4;
            glStar.Fill = BuddyPalette.Solid("#FFFBEB");
            TransformGroup gsg = new TransformGroup();
            gsg.Children.Add(new ScaleTransform(0.55, 0.55));
            gsg.Children.Add(new TranslateTransform(66.5, 40.2));
            glStar.RenderTransform = gsg;
            _accGlasses.Children.Add(glStar);
            _charCanvas.Children.Add(_accGlasses);

            // 7. Caution Quota Sweatdrop (25% < 5H <= 50%)
            _sweatGroup = new Canvas();
            _sweatGroup.Visibility = Visibility.Collapsed;
            _sweatDropPos = new TranslateTransform(75, 36);
            System.Windows.Shapes.Path drop = new System.Windows.Shapes.Path();
            drop.Data = FreezeGeo("M 4.5,0 C 4.5,0 9,5.4 9,8.4 C 9,10.9 7.0,12.8 4.5,12.8 C 2.0,12.8 0,10.9 0,8.4 C 0,5.4 4.5,0 4.5,0 Z");
            drop.Fill = BuddyPalette.Grad("#E0F2FE", "#38BDF8", 0.3, 0, 0.7, 1);
            drop.Stroke = BuddyPalette.Solid("#FFFFFF");
            drop.StrokeThickness = 0.8;
            drop.Effect = BuddyPalette.Glow(BuddyPalette.Hex("#38BDF8", Colors.DeepSkyBlue), 4.0, 0.55);
            Ellipse dropSpec = new Ellipse();
            dropSpec.Width = 2.4; dropSpec.Height = 3.8;
            dropSpec.Fill = BuddyPalette.Solid("#E6FFFFFF");
            Canvas.SetLeft(dropSpec, 2.2); Canvas.SetTop(dropSpec, 6.2);

            Canvas dropWrap = new Canvas();
            dropWrap.RenderTransform = _sweatDropPos;
            dropWrap.Children.Add(drop);
            dropWrap.Children.Add(dropSpec);
            _sweatGroup.Children.Add(dropWrap);
            _charCanvas.Children.Add(_sweatGroup);

            // 8. Critical Low-Battery Warning Badge (5H <= 25%)
            _lowBattGroup = new Canvas();
            _lowBattGroup.Visibility = Visibility.Collapsed;
            Border battShell = new Border();
            battShell.Width = 20; battShell.Height = 11.5;
            battShell.CornerRadius = new CornerRadius(3);
            battShell.Background = BuddyPalette.Solid("#DC2A1A22");
            battShell.BorderBrush = BuddyPalette.Solid("#F07B8C");
            battShell.BorderThickness = new Thickness(1.1);
            battShell.Effect = BuddyPalette.Glow(BuddyPalette.Hex("#F07B8C", Colors.Coral), 6.0, 0.8);
            Canvas.SetLeft(battShell, 80); Canvas.SetTop(battShell, 14);
            _lowBattGroup.Children.Add(battShell);

            Border battTip = new Border();
            battTip.Width = 2.4; battTip.Height = 5.0;
            battTip.CornerRadius = new CornerRadius(0, 1.5, 1.5, 0);
            battTip.Background = BuddyPalette.Solid("#F07B8C");
            Canvas.SetLeft(battTip, 100); Canvas.SetTop(battTip, 17.2);
            _lowBattGroup.Children.Add(battTip);

            _lowBattBar = new Rectangle();
            _lowBattBar.Width = 4.6; _lowBattBar.Height = 6.5;
            _lowBattBar.RadiusX = 1.2; _lowBattBar.RadiusY = 1.2;
            _lowBattBar.Fill = BuddyPalette.Solid("#FB7185");
            Canvas.SetLeft(_lowBattBar, 82.6); Canvas.SetTop(_lowBattBar, 16.5);
            _lowBattGroup.Children.Add(_lowBattBar);
            _charCanvas.Children.Add(_lowBattGroup);

            // 9. AI Working Prism Orbit (vivid dual-ring glowing spinning Gemini prism crystal)
            _workGroup = new Canvas();
            _workGroup.Visibility = Visibility.Collapsed;
            Canvas workCenter = new Canvas();
            Canvas.SetLeft(workCenter, 101); Canvas.SetTop(workCenter, 44);

            Ellipse outerRing = new Ellipse();
            outerRing.Width = 28; outerRing.Height = 28;
            outerRing.Stroke = BuddyPalette.Grad("#B07DD3FC", "#95F472B6", 0, 0, 1, 1);
            outerRing.StrokeThickness = 1.4;
            outerRing.StrokeDashArray = new DoubleCollection(new double[] { 4, 2.5 });
            outerRing.Effect = BuddyPalette.Glow(BuddyPalette.Hex("#7DD3FC", Colors.SkyBlue), 7.0, 0.85);
            Canvas.SetLeft(outerRing, -14); Canvas.SetTop(outerRing, -14);
            _workOuterRot = new RotateTransform(0, 0, 0);
            outerRing.RenderTransform = _workOuterRot;
            outerRing.RenderTransformOrigin = new Point(0.5, 0.5);
            workCenter.Children.Add(outerRing);

            Ellipse orbitRing = new Ellipse();
            orbitRing.Width = 20; orbitRing.Height = 20;
            orbitRing.Stroke = BuddyPalette.Grad("#CCFEF08A", "#B0D8B4FE", 0, 0, 1, 1);
            orbitRing.StrokeThickness = 1.25;
            orbitRing.StrokeDashArray = new DoubleCollection(new double[] { 2.5, 2.5 });
            Canvas.SetLeft(orbitRing, -10); Canvas.SetTop(orbitRing, -10);
            _workOrbitRot = new RotateTransform(0, 0, 0);
            orbitRing.RenderTransform = _workOrbitRot;
            orbitRing.RenderTransformOrigin = new Point(0.5, 0.5);
            workCenter.Children.Add(orbitRing);

            System.Windows.Shapes.Path prism = new System.Windows.Shapes.Path();
            prism.Data = GeoStar4;
            prism.Fill = BuddyPalette.Grad("#E0F2FE", "#C084FC", 0, 0, 1, 1);
            prism.Effect = BuddyPalette.Glow(BuddyPalette.Hex("#38BDF8", Colors.DeepSkyBlue), 10.0, 0.95);
            _workPrismRot = new RotateTransform(0, 6, 6);
            TransformGroup wpg = new TransformGroup();
            wpg.Children.Add(_workPrismRot);
            wpg.Children.Add(new ScaleTransform(1.25, 1.25, 6, 6));
            wpg.Children.Add(new TranslateTransform(-6, -6));
            prism.RenderTransform = wpg;
            workCenter.Children.Add(prism);

            _workGroup.Children.Add(workCenter);
            _charCanvas.Children.Add(_workGroup);

            // 10. Sleepy Crescent Moon (Beijing Time late-night mode)
            _sleepMoonGroup = new Canvas();
            _sleepMoonGroup.Visibility = Visibility.Collapsed;
            System.Windows.Shapes.Path moon = new System.Windows.Shapes.Path();
            moon.Data = GeoCrescent;
            moon.Fill = BuddyPalette.Grad("#FEF08A", "#C4B5FD", 0, 0, 1, 1);
            moon.Effect = BuddyPalette.Glow(BuddyPalette.Hex("#C4B5FD", Colors.MediumPurple), 6.0, 0.85);
            Canvas.SetLeft(moon, 90); Canvas.SetTop(moon, 5);
            _sleepMoonGroup.Children.Add(moon);
            _charCanvas.Children.Add(_sleepMoonGroup);

            SetAccessory(_accessory);
        }

        public void Tick(double dt, double elapsed, double stageW, double stageH, double spriteLeft, double spriteTop, double spriteW, double spriteH,
            double remaining5h, bool hasOfficialQuota, bool isSleepy, bool isAiWorking, bool isDragging)
        {
            // Smooth cheek blush fade
            _blushCurrent += (_blushTarget - _blushCurrent) * Math.Min(1.0, dt * 7.0);
            _blushGroup.Opacity = _blushCurrent;

            // Orbiting Gemini sparkles
            double o1 = elapsed * 1.45;
            _orbitStar1Pos.X = 79 + Math.Cos(o1) * 4.5;
            _orbitStar1Pos.Y = 7 + Math.Sin(o1 * 1.2) * 3.5;
            _orbitStar1.Opacity = isSleepy ? 0.25 : (0.45 + 0.50 * (0.5 + 0.5 * Math.Sin(elapsed * 2.8)));

            double o2 = elapsed * 1.15 + 1.8;
            _orbitStar2Pos.X = 3 + Math.Cos(o2) * 3.5;
            _orbitStar2Pos.Y = 18 + Math.Sin(o2 * 1.1) * 4.0;
            _orbitStar2.Opacity = isSleepy ? 0.22 : (0.35 + 0.55 * (0.5 + 0.5 * Math.Cos(elapsed * 2.3)));

            // Halo orbiting starlight gem
            if (_accHalo.Visibility == Visibility.Visible)
            {
                double ha = elapsed * 1.9;
                _haloOrbPos.X = 46 + Math.Cos(ha) * 23.0 - 4.0;
                _haloOrbPos.Y = -2 + Math.Sin(ha) * 6.0 - 4.0;
            }

            // Quota-reactive overlays (suppressed while sleeping so sleepy vibe stays cozy)
            bool showLow = hasOfficialQuota && remaining5h <= 25.0 && !isSleepy;
            bool showCaution = hasOfficialQuota && remaining5h > 25.0 && remaining5h <= 50.0 && !isSleepy;

            _lowBattGroup.Visibility = showLow ? Visibility.Visible : Visibility.Collapsed;
            if (showLow)
            {
                _lowBattBar.Opacity = 0.25 + 0.75 * (0.5 + 0.5 * Math.Sin(elapsed * 6.5));
            }

            _sweatGroup.Visibility = showCaution ? Visibility.Visible : Visibility.Collapsed;
            if (showCaution)
            {
                _sweatPhase = (_sweatPhase + dt * 0.48) % 1.0;
                _sweatDropPos.X = 75.0;
                _sweatDropPos.Y = 34.0 + _sweatPhase * 11.0;
                double op = _sweatPhase < 0.2 ? (_sweatPhase / 0.2) : (_sweatPhase > 0.75 ? ((1.0 - _sweatPhase) / 0.25) : 1.0);
                _sweatGroup.Opacity = op * 0.92;
            }

            // AI working vivid dual-ring prism orbit + continuous energetic thinking sparkles
            _workGroup.Visibility = (isAiWorking && !isSleepy) ? Visibility.Visible : Visibility.Collapsed;
            if (isAiWorking && !isSleepy)
            {
                _workOuterRot.Angle = (elapsed * 78.0) % 360.0;
                _workOrbitRot.Angle = (-elapsed * 135.0) % 360.0;
                _workPrismRot.Angle = (elapsed * 65.0) % 360.0;
                _workGroup.Opacity = 0.85 + 0.15 * Math.Sin(elapsed * 6.5);

                _workSparkAccum += dt;
                if (_workSparkAccum >= 0.42)
                {
                    _workSparkAccum = 0.0;
                    EmitWorkingPulseSpark(spriteLeft + spriteW * 0.92, spriteTop + spriteH * 0.34);
                }
            }
            else
            {
                _workSparkAccum = 0.2;
            }

            // Sleepy crescent + Zzz emitter
            _sleepMoonGroup.Visibility = isSleepy ? Visibility.Visible : Visibility.Collapsed;
            if (isSleepy)
            {
                _sleepMoonGroup.Opacity = 0.65 + 0.30 * Math.Sin(elapsed * 1.6);
                _zzzAccum += dt;
                if (_zzzAccum >= 1.35)
                {
                    _zzzAccum = 0.0;
                    EmitSleepZzz(spriteLeft + spriteW * 0.78, spriteTop + spriteH * 0.16);
                }
            }
            else
            {
                _zzzAccum = 0.6;
            }

            // Ambient particle emission (lightweight, refined density)
            if (_particleMode != "off" && !isDragging)
            {
                if (_needImmediateSeed)
                {
                    _needImmediateSeed = false;
                    for (int s = 0; s < 4; s++)
                    {
                        EmitAmbientParticle(spriteLeft, spriteTop, spriteW, spriteH);
                        FxParticle last = _particles[_particles.Count - 1];
                        last.Age = 0.18 + s * 0.14;
                        last.Y += last.Vy * last.Age * 0.5;
                    }
                }
                double interval = _particleMode == "snow" ? 0.42 : (_particleMode == "sakura" ? 0.58 : 0.46);
                _ambientAccum += dt;
                if (_ambientAccum >= interval && CountAmbientParticles() < 12)
                {
                    _ambientAccum = 0.0;
                    EmitAmbientParticle(spriteLeft, spriteTop, spriteW, spriteH);
                }
            }

            // Update live particles
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                FxParticle p = _particles[i];
                p.Age += dt;
                if (p.Age >= p.MaxAge)
                {
                    _particleCanvas.Children.Remove(p.Visual);
                    _particles.RemoveAt(i);
                    continue;
                }

                p.Vy += p.Gravity * dt;
                if (p.Drag > 0.0)
                {
                    double damp = Math.Max(0.0, 1.0 - p.Drag * dt);
                    p.Vx *= damp;
                    p.Vy *= damp;
                }
                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;
                p.Angle += p.Spin * dt;

                double sway = p.SwayAmp > 0.0 ? Math.Sin(p.Age * p.SwayFreq + p.SwayPhase) * p.SwayAmp : 0.0;
                p.Pos.X = p.X + sway;
                p.Pos.Y = p.Y;
                p.Rot.Angle = p.Angle;

                double t = p.Age / p.MaxAge;
                double fadeIn = t < 0.16 ? (t / 0.16) : 1.0;
                double fadeOut = t > 0.68 ? ((1.0 - t) / 0.32) : 1.0;
                p.Visual.Opacity = Math.Max(0.0, Math.Min(1.0, fadeIn * fadeOut * p.MaxOpacity));

                if (p.Kind == ParticleKind.Zzz)
                {
                    double zs = p.BaseScale * (0.65 + 0.55 * t);
                    p.Scale.ScaleX = zs;
                    p.Scale.ScaleY = zs;
                }
                else if (p.Kind == ParticleKind.Heart || p.Kind == ParticleKind.BurstStar)
                {
                    double bs = p.BaseScale * (t < 0.18 ? (0.4 + 0.6 * (t / 0.18)) : (1.0 - 0.25 * t));
                    p.Scale.ScaleX = bs;
                    p.Scale.ScaleY = bs;
                }
            }
        }

        private int CountAmbientParticles()
        {
            int c = 0;
            for (int i = 0; i < _particles.Count; i++)
            {
                ParticleKind k = _particles[i].Kind;
                if (k == ParticleKind.Snow || k == ParticleKind.Stardust || k == ParticleKind.Sakura) c++;
            }
            return c;
        }

        private void AddParticle(FxParticle p)
        {
            if (_particles.Count >= 48)
            {
                FxParticle oldest = _particles[0];
                _particleCanvas.Children.Remove(oldest.Visual);
                _particles.RemoveAt(0);
            }
            p.Pos = new TranslateTransform(p.X, p.Y);
            p.Rot = new RotateTransform(p.Angle);
            p.Scale = new ScaleTransform(p.BaseScale, p.BaseScale);
            TransformGroup tg = new TransformGroup();
            tg.Children.Add(p.Scale);
            tg.Children.Add(p.Rot);
            tg.Children.Add(p.Pos);
            p.Visual.RenderTransform = tg;
            p.Visual.Opacity = 0.0;
            p.Visual.IsHitTestVisible = false;
            _particleCanvas.Children.Add(p.Visual);
            _particles.Add(p);
        }

        private void EmitAmbientParticle(double spriteLeft, double spriteTop, double spriteW, double spriteH)
        {
            double x = spriteLeft - 18.0 + _rng.NextDouble() * (spriteW + 36.0);
            if (_particleMode == "snow")
            {
                bool crystal = _rng.NextDouble() < 0.45;
                UIElement vis;
                if (crystal)
                {
                    System.Windows.Shapes.Path sp = new System.Windows.Shapes.Path();
                    sp.Data = GeoSnow;
                    sp.Stroke = BuddyPalette.Solid("#E6F2FF");
                    sp.StrokeThickness = 1.05;
                    sp.StrokeStartLineCap = PenLineCap.Round;
                    sp.StrokeEndLineCap = PenLineCap.Round;
                    vis = sp;
                }
                else
                {
                    Ellipse dot = new Ellipse();
                    dot.Width = 3.8; dot.Height = 3.8;
                    dot.Fill = BuddyPalette.Solid("#F5FAFF");
                    vis = dot;
                }

                FxParticle p = new FxParticle();
                p.Visual = vis;
                p.Kind = ParticleKind.Snow;
                p.X = x;
                p.Y = spriteTop - 22.0 + _rng.NextDouble() * 14.0;
                p.Vx = -4.0 + _rng.NextDouble() * 8.0;
                p.Vy = 16.0 + _rng.NextDouble() * 12.0;
                p.SwayAmp = 5.0 + _rng.NextDouble() * 5.0;
                p.SwayFreq = 2.0 + _rng.NextDouble() * 1.4;
                p.SwayPhase = _rng.NextDouble() * 6.28;
                p.Spin = crystal ? (-40.0 + _rng.NextDouble() * 80.0) : 0.0;
                p.BaseScale = crystal ? (0.55 + _rng.NextDouble() * 0.40) : (0.65 + _rng.NextDouble() * 0.50);
                p.MaxAge = 2.8 + _rng.NextDouble() * 1.4;
                p.MaxOpacity = 0.72;
                AddParticle(p);
            }
            else if (_particleMode == "sakura")
            {
                System.Windows.Shapes.Path petal = new System.Windows.Shapes.Path();
                petal.Data = GeoPetal;
                petal.Fill = BuddyPalette.Grad("#FCE7F3", "#F472B6", 0, 0, 1, 1);
                FxParticle p = new FxParticle();
                p.Visual = petal;
                p.Kind = ParticleKind.Sakura;
                p.X = spriteLeft - 14.0 + _rng.NextDouble() * (spriteW + 32.0);
                p.Y = spriteTop - 20.0 + _rng.NextDouble() * 12.0;
                p.Vx = -10.0 - _rng.NextDouble() * 10.0;
                p.Vy = 18.0 + _rng.NextDouble() * 10.0;
                p.SwayAmp = 6.5 + _rng.NextDouble() * 5.0;
                p.SwayFreq = 2.4 + _rng.NextDouble() * 1.5;
                p.SwayPhase = _rng.NextDouble() * 6.28;
                p.Angle = _rng.NextDouble() * 360.0;
                p.Spin = -75.0 + _rng.NextDouble() * 150.0;
                p.BaseScale = 0.60 + _rng.NextDouble() * 0.35;
                p.MaxAge = 3.0 + _rng.NextDouble() * 1.2;
                p.MaxOpacity = 0.85;
                AddParticle(p);
            }
            else // stardust
            {
                string[] c1 = { "#7DD3FC", "#F09BB0", "#F2C68A", "#D8B4FE" };
                int idx = _rng.Next(c1.Length);
                System.Windows.Shapes.Path star = new System.Windows.Shapes.Path();
                star.Data = GeoStar4;
                star.Fill = BuddyPalette.Solid(c1[idx]);
                FxParticle p = new FxParticle();
                p.Visual = star;
                p.Kind = ParticleKind.Stardust;
                p.X = x;
                p.Y = spriteTop + spriteH * (0.55 + _rng.NextDouble() * 0.45);
                p.Vx = -5.0 + _rng.NextDouble() * 10.0;
                p.Vy = -18.0 - _rng.NextDouble() * 12.0;
                p.SwayAmp = 4.0 + _rng.NextDouble() * 4.0;
                p.SwayFreq = 2.5 + _rng.NextDouble() * 1.4;
                p.SwayPhase = _rng.NextDouble() * 6.28;
                p.Spin = -50.0 + _rng.NextDouble() * 100.0;
                p.BaseScale = 0.42 + _rng.NextDouble() * 0.38;
                p.MaxAge = 2.2 + _rng.NextDouble() * 1.1;
                p.MaxOpacity = 0.82;
                AddParticle(p);
            }
        }

        public void EmitClickSparkles(double cx, double cy)
        {
            string[] cols = { "#7DD3FC", "#F09BB0", "#FDE68A", "#D8B4FE" };
            for (int i = 0; i < 7; i++)
            {
                double ang = (Math.PI * 2.0 * i / 7.0) + (_rng.NextDouble() - 0.5) * 0.45;
                double spd = 34.0 + _rng.NextDouble() * 28.0;
                bool isHeart = (i % 3 == 0);
                System.Windows.Shapes.Path sh = new System.Windows.Shapes.Path();
                sh.Data = isHeart ? GeoHeart : GeoStar4;
                sh.Fill = BuddyPalette.Solid(isHeart ? "#F472B6" : cols[i % cols.Length]);

                FxParticle p = new FxParticle();
                p.Visual = sh;
                p.Kind = isHeart ? ParticleKind.Heart : ParticleKind.BurstStar;
                p.X = cx;
                p.Y = cy;
                p.Vx = Math.Cos(ang) * spd;
                p.Vy = Math.Sin(ang) * spd - 16.0;
                p.Gravity = 58.0;
                p.Drag = 2.1;
                p.Spin = isHeart ? (-25.0 + _rng.NextDouble() * 50.0) : (-120.0 + _rng.NextDouble() * 240.0);
                p.BaseScale = 0.55 + _rng.NextDouble() * 0.35;
                p.MaxAge = 0.72 + _rng.NextDouble() * 0.30;
                p.MaxOpacity = 0.95;
                AddParticle(p);
            }
        }

        public void EmitHeadpatLoveBurst(double cx, double cy)
        {
            string[] heartCols = { "#F472B6", "#FB7185", "#F9A8D4", "#F09BB0" };
            string[] starCols = { "#7DD3FC", "#FDE68A", "#D8B4FE" };
            for (int i = 0; i < 14; i++)
            {
                bool isHeart = (i % 2 == 0);
                double ang = -Math.PI * 0.12 - _rng.NextDouble() * (Math.PI * 0.76);
                double spd = 38.0 + _rng.NextDouble() * 44.0;
                System.Windows.Shapes.Path sh = new System.Windows.Shapes.Path();
                sh.Data = isHeart ? GeoHeart : GeoStar4;
                sh.Fill = BuddyPalette.Solid(isHeart ? heartCols[i % heartCols.Length] : starCols[i % starCols.Length]);

                FxParticle p = new FxParticle();
                p.Visual = sh;
                p.Kind = isHeart ? ParticleKind.Heart : ParticleKind.BurstStar;
                p.X = cx + (_rng.NextDouble() - 0.5) * 18.0;
                p.Y = cy;
                p.Vx = Math.Cos(ang) * spd;
                p.Vy = Math.Sin(ang) * spd - 12.0;
                p.Gravity = isHeart ? 26.0 : 50.0;
                p.Drag = 1.6;
                p.SwayAmp = isHeart ? 3.5 : 0.0;
                p.SwayFreq = 4.2;
                p.SwayPhase = _rng.NextDouble() * 6.28;
                p.Spin = isHeart ? (-18.0 + _rng.NextDouble() * 36.0) : (-160.0 + _rng.NextDouble() * 320.0);
                p.BaseScale = isHeart ? (0.65 + _rng.NextDouble() * 0.42) : (0.55 + _rng.NextDouble() * 0.38);
                p.MaxAge = 1.05 + _rng.NextDouble() * 0.45;
                p.MaxOpacity = 0.98;
                AddParticle(p);
            }
        }

        public void EmitQuotaResetFirework(double cx, double cy)
        {
            string[] cols = { "#FDE68A", "#7DD3FC", "#F472B6", "#D8B4FE", "#9AD1B4" };
            for (int i = 0; i < 22; i++)
            {
                double ang = (Math.PI * 2.0 * i / 22.0) + (_rng.NextDouble() - 0.5) * 0.25;
                double spd = 46.0 + _rng.NextDouble() * 52.0;
                System.Windows.Shapes.Path st = new System.Windows.Shapes.Path();
                st.Data = GeoStar4;
                st.Fill = BuddyPalette.Solid(cols[i % cols.Length]);

                FxParticle p = new FxParticle();
                p.Visual = st;
                p.Kind = ParticleKind.BurstStar;
                p.X = cx;
                p.Y = cy;
                p.Vx = Math.Cos(ang) * spd;
                p.Vy = Math.Sin(ang) * spd - 22.0;
                p.Gravity = 62.0;
                p.Drag = 1.9;
                p.Spin = -180.0 + _rng.NextDouble() * 360.0;
                p.BaseScale = 0.50 + _rng.NextDouble() * 0.50;
                p.MaxAge = 1.0 + _rng.NextDouble() * 0.55;
                p.MaxOpacity = 1.0;
                AddParticle(p);
            }
        }

        public void EmitWorkingPulseSpark(double cx, double cy)
        {
            if (_particles.Count > 40) return;
            string[] cols = { "#38BDF8", "#FDE68A", "#D8B4FE", "#F472B6" };
            System.Windows.Shapes.Path st = new System.Windows.Shapes.Path();
            st.Data = GeoStar4;
            st.Fill = BuddyPalette.Solid(cols[_rng.Next(cols.Length)]);

            FxParticle p = new FxParticle();
            p.Visual = st;
            p.Kind = ParticleKind.SparkMote;
            p.X = cx + (_rng.NextDouble() - 0.5) * 14.0;
            p.Y = cy + (_rng.NextDouble() - 0.5) * 12.0;
            p.Vx = 6.0 + (_rng.NextDouble() - 0.3) * 18.0;
            p.Vy = -24.0 - _rng.NextDouble() * 18.0;
            p.Drag = 1.1;
            p.Spin = -140.0 + _rng.NextDouble() * 280.0;
            p.BaseScale = 0.48 + _rng.NextDouble() * 0.34;
            p.MaxAge = 0.90 + _rng.NextDouble() * 0.35;
            p.MaxOpacity = 0.95;
            AddParticle(p);
        }

        public void EmitWorkDoneSpark(double cx, double cy)
        {
            string[] cols = { "#7DD3FC", "#FDE68A", "#9AD1B4", "#D8B4FE", "#F472B6" };
            for (int i = 0; i < 14; i++)
            {
                bool isHeart = (i % 4 == 0);
                double ang = -Math.PI * 0.08 - _rng.NextDouble() * (Math.PI * 0.84);
                double spd = 38.0 + _rng.NextDouble() * 44.0;
                System.Windows.Shapes.Path st = new System.Windows.Shapes.Path();
                st.Data = isHeart ? GeoHeart : GeoStar4;
                st.Fill = BuddyPalette.Solid(isHeart ? "#F472B6" : cols[i % cols.Length]);

                FxParticle p = new FxParticle();
                p.Visual = st;
                p.Kind = isHeart ? ParticleKind.Heart : ParticleKind.BurstStar;
                p.X = cx + (_rng.NextDouble() - 0.5) * 16.0;
                p.Y = cy;
                p.Vx = Math.Cos(ang) * spd;
                p.Vy = Math.Sin(ang) * spd - 16.0;
                p.Gravity = isHeart ? 28.0 : 48.0;
                p.Drag = 1.65;
                p.Spin = isHeart ? (-22.0 + _rng.NextDouble() * 44.0) : (-150.0 + _rng.NextDouble() * 300.0);
                p.BaseScale = isHeart ? (0.62 + _rng.NextDouble() * 0.36) : (0.56 + _rng.NextDouble() * 0.38);
                p.MaxAge = 1.05 + _rng.NextDouble() * 0.38;
                p.MaxOpacity = 0.98;
                AddParticle(p);
            }
        }

        public void EmitDragTrail(double cx, double cy)
        {
            if (_particles.Count > 36) return;
            System.Windows.Shapes.Path st = new System.Windows.Shapes.Path();
            st.Data = GeoStar4;
            st.Fill = BuddyPalette.Solid(_rng.NextDouble() < 0.5 ? "#D8B4FE" : "#F9A8D4");
            FxParticle p = new FxParticle();
            p.Visual = st;
            p.Kind = ParticleKind.SparkMote;
            p.X = cx + (_rng.NextDouble() - 0.5) * 16.0;
            p.Y = cy + (_rng.NextDouble() - 0.5) * 16.0;
            p.Vx = (_rng.NextDouble() - 0.5) * 14.0;
            p.Vy = -8.0 - _rng.NextDouble() * 10.0;
            p.Drag = 1.5;
            p.Spin = 90.0;
            p.BaseScale = 0.40 + _rng.NextDouble() * 0.25;
            p.MaxAge = 0.55;
            p.MaxOpacity = 0.82;
            AddParticle(p);
        }

        private void EmitSleepZzz(double x, double y)
        {
            TextBlock tb = new TextBlock();
            tb.Text = _rng.NextDouble() < 0.55 ? "Z" : "z";
            tb.FontFamily = new FontFamily("Segoe UI Semibold");
            tb.FontSize = 11.5;
            tb.FontStyle = FontStyles.Italic;
            tb.Foreground = BuddyPalette.Grad("#E9D5FF", "#FEF08A", 0, 0, 1, 1);
            tb.Effect = BuddyPalette.Glow(BuddyPalette.Hex("#A78BFA", Colors.MediumPurple), 5.0, 0.85);

            FxParticle p = new FxParticle();
            p.Visual = tb;
            p.Kind = ParticleKind.Zzz;
            p.X = x;
            p.Y = y;
            p.Vx = 8.0 + _rng.NextDouble() * 4.0;
            p.Vy = -16.0 - _rng.NextDouble() * 5.0;
            p.SwayAmp = 4.0;
            p.SwayFreq = 3.0;
            p.SwayPhase = _rng.NextDouble() * 6.28;
            p.Angle = -8.0 + _rng.NextDouble() * 16.0;
            p.BaseScale = 0.95;
            p.MaxAge = 2.4;
            p.MaxOpacity = 0.92;
            AddParticle(p);
        }
    }
}
