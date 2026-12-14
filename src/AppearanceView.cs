using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using ContentCatalog = MouseDeskmate.Content;

namespace MouseDeskmate
{
    internal sealed class AppearanceView : Overlay
    {
        public readonly Border Surface;
        public readonly Button Apply, Back;
        public readonly Dictionary<PetStyle, Button> Styles = new Dictionary<PetStyle, Button>();
        public readonly Dictionary<Coat, Button> Coats = new Dictionary<Coat, Button>();
        private readonly Dictionary<PetStyle, Image> _tiles = new Dictionary<PetStyle, Image>();
        private readonly Image _light = new Image { Width = 134, Height = 78 }, _dark = new Image { Width = 134, Height = 78 };
        private readonly TextBlock _summary, _status;
        private readonly Controller _app;
        private PetStyle _style;
        private Coat _coat;
        public PetStyle DraftStyle { get { return _style; } }
        public Coat DraftCoat { get { return _coat; } }
        public System.Windows.Media.ImageSource PreviewArt { get { return _light.Source; } }

        public AppearanceView(Controller app) : base(384)
        {
            _app = app; _style = app.Data.Style; _coat = app.Data.Coat;
            Title = "小鼠同桌 · 外观";
            SizeToContent = SizeToContent.Height;
            Surface = Theme.Card(Theme.Paper, 20, new Thickness(15, 13, 15, 12), true);
            var items = new StackPanel(); Surface.Child = items; Content = Surface;

            var header = new DockPanel { Margin = new Thickness(0, 0, 0, 9) };
            var close = Theme.Button("×", Close, "关闭外观面板"); close.Width = 29;
            Back = Theme.Button("返回", app.OpenPanel, "返回同桌面板"); Back.Margin = new Thickness(0, 0, 5, 0);
            DockPanel.SetDock(close, Dock.Right); header.Children.Add(close);
            DockPanel.SetDock(Back, Dock.Right); header.Children.Add(Back);
            header.Children.Add(Theme.Text("外观", 24, Theme.Ink, true)); items.Children.Add(header);

            var previews = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, 0, 5) };
            previews.Children.Add(Backdrop(_light, "浅色桌面", false));
            previews.Children.Add(Backdrop(_dark, "深色桌面", true));
            items.Children.Add(previews);
            _summary = Theme.Text("", 11, Theme.Muted); _summary.Margin = new Thickness(1, 1, 0, 5); items.Children.Add(_summary);

            items.Children.Add(Section("画风"));
            var grid = new UniformGrid { Columns = 3 };
            foreach (PetStyle entry in SkinArt.Styles)
            {
                PetStyle style = entry;
                var tile = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                var sample = new Image { Width = 68, Height = 40 };
                _tiles.Add(style, sample); tile.Children.Add(sample);
                tile.Children.Add(new TextBlock { Text = SkinArt.Name(style), FontFamily = Theme.Font, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center });
                var button = Theme.Button(tile, () => { _style = style; RenderDraft(); }, "画风：" + SkinArt.Name(style));
                button.Padding = new Thickness(4, 1, 4, 4); button.Margin = new Thickness(2, 0, 3, 4);
                Styles.Add(style, button); grid.Children.Add(button);
            }
            items.Children.Add(grid);

            items.Children.Add(Section("毛色"));
            var colors = new UniformGrid { Columns = 3 };
            foreach (Coat entry in ContentCatalog.Coats)
            {
                Coat coat = entry;
                var label = ContentCatalog.Name(coat) + " · " + ContentCatalog.ColorName(coat);
                var button = Theme.Button(label, () => { _coat = coat; RenderDraft(); }, "毛色：" + ContentCatalog.ColorName(coat));
                button.Padding = new Thickness(4, 4, 4, 4); button.Margin = new Thickness(2, 0, 3, 0);
                Coats.Add(coat, button); colors.Children.Add(button);
            }
            items.Children.Add(colors);

            var footer = new DockPanel { Margin = new Thickness(1, 10, 1, 0) };
            Apply = Theme.Button("应用外观", ApplyDraft); Theme.Style(Apply, true);
            Apply.Margin = new Thickness(8, 0, 0, 0); DockPanel.SetDock(Apply, Dock.Right); footer.Children.Add(Apply);
            _status = Theme.Text("", 10.5, Theme.Muted); _status.VerticalAlignment = VerticalAlignment.Center;
            footer.Children.Add(_status); items.Children.Add(footer);
            PreviewKeyDown += delegate(object sender, KeyEventArgs e) { if (e.Key == Key.Escape) { e.Handled = true; Close(); } };
            RenderDraft();
        }

        private static TextBlock Section(string title)
        {
            var label = Theme.Text(title, 12, Theme.Violet, true);
            label.Margin = new Thickness(2, 3, 0, 4);
            return label;
        }

        private static Border Backdrop(Image sprite, string caption, bool dark)
        {
            var card = Theme.Card(MouseArt.Brush(dark ? "#282631" : "#F0E9E2"), 12, new Thickness(5, 3, 5, 5));
            if (!dark) card.Margin = new Thickness(0, 0, 6, 0);
            var contents = new StackPanel(); card.Child = contents;
            contents.Children.Add(sprite);
            var note = Theme.Text(caption, 10, dark ? Theme.Light : Theme.Muted);
            note.HorizontalAlignment = HorizontalAlignment.Center; contents.Children.Add(note);
            return card;
        }

        private void RenderDraft(string message = null)
        {
            SkinArt.Display(_light, _style, _coat); SkinArt.Display(_dark, _style, _coat);
            foreach (var pair in Styles)
            {
                Theme.Style(pair.Value, pair.Key == _style);
                SkinArt.Display(_tiles[pair.Key], pair.Key, _coat);
            }
            foreach (var pair in Coats) Theme.Style(pair.Value, pair.Key == _coat);
            bool pending = _style != _app.Data.Style || _coat != _app.Data.Coat;
            Apply.IsEnabled = pending;
            _summary.Text = SkinArt.Name(_style) + "  /  " + ContentCatalog.Name(_coat) + "（" + ContentCatalog.ColorName(_coat) + "）";
            _status.Text = message ?? (pending ? "正在预览，应用后才会更换桌宠。" : "当前外观 · 画风与毛色可分别选择");
        }

        private void ApplyDraft()
        {
            bool saved = _app.UseAppearance(_style, _coat);
            RenderDraft(saved ? "已应用 · 下次打开会记住" : "已应用，但设置未能保存");
        }
    }

    internal sealed partial class Controller
    {
        public AppearanceView AppearancePanel { get; private set; }

        public void OpenAppearancePanel()
        {
            if (AppearancePanel != null) { AppearancePanel.Activate(); return; }
            ClosePanel();
            var view = new AppearanceView(this) { Opacity = 0 };
            AppearancePanel = view;
            view.Closed += delegate { if (AppearancePanel == view) AppearancePanel = null; };
            view.Show();
            AlignPanel();
            view.Opacity = 1;
            view.Activate();
        }

        public bool UseAppearance(PetStyle style, Coat coat)
        {
            bool changedCoat = Data.Coat != coat;
            Data.Style = style;
            Data.Coat = coat;
            Pet.Look(style, coat);
            if (changedCoat) Greet(coat);
            Commit();
            return _warning == null;
        }
    }
}
