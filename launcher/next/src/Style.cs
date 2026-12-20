// Colours, text, buttons, switches and sliders of the new window, all drawn in code (no XAML), so the launcher stays one file.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Path = System.Windows.Shapes.Path;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace DbhLauncher
{
    static class Ui
    {
        public static int Surface, AccentIndex;       // 0 Midnight, 1 Charcoal, 2 Black, 3 Light
        public static bool Light { get { return Surface == 3; } }
        public static Brush Ink, Dim, Led, Play, PlayInk, Bad, Warn, Line, Raise, Field, Hl, Hover, Side, SidePanel, Back, SwitchOff, Knob, KnobOn, Card, CardHover;
        public static Color Bg, SideC, InkC, LedC;
        public static readonly string[] AccentNames = { "LED blue", "Teal", "Green", "Amber", "Orange", "Red", "Pink", "Violet" };
        public static readonly string[] AccentDark = { "#4cbcff", "#2cc4b4", "#3ecf72", "#f5b13b", "#fb8a3c", "#f4635f", "#f06bab", "#a48bfa" };
        static readonly string[] AccentLight = { "#0a74c2", "#0b7468", "#157a3a", "#8a5a00", "#b04a08", "#c22f2b", "#b8327a", "#6a45d6" };
        public static readonly FontFamily Font = new FontFamily("Bahnschrift, Segoe UI");

        public static Color C(string hex) { return (Color)ColorConverter.ConvertFromString(hex); }
        public static Brush B(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
        public static Brush B(string hex) { return B(C(hex)); }
        static Color A(Color c, double a) { return Color.FromArgb((byte)Math.Round(a * 255), c.R, c.G, c.B); }
        static Color Mix(Color a, Color b, double t)
        {
            return Color.FromRgb((byte)Math.Round(a.R * t + b.R * (1 - t)), (byte)Math.Round(a.G * t + b.G * (1 - t)), (byte)Math.Round(a.B * t + b.B * (1 - t)));
        }

        public static void Set(int surface, int accent)
        {
            Surface = surface < 0 || surface > 3 ? 1 : surface;
            AccentIndex = accent < 0 || accent >= AccentDark.Length ? 0 : accent;
            bool l = Light;
            Bg = C(new[] { "#141924", "#16191c", "#070809", "#f5f6f6" }[Surface]);
            SideC = C(new[] { "#0e121b", "#101214", "#000000", "#e6e9ea" }[Surface]);
            InkC = C(l ? "#15191c" : "#eef1f2");
            LedC = C((l ? AccentLight : AccentDark)[AccentIndex]);
            Ink = B(InkC); Led = B(LedC); Dim = B(l ? "#515b61" : Surface == 0 ? "#a3adc2" : "#a5aeb3");
            Play = B(InkC); PlayInk = B(l ? "#ffffff" : "#101214"); Bad = B(l ? "#c22f22" : "#ff6a5c"); Warn = B(l ? "#8f5f00" : "#ffc53d");
            Field = B(A(InkC, l ? .10 : .07)); Line = B(A(InkC, l ? .18 : .13)); Raise = l ? B("#ffffff") : B(A(InkC, .17));
            Hl = B(A(InkC, .04)); Hover = B(A(InkC, .09)); Side = B(SideC); SidePanel = B(A(SideC, .72));
            Card = l ? B(A(Colors.White, .45)) : Hl; CardHover = l ? B(A(Colors.White, .75)) : Hover;
            SwitchOff = l ? B("#78838a") : Raise; Knob = l ? B("#ffffff") : Dim; KnobOn = l ? B("#ffffff") : B(Bg);
            // From the plain background at the top left to the accent at the bottom right (145 degrees, as in the mockup).
            double wash = l ? .17 : .20, r = 145 * Math.PI / 180, dx = Math.Sin(r), dy = -Math.Cos(r);
            var g = new LinearGradientBrush { StartPoint = new Point(.5 - dx * .7, .5 - dy * .6), EndPoint = new Point(.5 + dx * .7, .5 + dy * .6) };
            g.GradientStops.Add(new GradientStop(Bg, .12)); g.GradientStops.Add(new GradientStop(Mix(LedC, Bg, wash * .35), .52)); g.GradientStops.Add(new GradientStop(Mix(LedC, Bg, wash), 1));
            g.Freeze(); Back = g;
        }

        // ---- text and boxes
        public static TextBlock T(string text, double size, Brush color, int weight)
        {
            return new TextBlock { Text = text, FontSize = size, Foreground = color ?? Ink, FontWeight = FontWeight.FromOpenTypeWeight(weight), TextWrapping = TextWrapping.NoWrap };
        }
        public static TextBlock T(string text, double size, Brush color) { return T(text, size, color, 400); }
        public static TextBlock Wrap(string text, double size, Brush color)
        {
            TextBlock t = T(text, size, color); t.TextWrapping = TextWrapping.Wrap; t.LineHeight = size * 1.42; t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; return t;
        }
        public static TextBlock H1(string text) { return T(text, 30, Ink, 300); }
        public static E M<E>(E e, double l, double t, double r, double b) where E : FrameworkElement { e.Margin = new Thickness(l, t, r, b); return e; }
        public static E Mid<E>(E e) where E : FrameworkElement { e.VerticalAlignment = VerticalAlignment.Center; return e; }
        public static StackPanel Stack(bool across, params UIElement[] c)
        {
            var s = new StackPanel { Orientation = across ? Orientation.Horizontal : Orientation.Vertical };
            foreach (UIElement e in c) s.Children.Add(e);
            return s;
        }
        // Left part takes what is left, the right part its own width.
        public static Grid Sides(FrameworkElement left, FrameworkElement right)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(Mid(left));
            if (right != null) { Grid.SetColumn(right, 1); g.Children.Add(Mid(right)); }
            return g;
        }
        public static Border Box(UIElement child, Brush back, double round, Thickness pad)
        {
            return new Border { Child = child, Background = back, CornerRadius = new CornerRadius(round), Padding = pad };
        }
        public static ScrollViewer Scroll(UIElement child)
        {
            var s = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = child, Focusable = false };
            s.Resources[typeof(ScrollBar)] = ThinBar();
            return s;
        }

        // ---- drawings: the same path strings as the mockup
        static readonly Dictionary<string, Geometry> paths = new Dictionary<string, Geometry>();
        public static Geometry G(string d)
        {
            Geometry g;
            if (!paths.TryGetValue(d, out g)) { g = Geometry.Parse(d); g.Freeze(); paths[d] = g; }
            return g;
        }
        public static Path P(string d, Brush fill, Brush stroke, double w)
        {
            return new Path { Data = G(d), Fill = fill, Stroke = stroke, StrokeThickness = w, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };
        }
        public static Viewbox Art(double w, double h, double boxW, double boxH, params UIElement[] shapes)
        {
            var c = new Canvas { Width = boxW, Height = boxH };
            foreach (UIElement s in shapes) c.Children.Add(s);
            return new Viewbox { Width = w, Height = h, Child = c, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center };
        }

        // ---- the launcher's icon: a ring of light in the accent colour with a sparkle; thicker for small sizes
        static string Star(double R, double r, double x, double y)
        {
            string d = "";
            for (int k = 0; k < 8; k++)
            {
                double a = k * Math.PI / 4, q = k % 2 == 1 ? r : R;
                d += (k == 0 ? "M" : "L") + (x + q * Math.Sin(a)).ToString("F2", CultureInfo.InvariantCulture) + " " + (y - q * Math.Cos(a)).ToString("F2", CultureInfo.InvariantCulture);
            }
            return d + "Z";
        }
        public static void DrawMark(DrawingContext dc, double size, bool small)
        {
            Color c = C(AccentDark[AccentIndex]), dark = Color.FromRgb((byte)(c.R * .45 + 9 * .55), (byte)(c.G * .45 + 14 * .55), (byte)(c.B * .45 + 18 * .55));
            double w = small ? 11 : 8.5;
            dc.PushTransform(new ScaleTransform(size / 64, size / 64));
            Brush tile = B("#2b3339");
            dc.DrawRoundedRectangle(tile, null, new Rect(0, 0, 64, 64), 14, 14);
            dc.DrawEllipse(null, new Pen(B(dark), w), new Point(32, 32), 17, 17);
            dc.DrawGeometry(null, new Pen(B(c), w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, G("M32 15A17 17 0 1 1 15 32"));
            Geometry s = G(small ? Star(13, 4.4, 50, 14) : Star(11, 3.2, 49.5, 14.5));
            dc.DrawGeometry(tile, new Pen(tile, small ? 6 : 5.5) { LineJoin = PenLineJoin.Round }, s);
            dc.DrawGeometry(Brushes.White, null, s);
            dc.Pop();
        }
        public static BitmapSource MarkBitmap(int size)
        {
            var v = new DrawingVisual();
            using (DrawingContext dc = v.RenderOpen()) DrawMark(dc, size, size < 32);
            var b = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            b.Render(v); b.Freeze();
            return b;
        }

        // ---- pictures (mod\launcher-data.zip)
        static readonly Dictionary<string, BitmapImage> pics = new Dictionary<string, BitmapImage>();
        public static BitmapImage Pic(string name)
        {
            BitmapImage b;
            if (pics.TryGetValue(name, out b)) return b;
            b = new BitmapImage();
            byte[] jpg = Pack.Bytes("pic/" + name + ".jpg");
            if (jpg == null) return null;
            using (Stream s = new MemoryStream(jpg))
            {
                b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = s; b.EndInit();
            }
            b.Freeze(); pics[name] = b;
            return b;
        }
        // A picture that fills its box; x and y (0 to 1) say which part stays in view.
        public static Brush Fill(string name, double x, double y)
        {
            return new ImageBrush(Pic(name)) { Stretch = Stretch.UniformToFill, AlignmentX = AlignmentX.Center, AlignmentY = AlignmentY.Center };
        }

        // ---- plain templates
        public static ControlTemplate Plain(Type t)
        {
            var b = new FrameworkElementFactory(typeof(Border));
            b.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            b.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            b.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
            b.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            b.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Btn.RoundProperty));
            b.SetValue(FrameworkElement.SnapsToDevicePixelsProperty, true);
            var p = new FrameworkElementFactory(typeof(ContentPresenter));
            p.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
            p.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
            b.AppendChild(p);
            return new ControlTemplate(t) { VisualTree = b };
        }
        public static Style FocusRing()
        {
            var r = new FrameworkElementFactory(typeof(Rectangle));
            r.SetValue(Shape.StrokeProperty, Led); r.SetValue(Shape.StrokeThicknessProperty, 2.0); r.SetValue(Rectangle.RadiusXProperty, 5.0); r.SetValue(Rectangle.RadiusYProperty, 5.0);
            r.SetValue(FrameworkElement.MarginProperty, new Thickness(-3));
            var s = new Style(); s.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate { VisualTree = r }));
            return s;
        }
        static Style ThinBar()
        {
            const string x = @"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'>
<Setter Property='Width' Value='10'/><Setter Property='MinWidth' Value='10'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Grid Background='Transparent'>
<Track x:Name='PART_Track' IsDirectionReversed='True'><Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False'/></Track.DecreaseRepeatButton>
<Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False'/></Track.IncreaseRepeatButton>
<Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='BAR' CornerRadius='3' Margin='2,1,2,1'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid></ControlTemplate></Setter.Value></Setter></Style>";
            Color c = Color.FromArgb(70, InkC.R, InkC.G, InkC.B);
            return (Style)System.Windows.Markup.XamlReader.Parse(x.Replace("BAR", c.ToString(CultureInfo.InvariantCulture)));
        }
        public static TextBox Input(double size)
        {
            var t = new TextBox { FontSize = size, Background = Field, Foreground = Ink, CaretBrush = Ink, BorderThickness = new Thickness(0), Padding = new Thickness(10, 0, 10, 0), VerticalContentAlignment = VerticalAlignment.Center, SelectionBrush = Led };
            var b = new FrameworkElementFactory(typeof(Border));
            b.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty)); b.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            b.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            var s = new FrameworkElementFactory(typeof(ScrollViewer)); s.Name = "PART_ContentHost"; s.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            b.AppendChild(s); t.Template = new ControlTemplate(typeof(TextBox)) { VisualTree = b };
            return t;
        }
    }

    // A flat button. Chosen = the one in use of a group.
    class Btn : Button
    {
        public static readonly DependencyProperty RoundProperty = DependencyProperty.Register("Round", typeof(CornerRadius), typeof(Btn), new PropertyMetadata(new CornerRadius(4)));
        public CornerRadius Round { get { return (CornerRadius)GetValue(RoundProperty); } set { SetValue(RoundProperty, value); } }
        public Brush Rest = Brushes.Transparent, Over, RestInk = Ui.Ink, OverInk;
        bool chosen;

        public Btn(object content, Action go)
        {
            Template = Ui.Plain(typeof(Btn)); FocusVisualStyle = Ui.FocusRing(); Cursor = Cursors.Hand; BorderThickness = new Thickness(0);
            HorizontalContentAlignment = HorizontalAlignment.Left; VerticalContentAlignment = VerticalAlignment.Center;
            string s = content as string;
            Content = s != null ? Ui.T(s, 15, null) : content;
            if (s != null) { ((TextBlock)Content).ClearValue(TextBlock.ForegroundProperty); AutomationProperties.SetName(this, s); }
            if (go != null) Click += delegate { go(); };
        }
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate(); Look();
        }
        public bool Chosen { get { return chosen; } set { chosen = value; AutomationProperties.SetItemStatus(this, value ? "Selected" : ""); Look(); } }
        protected override void OnMouseEnter(MouseEventArgs e) { base.OnMouseEnter(e); Look(); }
        protected override void OnMouseLeave(MouseEventArgs e) { base.OnMouseLeave(e); Look(); }
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e) { base.OnPropertyChanged(e); if (e.Property == IsEnabledProperty) { Opacity = IsEnabled ? 1 : .45; Look(); } }
        public void Look()
        {
            bool o = IsMouseOver && IsEnabled;
            Background = chosen ? Ui.Raise : o && Over != null ? Over : Rest;
            Foreground = chosen ? Ui.Ink : o && OverInk != null ? OverInk : RestInk;
        }

        // ---- the kinds in use
        public static Btn Seg(object content, Action go) { return new Btn(content, go) { Height = 32, Padding = new Thickness(14, 0, 14, 0), RestInk = Ui.Dim, OverInk = Ui.Ink, HorizontalContentAlignment = HorizontalAlignment.Center }; }
        public static Btn Box(string text, Action go) { return new Btn(text, go) { Height = 38, Padding = new Thickness(16, 0, 16, 0), Rest = Ui.Field, Over = Ui.Hover, HorizontalContentAlignment = HorizontalAlignment.Center }; }
        public static Btn Main(string text, Action go)
        {
            var b = new Btn(text, go) { Height = 44, Padding = new Thickness(18, 0, 18, 0), Rest = Ui.Play, Over = Ui.Play, RestInk = Ui.PlayInk, OverInk = Ui.PlayInk, HorizontalContentAlignment = HorizontalAlignment.Center };
            ((TextBlock)b.Content).FontWeight = FontWeight.FromOpenTypeWeight(600);
            return b;
        }
    }

    // On/off switch.
    class Switch : ButtonBase
    {
        bool on;
        public Switch(string name, Action go)
        {
            Width = 42; Height = 24; Cursor = Cursors.Hand; FocusVisualStyle = Ui.FocusRing();
            AutomationProperties.SetName(this, name);
            if (go != null) Click += delegate { go(); };
        }
        public bool On { get { return on; } set { on = value; AutomationProperties.SetItemStatus(this, on ? "On" : "Off"); InvalidateVisual(); } }
        protected override void OnRender(DrawingContext dc)
        {
            dc.DrawRoundedRectangle(on ? Ui.Led : Ui.SwitchOff, null, new Rect(0, 0, 42, 24), 12, 12);
            dc.DrawEllipse(on ? Ui.KnobOn : Ui.Knob, null, new Point(on ? 30 : 12, 12), 8, 8);
        }
        protected override AutomationPeer OnCreateAutomationPeer() { return new SwitchPeer(this); }
        class SwitchPeer : ButtonBaseAutomationPeer, System.Windows.Automation.Provider.IToggleProvider
        {
            readonly Switch s;
            public SwitchPeer(Switch o) : base(o) { s = o; }
            protected override AutomationControlType GetAutomationControlTypeCore() { return AutomationControlType.CheckBox; }
            protected override string GetClassNameCore() { return "Switch"; }
            public override object GetPattern(PatternInterface p) { return p == PatternInterface.Toggle ? this : base.GetPattern(p); }
            public ToggleState ToggleState { get { return s.On ? ToggleState.On : ToggleState.Off; } }
            public void Toggle() { s.OnClick(); }
        }
    }

    // Slider: drag, click, arrow keys, Home and End. No mouse wheel, so scrolling the page never changes a setting.
    class Bar : RangeBase
    {
        public double Step = 1;
        public Action<double> Moved;     // every step
        public Action DragStart, DragEnd;
        public Bar(string name, double min, double max, double step)
        {
            Minimum = min; Maximum = max; Step = step; Width = 190; Height = 24; Focusable = true; Cursor = Cursors.Hand; FocusVisualStyle = Ui.FocusRing();
            AutomationProperties.SetName(this, name);
        }
        protected override void OnValueChanged(double a, double b) { base.OnValueChanged(a, b); InvalidateVisual(); }
        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, r = 8, x = Maximum > Minimum ? r + (w - 2 * r) * (Value - Minimum) / (Maximum - Minimum) : r, y = ActualHeight / 2;
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, ActualHeight));
            dc.DrawRoundedRectangle(Ui.Raise == null ? null : Ui.Light ? Ui.Line : Ui.Raise, null, new Rect(0, y - 3, w, 6), 3, 3);
            dc.DrawRoundedRectangle(Ui.Led, null, new Rect(0, y - 3, x, 6), 3, 3);
            dc.DrawEllipse(Ui.Led, null, new Point(x, y), r, r);
        }
        void Go(double v)
        {
            v = Math.Round((v - Minimum) / Step) * Step + Minimum;
            v = Math.Max(Minimum, Math.Min(Maximum, Math.Round(v, 4)));
            if (v == Value) return;
            Value = v;
            if (Moved != null) Moved(v);
        }
        void At(double x) { double r = 8; Go(Minimum + (x - r) / Math.Max(1, ActualWidth - 2 * r) * (Maximum - Minimum)); }
        bool dragging;
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            Focus(); dragging = CaptureMouse();
            if (dragging && DragStart != null) DragStart();   // no capture: one plain change, no drag that never ends
            At(e.GetPosition(this).X); e.Handled = true;
        }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (dragging) At(e.GetPosition(this).X); }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { ReleaseMouseCapture(); e.Handled = true; }
        protected override void OnLostMouseCapture(MouseEventArgs e) { base.OnLostMouseCapture(e); if (!dragging) return; dragging = false; if (DragEnd != null) DragEnd(); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            double big = Math.Max(Step, Math.Round((Maximum - Minimum) / 10 / Step) * Step);
            switch (e.Key)
            {
                case Key.Left: case Key.Down: Go(Value - Step); break;
                case Key.Right: case Key.Up: Go(Value + Step); break;
                case Key.PageDown: Go(Value - big); break;
                case Key.PageUp: Go(Value + big); break;
                case Key.Home: Go(Minimum); break;
                case Key.End: Go(Maximum); break;
                default: return;
            }
            e.Handled = true;
        }
        protected override AutomationPeer OnCreateAutomationPeer() { return new BarPeer(this); }
        class BarPeer : RangeBaseAutomationPeer
        {
            public BarPeer(Bar o) : base(o) { }
            protected override AutomationControlType GetAutomationControlTypeCore() { return AutomationControlType.Slider; }
            protected override string GetClassNameCore() { return "Slider"; }
        }
    }
}
