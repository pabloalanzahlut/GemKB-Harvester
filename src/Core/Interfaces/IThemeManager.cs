namespace KdpMasterSuite.Core.Interfaces
{
    public interface IThemeManager
    {
        void InitializeTheme();
        void SetLightTheme();
        void SetDarkTheme();
        bool IsDarkTheme { get; }
    }
}
