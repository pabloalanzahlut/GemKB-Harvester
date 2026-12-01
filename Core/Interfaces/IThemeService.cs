namespace FinanzasPersonal.Core.Interfaces
{
    public interface IThemeService
    {
        bool IsDarkMode { get; }
        void ToggleTheme();
        void ApplyTheme();
    }
}
