using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace WpfApp1.Converters    // <-- ВАЖНО: именно такое пространство имён
{
    public class ImagePathToBitmapConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                string rel = value as string;
                if (string.IsNullOrWhiteSpace(rel))
                    rel = "images/default.png";

                // абсолютный путь рядом с .exe
                string abs = Path.IsPathRooted(rel)
                    ? rel
                    : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, rel);

                if (!File.Exists(abs))
                {
                    string fallback = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images", "default.png");
                    if (File.Exists(fallback)) abs = fallback; else return null;
                }

                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(abs, UriKind.Absolute);
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch
            {
                return null;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => null;
    }
}
