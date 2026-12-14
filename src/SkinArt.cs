using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MouseDeskmate
{
    internal enum PetStyle { Soft, Pixel, Flat, Paper, Felt, Print }

    internal static class SkinArt
    {
        public static readonly PetStyle[] Styles = { PetStyle.Soft, PetStyle.Pixel, PetStyle.Flat, PetStyle.Paper, PetStyle.Felt, PetStyle.Print };
        private static readonly string[] Names = { "软线卡通", "复古像素", "极简扁平", "纸雕拼贴", "毛毡玩偶", "双色印刷" };
        private static readonly Dictionary<string, ImageSource> Cache = new Dictionary<string, ImageSource>(StringComparer.Ordinal);

        public static string Name(PetStyle style) { return Names[(int)style]; }
        public static string Key(PetStyle style, Coat coat)
        { return style.ToString().ToLowerInvariant() + "-" + coat.ToString().ToLowerInvariant(); }

        public static ImageSource Sprite(PetStyle style, Coat coat)
        {
            string key = Key(style, coat);
            ImageSource result;
            if (Cache.TryGetValue(key, out result)) return result;
            try
            {
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("skin." + key + ".png"))
                {
                    if (stream != null)
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.StreamSource = stream;
                        bitmap.EndInit();
                        bitmap.Freeze();
                        result = bitmap;
                    }
                }
            }
            catch (IOException) { }
            catch (NotSupportedException) { }
            catch (FileFormatException) { }
            if (result == null) result = MouseArt.Sprite(coat);
            Cache.Add(key, result);
            return result;
        }

        public static void Display(Image image, PetStyle style, Coat coat)
        {
            RenderOptions.SetBitmapScalingMode(image, style == PetStyle.Pixel ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
            image.Source = Sprite(style, coat);
        }
    }
}
