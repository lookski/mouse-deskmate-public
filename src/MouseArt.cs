using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MouseDeskmate
{
    // One scalable silhouette, three hand-colored coats. No runtime asset downloads.
    internal static class MouseArt
    {
        private const string Ink = "#442F44";
        private const string Body = "M 135,132 C 161,104 201,98 232,116 C 257,131 274,156 273,180 C 272,211 249,224 221,224 C 199,226 180,220 166,222 C 145,224 124,215 119,200 C 109,181 117,151 135,132 Z";
        private const string Head = "M 66,110 C 73,91 88,74 110,65 C 136,54 161,59 179,78 C 195,94 201,117 195,139 C 188,164 171,178 148,181 C 126,187 103,184 85,175 C 68,167 54,169 43,163 C 35,159 34,154 39,149 C 50,137 59,129 66,110 Z";
        private static readonly Dictionary<Coat, DrawingImage> Cache = new Dictionary<Coat, DrawingImage>();

        internal static SolidColorBrush Brush(string value)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(value));
            b.Freeze();
            return b;
        }

        internal static DrawingImage Sprite(Coat coat)
        {
            DrawingImage image;
            if (Cache.TryGetValue(coat, out image)) return image;
            var group = new DrawingGroup();
            using (DrawingContext c = group.Open()) Draw(c, coat);
            group.Freeze();
            image = new DrawingImage(group);
            image.Freeze();
            Cache.Add(coat, image);
            return image;
        }

        private static Geometry Geo(string d) { return Geometry.Parse(d); }
        private static Pen Line(string color, double size)
        {
            return new Pen(Brush(color), size) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        }
        private static Brush Blend(string a, string b)
        {
            return new LinearGradientBrush((Color)ColorConverter.ConvertFromString(a), (Color)ColorConverter.ConvertFromString(b), new Point(.22, .07), new Point(.76, .93));
        }
        private static void PathShape(DrawingContext c, string path, Brush fill, Pen outline = null) { c.DrawGeometry(fill, outline, Geo(path)); }

        private static void Draw(DrawingContext c, Coat coat)
        {
            bool black = coat == Coat.Soot, gold = coat == Coat.Gold;
            var edge = Line(Ink, 3.2);
            var soft = Line(black ? "#C69DB7" : "#956478", 2.1);
            var baseFur = black ? Blend("#64566E", "#302736") : Blend("#FFFDF6", "#E3C9C5");
            var headFur = black ? Blend("#716477", "#45394D") : Blend("#FFFBF0", "#F0D8D2");
            var patch = Blend("#FFCB82", "#D1844C");
            var ears = Blend("#FBC3BF", "#C7778F");
            var toes = Blend("#F9C6BD", "#D28D9A");

            c.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 360, 246));
            c.DrawEllipse(Brush("#16774E72"), null, new Point(170, 226), 111, 10);
            PathShape(c, "M 233,187 C 259,188 274,211 299,214 C 321,219 337,204 331,185 C 327,172 318,164 305,162 C 300,161 301,157 306,157 C 321,156 335,167 342,183 C 354,211 329,232 297,228 C 269,225 252,211 229,205 Z", Blend("#F6B9B1", "#DB8B9E"), edge);
            PathShape(c, "M 267,207 C 281,216 305,228 325,215", null, Line("#F8C5B5", 2.2));

            PathShape(c, Body, baseFur, edge);
            if (gold)
            {
                c.PushClip(Geo(Body));
                PathShape(c, "M 162,106 C 199,91 239,101 266,135 C 272,151 282,170 274,187 C 264,195 254,181 249,168 C 240,148 228,167 212,163 C 198,159 204,139 189,139 C 173,141 160,126 162,106 Z", patch);
                c.Pop();
                PathShape(c, Body, null, edge);
            }
            PathShape(c, "M 206,174 C 216,160 238,158 252,171", null, Line(black ? "#8A748E" : "#A9665B", 2));
            PathShape(c, "M 185,122 C 201,119 214,123 224,130", null, Line(black ? "#86778E" : "#FFF2D9", 4));

            PathShape(c, "M 202,198 C 214,196 228,202 230,209 C 234,216 226,226 215,227 C 201,228 191,227 187,222 C 181,216 188,201 202,198 Z", toes, edge);
            PathShape(c, "M 194,216 L 192,222 M 204,219 L 203,225", null, soft);
            PathShape(c, "M 138,173 C 151,171 161,180 161,191 C 161,201 151,208 140,207 C 128,206 120,203 123,195 C 124,189 132,188 134,183 Z", toes, edge);
            PathShape(c, "M 134,195 L 131,201 M 142,198 L 141,204", null, soft);

            PathShape(c, "M 159,83 C 148,71 145,51 155,37 C 166,18 189,12 205,23 C 223,34 226,60 213,77 C 201,91 180,97 169,91 Z", gold ? patch : baseFur, edge);
            PathShape(c, "M 170,76 C 158,62 159,45 172,35 C 183,26 198,26 206,38 C 215,52 207,72 194,80 C 183,87 174,83 170,76 Z", ears, null);
            PathShape(c, Head, headFur, edge);
            if (gold)
            {
                c.PushClip(Geo(Head));
                PathShape(c, "M 61,113 C 81,67 102,49 147,54 C 184,58 201,88 201,119 C 191,133 177,128 171,124 C 158,115 148,117 138,125 C 123,131 125,110 111,108 C 97,106 88,126 68,125 Z", patch);
                c.Pop();
                PathShape(c, Head, null, edge);
            }

            PathShape(c, "M 128,104 C 108,100 91,85 88,68 C 84,47 99,28 119,25 C 141,21 162,35 169,54 C 178,79 162,105 143,108 C 136,109 133,107 128,104 Z", gold ? patch : headFur, edge);
            PathShape(c, "M 128,96 C 111,90 101,78 101,64 C 100,51 109,40 122,39 C 139,36 151,46 156,58 C 163,75 150,96 139,99 C 134,100 132,97 128,96 Z", ears, null);
            PathShape(c, "M 111,61 C 114,50 126,46 137,50", null, Line("#FFE2D3", 3));
            PathShape(c, "M 89,94 L 86,97 M 80,100 L 78,103", null, Line(black ? "#9B879C" : "#FFEFDB", 2.1));

            c.DrawEllipse(Brush(black ? "#D77E9B" : "#F1B1AA"), null, new Point(110, 149), 14, 7);
            c.DrawEllipse(Brush(black ? "#BFAABA" : "#C98F83"), null, new Point(96, 132), 15.1, 17);
            c.DrawEllipse(Brush("#2A202E"), null, new Point(95, 131), 13, 15.2);
            c.DrawEllipse(Brush("#FFF7EA"), null, new Point(91, 126), 4.1, 4.3);
            c.DrawEllipse(Brush("#ECCAC9"), null, new Point(100, 138), 1.8, 2);
            PathShape(c, "M 39,145 C 48,142 55,148 53,154 C 51,160 41,164 37,158 C 31,153 33,148 39,145 Z", Blend("#F89C9F", "#BC5F7A"), Line(Ink, 2.2));
            PathShape(c, "M 39,149 C 41,148 44,148 46,149", null, Line("#FFD5C9", 1.8));
            PathShape(c, "M 45,161 C 55,167 64,166 70,160", null, Line(black ? "#D0AEBD" : Ink, 2));
            var whisker = Line(black ? "#ECD1DD" : "#896479", 1.75);
            PathShape(c, "M 49,151 C 37,142 26,138 14,137 M 48,155 C 35,151 23,151 10,154 M 60,156 C 72,150 83,148 96,149 M 61,161 C 76,159 86,164 96,170", null, whisker);
        }

        private static void Text(DrawingContext c, string text, double size, double x, double y, string ink, bool bold)
        {
            var f = new Typeface(new FontFamily("Microsoft YaHei UI"), FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);
            c.DrawText(new FormattedText(text, CultureInfo.GetCultureInfo("zh-CN"), FlowDirection.LeftToRight, f, size, Brush(ink), 1), new Point(x, y));
        }

        internal static void Png(string path, Visual visual, int width, int height)
        {
            var rtb = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(visual);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(rtb));
            using (var output = File.Create(path)) png.Save(output);
        }

        internal static void Export(string target)
        {
            Directory.CreateDirectory(target);
            foreach (Coat coat in Content.Coats)
            {
                var v = new DrawingVisual();
                using (var dc = v.RenderOpen()) dc.DrawImage(Sprite(coat), new Rect(0, 0, 720, 492));
                Png(System.IO.Path.Combine(target, coat.ToString().ToLowerInvariant() + ".png"), v, 720, 492);
            }
            var cover = new DrawingVisual();
            using (var c = cover.RenderOpen())
            {
                c.DrawRoundedRectangle(Blend("#FFF8EC", "#EFE3F2"), null, new Rect(0, 0, 1040, 440), 28, 28);
                Text(c, "M O U S E   D E S K M A T E", 15, 38, 24, "#79576F", true);
                Text(c, "小鼠同桌", 38, 36, 45, Ink, true);
                Text(c, "三种外衣，同一种好奇。", 16, 40, 102, "#725971", false);
                string[] paper = { "#F2ECF6", "#FFF9EF", "#FFF0DC" };
                string[] names = { "01   /   黑色", "02   /   白色", "03   /   金白花" };
                for (int i = 0; i < Content.Coats.Length; i++)
                {
                    double x = 36 + 326 * i;
                    c.DrawRoundedRectangle(Brush(paper[i]), Line("#DDCEDB", 1), new Rect(x, 147, 316, 256), 22, 22);
                    c.DrawImage(Sprite(Content.Coats[i]), new Rect(x + 17, 154, 282, 192.7));
                    Text(c, Content.Name(Content.Coats[i]), 24, x + 23, 342, Ink, true);
                    Text(c, names[i], 14, x + 188, 355, "#78576C", false);
                }
            }
            Png(System.IO.Path.Combine(target, "小鼠同桌-三色预览.png"), cover, 1040, 440);
        }
    }
}
