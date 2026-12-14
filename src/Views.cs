using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Catalog = MouseDeskmate.Content;

namespace MouseDeskmate
{
    internal static class Theme
    {
        public static readonly Brush Ink = MouseArt.Brush("#36283F"), Muted = MouseArt.Brush("#705C73"), Violet = MouseArt.Brush("#674B79");
        public static readonly Brush Paper = MouseArt.Brush("#FFF9F0"), Line = MouseArt.Brush("#E5D8DE"), Pale = MouseArt.Brush("#F1E7F5"), Light = MouseArt.Brush("#FFFDF8");
        public static readonly FontFamily Font = new FontFamily("Microsoft YaHei UI");

        public static TextBlock Text(string text, double size, Brush color = null, bool bold = false)
        {
            return new TextBlock { Text = text, FontFamily = Font, FontSize = size, Foreground = color ?? Ink,
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap };
        }
        public static Border Card(Brush background, double radius, Thickness padding, bool outlined = false)
        {
            return new Border { Background = background, CornerRadius = new CornerRadius(radius), Padding = padding,
                BorderBrush = outlined ? Line : null, BorderThickness = new Thickness(outlined ? 1 : 0) };
        }
        public static Button Button(object text, Action action, string accessibleName = null)
        {
            var b = new Button { Content = text, FontFamily = Font, FontSize = 12, FontWeight = FontWeights.SemiBold, Cursor = Cursors.Hand,
                Padding = new Thickness(10, 5, 10, 5), MinHeight = 27, BorderThickness = new Thickness(1) };
            var box = new FrameworkElementFactory(typeof(Border));
            box.SetValue(Border.CornerRadiusProperty, new CornerRadius(9));
            box.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            box.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            box.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
            box.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            var content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            box.AppendChild(content);
            var template = new ControlTemplate(typeof(Button)) { VisualTree = box };
            var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(UIElement.OpacityProperty, .78));
            var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disabled.Setters.Add(new Setter(UIElement.OpacityProperty, .48));
            template.Triggers.Add(hover); template.Triggers.Add(disabled);
            b.Template = template;
            Style(b, false);
            b.Click += delegate { action(); };
            if (accessibleName != null) AutomationProperties.SetName(b, accessibleName);
            return b;
        }
        public static void Style(Button b, bool selected)
        {
            b.Background = selected ? Violet : Light;
            b.Foreground = selected ? Light : Ink;
            b.BorderBrush = selected ? Violet : Line;
        }
    }

    internal abstract class Overlay : Window
    {
        protected Overlay(double width)
        {
            Width = width;
            WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true; Background = Brushes.Transparent;
            ShowInTaskbar = false; Topmost = true; WindowStartupLocation = WindowStartupLocation.Manual;
            Left = 8; Top = 8; UseLayoutRounding = true; SnapsToDevicePixels = true;
        }
    }

    internal sealed class PetView : Overlay
    {
        private readonly Image _mouse;
        private readonly TextBlock _badge;
        private readonly TranslateTransform _bounce = new TranslateTransform();
        private PixelPoint _press, _origin;
        private bool _armed, _dragging;
        public bool Dragging { get { return _dragging; } }
        public event Action Tapped, DragBegan, Dropped;

        public PetView() : base(184)
        {
            Title = "小鼠同桌"; Height = 153; ShowActivated = false; Focusable = false;
            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 3) };
            _mouse = new Image { Width = 182, Height = 124, Stretch = Stretch.Uniform, RenderTransform = _bounce };
            AutomationProperties.SetName(_mouse, "桌面小鼠");
            stack.Children.Add(_mouse);
            var card = Theme.Card(MouseArt.Brush("#EF422F49"), 10, new Thickness(10, 3, 10, 4));
            card.HorizontalAlignment = HorizontalAlignment.Center;
            _badge = Theme.Text("", 11, Theme.Light, true);
            card.Child = _badge;
            stack.Children.Add(card);
            Content = stack;
            PreviewMouseLeftButtonDown += OnPress;
            PreviewMouseMove += OnMove;
            PreviewMouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs e) { if (_armed) { EndDrag(true); e.Handled = true; } };
            LostMouseCapture += delegate { if (_armed) EndDrag(false); };
            MouseRightButtonUp += delegate { if (!_dragging && Tapped != null) Tapped(); };
        }

        public ImageSource Art { get { return _mouse.Source; } }
        public void Look(PetStyle style, Coat coat) { SkinArt.Display(_mouse, style, coat); }
        public void Badge(string label) { if (_badge.Text != label) _badge.Text = label; }

        public void Bounce(bool little)
        {
            if (Dragging || !IsVisible) return;
            var leap = new DoubleAnimation(0, little ? -4 : -8, TimeSpan.FromMilliseconds(200)) {
                AutoReverse = true, FillBehavior = FillBehavior.Stop, EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            _bounce.BeginAnimation(TranslateTransform.YProperty, leap);
        }

        public void Still() { _bounce.BeginAnimation(TranslateTransform.YProperty, null); }

        private void OnPress(object sender, MouseButtonEventArgs e)
        {
            if (_armed || e.ButtonState != MouseButtonState.Pressed) return;
            _press = Desktop.Pointer();
            var r = Desktop.Bounds(Desktop.Handle(this));
            _origin = new PixelPoint(r.Left, r.Top);
            _armed = CaptureMouse();
            e.Handled = _armed;
        }

        private void OnMove(object sender, MouseEventArgs e)
        {
            if (!_armed) return;
            if (e.LeftButton != MouseButtonState.Pressed) { EndDrag(false); return; }
            var p = Desktop.Pointer();
            int dx = p.X - _press.X, dy = p.Y - _press.Y;
            var hwnd = Desktop.Handle(this);
            if (!_dragging && Math.Max(Math.Abs(dx), Math.Abs(dy)) < Desktop.Dp(hwnd, 5)) return;
            if (!_dragging) { _dragging = true; Still(); if (DragBegan != null) DragBegan(); }
            Desktop.Move(hwnd, new PixelPoint(_origin.X + dx, _origin.Y + dy));
            e.Handled = true;
        }

        private void EndDrag(bool tap)
        {
            bool moved = _dragging;
            _armed = _dragging = false;
            if (IsMouseCaptured) ReleaseMouseCapture();
            if (moved)
            {
                Desktop.KeepVisible(Desktop.Handle(this), true);
                if (Dropped != null) Dropped();
            }
            else if (tap && Tapped != null) Tapped();
        }
    }

    internal sealed class PanelView : Overlay
    {
        public readonly Button Primary, RestMode, NextFact, Pass, Motion, ReminderLink, AppearanceLink;
        private readonly Image _lookThumbnail;
        private readonly TextBlock _lookCaption;
        private PetStyle? _lookStyle;
        private Coat _lookCoat;
        public readonly Border Surface;
        private readonly Button _focusMode, _reset, _close;
        private readonly TextBlock _clock, _phase, _title, _body, _source, _index, _hint;
        private readonly ScaleTransform _fraction = new ScaleTransform(0, 1);

        public PanelView(Controller app) : base(338)
        {
            Title = "小鼠同桌 · 同桌面板";
            SizeToContent = SizeToContent.Height;
            Surface = Theme.Card(Theme.Paper, 20, new Thickness(15, 13, 15, 12), true);
            var items = new StackPanel();
            Surface.Child = items;
            Content = Surface;

            var heading = new DockPanel { Margin = new Thickness(1, 0, 0, 9) };
            _close = Theme.Button("×", Close, "关闭同桌面板"); _close.Width = 30; _close.Height = 29;
            _close.VerticalAlignment = VerticalAlignment.Top; DockPanel.SetDock(_close, Dock.Right); heading.Children.Add(_close);
            var brand = new StackPanel();
            brand.Children.Add(Theme.Text("M O U S E   D E S K M A T E", 9, Theme.Violet, true));
            brand.Children.Add(Theme.Text("小鼠同桌", 25, Theme.Ink, true));
            heading.Children.Add(brand); items.Children.Add(heading);

            ReminderLink = Theme.Button("待办与提醒 →", app.OpenReminderPanel, "待办与提醒");
            ReminderLink.Margin = new Thickness(0, 0, 0, 9);
            Theme.Style(ReminderLink, true);
            items.Children.Add(ReminderLink);

            var appearance = new StackPanel { Orientation = Orientation.Horizontal };
            _lookThumbnail = new Image { Width = 58, Height = 35, Margin = new Thickness(0, 0, 8, 0) };
            appearance.Children.Add(_lookThumbnail);
            _lookCaption = Theme.Text("外观", 12, Theme.Ink, true); _lookCaption.VerticalAlignment = VerticalAlignment.Center;
            appearance.Children.Add(_lookCaption);
            AppearanceLink = Theme.Button(appearance, app.OpenAppearancePanel, "外观");
            AppearanceLink.Margin = new Thickness(0, 0, 0, 9);
            items.Children.Add(AppearanceLink);

            var time = Theme.Card(Theme.Pale, 13, new Thickness(11, 8, 11, 9));
            time.Margin = new Thickness(0, 0, 0, 8);
            var timeItems = new StackPanel(); time.Child = timeItems;
            var timeHeader = new DockPanel { LastChildFill = true };
            _phase = Theme.Text("", 11, Theme.Muted); DockPanel.SetDock(_phase, Dock.Right); timeHeader.Children.Add(_phase);
            timeHeader.Children.Add(Theme.Text("专注时钟", 12, Theme.Violet, true)); timeItems.Children.Add(timeHeader);
            var now = new DockPanel { LastChildFill = true };
            _focusMode = Theme.Button("25 分", () => app.SetDuration(FocusClock.Focus), "选择 25 分钟专注");
            RestMode = Theme.Button("5 分", () => app.SetDuration(FocusClock.Rest), "选择 5 分钟休息");
            RestMode.Margin = new Thickness(4, 0, 0, 0);
            var modes = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            modes.Children.Add(_focusMode); modes.Children.Add(RestMode); DockPanel.SetDock(modes, Dock.Right); now.Children.Add(modes);
            _clock = Theme.Text("25:00", 31, Theme.Ink, true); _clock.FontFamily = new FontFamily("Consolas"); now.Children.Add(_clock);
            timeItems.Children.Add(now);
            var progress = new Grid { Height = 4, Margin = new Thickness(0, 1, 0, 7) };
            progress.Children.Add(Theme.Card(MouseArt.Brush("#DECEE6"), 2, new Thickness(0)));
            var bar = Theme.Card(Theme.Violet, 2, new Thickness(0)); bar.RenderTransform = _fraction; progress.Children.Add(bar);
            timeItems.Children.Add(progress);
            var actions = new DockPanel();
            _reset = Theme.Button("重置", app.ResetClock); _reset.Margin = new Thickness(5, 0, 0, 0); DockPanel.SetDock(_reset, Dock.Right); actions.Children.Add(_reset);
            Primary = Theme.Button("开始专注", app.ToggleClock); Theme.Style(Primary, true); actions.Children.Add(Primary); timeItems.Children.Add(actions);
            items.Children.Add(time);

            var fact = Theme.Card(Theme.Light, 13, new Thickness(11, 8, 11, 8), true); fact.Margin = new Thickness(0, 0, 0, 8);
            var factItems = new StackPanel(); fact.Child = factItems;
            var factHead = new DockPanel();
            _index = Theme.Text("", 10, Theme.Muted); DockPanel.SetDock(_index, Dock.Right); factHead.Children.Add(_index);
            factHead.Children.Add(Theme.Text("小鼠图鉴", 11, Theme.Violet, true)); factItems.Children.Add(factHead);
            _title = Theme.Text("", 16, Theme.Ink, true); _title.Margin = new Thickness(0, 2, 0, 1); factItems.Children.Add(_title);
            _body = Theme.Text("", 12.5); _body.LineHeight = 19; _body.MinHeight = 38; factItems.Children.Add(_body);
            var factEnd = new DockPanel();
            NextFact = Theme.Button("下一张  →", app.NextFact); DockPanel.SetDock(NextFact, Dock.Right); factEnd.Children.Add(NextFact);
            _source = Theme.Text("", 10, Theme.Muted); _source.VerticalAlignment = VerticalAlignment.Center; factEnd.Children.Add(_source);
            factItems.Children.Add(factEnd); items.Children.Add(fact);

            var controls = new StackPanel { Orientation = Orientation.Horizontal };
            Pass = Theme.Button("鼠标穿透：关", app.TogglePass); Motion = Theme.Button("小动作：开", app.ToggleMotion);
            Motion.Margin = new Thickness(6, 0, 0, 0); controls.Children.Add(Pass); controls.Children.Add(Motion); items.Children.Add(controls);
            _hint = Theme.Text("", 10, Theme.Muted); _hint.Margin = new Thickness(1, 4, 0, 0); items.Children.Add(_hint);
            PreviewKeyDown += delegate(object sender, KeyEventArgs e) { if (e.Key == Key.Escape) Close(); };
        }

        public void Refresh(Settings s, DateTime now, string warning)
        {
            if (_lookStyle != s.Style || _lookCoat != s.Coat)
            {
                _lookStyle = s.Style; _lookCoat = s.Coat;
                SkinArt.Display(_lookThumbnail, s.Style, s.Coat);
                _lookCaption.Text = "外观 · " + SkinArt.Name(s.Style) + " / " + Catalog.ColorName(s.Coat) + "  →";
            }
            var t = s.Clock;
            int seconds = t.Remaining(now);
            _clock.Text = String.Format("{0:00}:{1:00}", seconds / 60, seconds % 60);
            _phase.Text = t.Phase == ClockPhase.Done ? (t.IsRest ? "休息结束" : "专注完成") :
                t.Phase == ClockPhase.Running ? (t.IsRest ? "休息中" : "专注中") : t.Phase == ClockPhase.Paused ? "已暂停" : "就绪";
            _fraction.ScaleX = 1.0 - seconds / (double)t.Duration;
            Primary.Content = t.Phase == ClockPhase.Running ? "暂停" : t.Phase == ClockPhase.Paused ? "继续" : t.IsRest ? "开始休息" : "开始专注";
            _focusMode.IsEnabled = RestMode.IsEnabled = !t.Busy;
            _reset.IsEnabled = t.Phase != ClockPhase.Ready;
            Theme.Style(_focusMode, !t.IsRest); Theme.Style(RestMode, t.IsRest);
            var f = Catalog.Facts[s.Fact];
            _index.Text = String.Format("{0:00} / {1:00}", s.Fact + 1, Catalog.Facts.Length);
            _title.Text = f.Title; _body.Text = f.Body; _source.Text = f.Source;
            Pass.Content = s.PassThrough ? "鼠标穿透：开" : "鼠标穿透：关";
            Motion.Content = s.Motion ? "小动作：开" : "小动作：关";
            Theme.Style(Pass, s.PassThrough);
            _hint.Text = warning ?? (s.PassThrough ? "已穿透小鼠 · 可从任务栏托盘恢复点击" : "拖动小鼠移动 · 任务栏托盘可找回");
        }
    }
}
