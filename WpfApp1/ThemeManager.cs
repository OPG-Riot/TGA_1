using System.Linq;
using System.Windows;

namespace WpfApp1
{
    public enum AppTheme { Light, Dark }

    public static class ThemeManager
    {
        private const string LightPath = "Themes/Light.xaml";
        private const string DarkPath = "Themes/Dark.xaml";

        public static AppTheme CurrentTheme { get; private set; } = AppTheme.Light;

        public static void SetTheme(AppTheme theme)
        {
            var app = Application.Current;
            if (app == null) return;

            var dicts = app.Resources.MergedDictionaries;
            // ищем текущий словарь темы
            var current = dicts.FirstOrDefault(d =>
                (d.Source != null) && (d.Source.OriginalString.EndsWith("Light.xaml") || d.Source.OriginalString.EndsWith("Dark.xaml")));

            var newDict = new ResourceDictionary
            {
                Source = new System.Uri(theme == AppTheme.Light ? LightPath : DarkPath, System.UriKind.Relative)
            };

            if (current != null)
            {
                int idx = dicts.IndexOf(current);
                dicts.RemoveAt(idx);
                dicts.Insert(idx, newDict);
            }
            else
            {
                dicts.Add(newDict);
            }

            CurrentTheme = theme;
        }

        public static void Toggle() =>
            SetTheme(CurrentTheme == AppTheme.Light ? AppTheme.Dark : AppTheme.Light);
    }
}
