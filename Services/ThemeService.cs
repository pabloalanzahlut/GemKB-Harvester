using System;
using System.Windows;
using System.Windows.Media;
using FinanzasPersonal.Core.Interfaces;

namespace FinanzasPersonal.Services
{
    public class ThemeService : IThemeService
    {
        public bool IsDarkMode { get; private set; } = true;

        public ThemeService()
        {
            // Inicializar con tema oscuro por defecto
            ApplyTheme();
        }

        public void ToggleTheme()
        {
            IsDarkMode = !IsDarkMode;
            ApplyTheme();
        }

        public void ApplyTheme()
        {
            if (IsDarkMode)
            {
                SetResource("PrimaryBrush", Color.FromRgb(99, 102, 241)); // #6366f1
                SetResource("SurfaceBrush", Color.FromRgb(15, 18, 25));   // #0f1219
                SetResource("BorderBrush", Color.FromRgb(42, 45, 62));    // #2a2d3e
                SetResource("TextBrush", Colors.White);
                SetResource("TextMutedBrush", Color.FromRgb(139, 142, 168)); // #8b8ea8
                SetResource("HeaderBrush", Color.FromRgb(26, 29, 46));    // #1a1d2e
                SetResource("CardBackgroundBrush", Color.FromRgb(45, 45, 68)); // #2D2D44
            }
            else
            {
                SetResource("PrimaryBrush", Color.FromRgb(79, 70, 229)); // Indigo-600
                SetResource("SurfaceBrush", Color.FromRgb(249, 250, 251)); // Gray-50
                SetResource("BorderBrush", Color.FromRgb(229, 231, 235)); // Gray-200
                SetResource("TextBrush", Color.FromRgb(17, 24, 39));      // Gray-900
                SetResource("TextMutedBrush", Color.FromRgb(107, 114, 128)); // Gray-500
                SetResource("HeaderBrush", Colors.White);
                SetResource("CardBackgroundBrush", Colors.White);
            }
        }

        private void SetResource(string key, Color color)
        {
            Application.Current.Resources[key] = new SolidColorBrush(color);
        }
    }
}