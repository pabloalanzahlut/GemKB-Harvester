using Microsoft.UI.Xaml;
using Windows.Storage;

namespace KdpMasterSuite.Core.Utilities
{
    public class ThemeManager : Core.Interfaces.IThemeManager
    {
        private const string ThemeKey = "AppTheme";
        private readonly ApplicationDataContainer _localSettings;

        public bool IsDarkTheme { get; private set; }

        public ThemeManager()
        {
            _localSettings = ApplicationData.Current.LocalSettings;
        }

        public void InitializeTheme()
        {
            if (_localSettings.Values.TryGetValue(ThemeKey, out var value) && value is string theme)
            {
                if (theme == "Dark")
                    SetDarkTheme();
                else
                    SetLightTheme();
            }
            else
            {
                // Default to system theme
                var systemTheme = Application.Current.RequestedTheme;
                if (systemTheme == ApplicationTheme.Dark)
                    SetDarkTheme();
                else
                    SetLightTheme();
            }
        }

        public void SetLightTheme()
        {
            Application.Current.RequestedTheme = ApplicationTheme.Light;
            _localSettings.Values[ThemeKey] = "Light";
            IsDarkTheme = false;
        }

        public void SetDarkTheme()
        {
            Application.Current.RequestedTheme = ApplicationTheme.Dark;
            _localSettings.Values[ThemeKey] = "Dark";
            IsDarkTheme = true;
        }
    }
}
