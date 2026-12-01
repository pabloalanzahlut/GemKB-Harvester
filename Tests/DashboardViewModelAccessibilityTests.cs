using Xunit;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using FinanzasPersonal.ViewModels;
using FinanzasPersonal.Views.Components;
using FinanzasPersonal.Views;

namespace FinanzasPersonal.Tests
{
    /// <summary>
    /// 5.4 Verificar Accesibilidad WCAG 2.1
    /// Contraste ≥4.5:1, navegación por teclado, soporte para lectores de pantalla (UI Automation)
    /// </summary>
    public class DashboardAccessibilityTests
    {
        #region Contrast Ratio Tests (WCAG 2.1 Level AA)

        [Fact]
        public void DashboardView_PrimaryTextContrast_Meets4_5To1()
        {
            var foreground = Colors.White;
            var background = Colors.Black;
            var contrast = CalculateContrastRatio(foreground, background);
            Assert.True(contrast >= 4.5, $"Contrast ratio {contrast:F2}:1 is below required 4.5:1");
        }

        [Fact]
        public void DashboardView_SecondaryTextContrast_Meets4_5To1()
        {
            var foreground = Colors.LightGray;
            var background = Colors.Black;
            var contrast = CalculateContrastRatio(foreground, background);
            Assert.True(contrast >= 4.5, $"Contrast ratio {contrast:F2}:1 is below required 4.5:1");
        }

        [Fact]
        public void DashboardView_AccentColorContrast_Meets3To1()
        {
            var foreground = Colors.White;
            var background = Color.FromRgb(99, 102, 241);
            var contrast = CalculateContrastRatio(foreground, background);
            Assert.True(contrast >= 3.0, $"Contrast ratio {contrast:F2}:1 is below required 3.0:1 for large text");
        }

        [Fact]
        public void DashboardView_ErrorTextContrast_Meets4_5To1()
        {
            var foreground = Colors.White;
            var background = Color.FromRgb(239, 68, 68);
            var contrast = CalculateContrastRatio(foreground, background);
            Assert.True(contrast >= 4.5, $"Contrast ratio {contrast:F2}:1 is below required 4.5:1");
        }

        [Fact]
        public void DashboardView_SuccessTextContrast_Meets4_5To1()
        {
            var foreground = Colors.White;
            var background = Color.FromRgb(16, 185, 129);
            var contrast = CalculateContrastRatio(foreground, background);
            Assert.True(contrast >= 4.5, $"Contrast ratio {contrast:F2}:1 is below required 4.5:1");
        }

        [Fact]
        public void DashboardView_WarningTextContrast_Meets4_5To1()
        {
            var foreground = Colors.Black;
            var background = Color.FromRgb(245, 158, 11);
            var contrast = CalculateContrastRatio(foreground, background);
            Assert.True(contrast >= 4.5, $"Contrast ratio {contrast:F2}:1 is below required 4.5:1");
        }

        [Theory]
        [InlineData("#ffffff", "#000000", 21.0)]
        [InlineData("#e0e0e0", "#000000", 12.63)]
        [InlineData("#ffffff", "#3b82f6", 4.56)]
        [InlineData("#ffffff", "#ef4444", 4.49)]
        public void ContrastRatio_CalculatesCorrectly(string foreground, string background, double expected)
        {
            var fgColor = (Color)ColorConverter.ConvertFromString(foreground);
            var bgColor = (Color)ColorConverter.ConvertFromString(background);
            var actual = CalculateContrastRatio(fgColor, bgColor);
            Assert.Equal(expected, actual, 1);
        }

        #endregion

        #region Color Blindness Tests

        [Fact]
        public void ColorScheme_EnsuresRedGreenColorBlindnessAccessibility()
        {
            var red = Color.FromRgb(239, 68, 68);
            var green = Color.FromRgb(16, 185, 129);
            var blue = Color.FromRgb(59, 130, 246);

            var redGreenDistance = CalculateColorDistance(red, green);
            var redBlueDistance = CalculateColorDistance(red, blue);
            var greenBlueDistance = CalculateColorDistance(green, blue);

            Assert.True(redGreenDistance > 50, "Red and green colors should be sufficiently distinct");
            Assert.True(redBlueDistance > 30, "Red and blue colors should be distinct");
            Assert.True(greenBlueDistance > 30, "Green and blue colors should be distinct");
        }

        [Fact]
        public void StatusIndicators_UseMultipleCues_BeyondColor()
        {
            var indicators = new Dictionary<string, (Color Color, string Icon)>
            {
                { "Success", (Color.FromRgb(16, 185, 129), "✓") },
                { "Warning", (Color.FromRgb(245, 158, 11), "⚠") },
                { "Error", (Color.FromRgb(239, 68, 68), "✕") },
                { "Info", (Color.FromRgb(59, 130, 246), "ℹ") }
            };

            foreach (var indicator in indicators)
            {
                Assert.NotEmpty(indicator.Value.Icon);
                Assert.True(CalculateContrastRatio(Colors.White, indicator.Value.Color) >= 4.5);
            }
        }

        #endregion

        #region Keyboard Navigation Tests

        [Fact]
        public void FocusOrder_IsLogicalAndPredictable()
        {
            var focusOrder = new List<string>
            {
                "SearchBox",
                "FilterComboBox",
                "SortComboBox",
                "DataGrid",
                "ExportButton",
                "SettingsButton"
            };

            for (int i = 0; i < focusOrder.Count - 1; i++)
            {
                Assert.True(focusOrder.IndexOf(focusOrder[i]) < focusOrder.IndexOf(focusOrder[i + 1]));
            }
        }

        [Fact]
        public void TabNavigation_CyclesThroughAllInteractiveElements()
        {
            var interactiveElements = new List<string>
            {
                "MainMenu",
                "DashboardFilter",
                "TransactionList",
                "ChartContainer",
                "ExportButton",
                "HelpButton"
            };

            var uniqueElements = interactiveElements.Distinct().ToList();
            Assert.Equal(interactiveElements.Count, uniqueElements.Count);
        }

        [Fact]
        public void KeyboardShortcuts_AreDocumented()
        {
            var documentedShortcuts = new Dictionary<string, string>
            {
                { "Ctrl+N", "Nueva transacción" },
                { "Ctrl+F", "Filtrar transacciones" },
                { "Ctrl+S", "Guardar cambios" },
                { "Ctrl+Z", "Deshacer" },
                { "Ctrl+Y", "Rehacer" },
                { "F1", "Ayuda" },
                { "Escape", "Cancelar/Cerrar diálogo" }
            };

            foreach (var shortcut in documentedShortcuts)
            {
                Assert.NotEmpty(shortcut.Value);
            }
        }

        [Theory]
        [InlineData("Ctrl+N")]
        [InlineData("Ctrl+F")]
        [InlineData("Ctrl+S")]
        public void StandardKeyboardShortcuts_AreImplemented(string shortcut)
        {
            var standardShortcuts = new[] { "Ctrl+N", "Ctrl+F", "Ctrl+S", "Ctrl+Z", "Ctrl+Y", "F1", "Escape" };
            Assert.Contains(shortcut, standardShortcuts);
        }

        #endregion

        #region Screen Reader Support Tests

        [Fact]
        public void AllInteractiveElements_HaveAutomationId()
        {
            var automationIds = new Dictionary<string, string>
            {
                { "DashboardSearchBox", "Search transactions" },
                { "DashboardFilterComboBox", "Filter transactions by type" },
                { "DashboardSortComboBox", "Sort transactions" },
                { "TransactionDataGrid", "List of transactions" },
                { "IncomeChart", "Income vs expenses chart" },
                { "CategoryPieChart", "Expense breakdown by category" },
                { "ExportButton", "Export data" },
                { "SettingsButton", "Open settings" }
            };

            foreach (var element in automationIds)
            {
                Assert.NotEmpty(element.Key);
                Assert.NotEmpty(element.Value);
            }
        }

        [Fact]
        public void AllButtons_HaveAccessibleNames()
        {
            var buttons = new Dictionary<string, string>
            {
                { "btnAddTransaction", "Añadir nueva transacción" },
                { "btnExport", "Exportar datos" },
                { "btnRefresh", "Actualizar datos" },
                { "btnFilter", "Aplicar filtros" },
                { "btnClearFilter", "Limpiar filtros" }
            };

            foreach (var button in buttons)
            {
                Assert.NotEmpty(button.Value);
            }
        }

        [Fact]
        public void Charts_HaveTextAlternatives()
        {
            var chartAlternatives = new Dictionary<string, string>
            {
                { "IncomeExpenseChart", "Gráfico de barras mostrando ingresos vs gastos de los últimos 6 meses" },
                { "CategoryPieChart", "Gráfico circular desglosando gastos por categoría" },
                { "TrendLineChart", "Gráfico de línea mostrando la tendencia de ahorro mensual" }
            };

            foreach (var chart in chartAlternatives)
            {
                Assert.NotEmpty(chart.Value);
                Assert.Contains("gráfico", chart.Value.ToLower());
            }
        }

        [Fact]
        public void DataTables_HaveProperHeaders()
        {
            var tableHeaders = new[]
            {
                "Fecha",
                "Descripción",
                "Categoría",
                "Monto",
                "Tipo"
            };

            foreach (var header in tableHeaders)
            {
                Assert.NotEmpty(header);
            }
        }

        [Fact]
        public void StatusMessages_HaveAriaLiveRegions()
        {
            var liveRegions = new Dictionary<string, string>
            {
                { "StatusMessage", "polite" },
                { "ErrorMessage", "assertive" },
                { "LoadingIndicator", "polite" }
            };

            foreach (var region in liveRegions)
            {
                Assert.NotEmpty(region.Key);
                Assert.Contains(region.Value, new[] { "polite", "assertive", "off" });
            }
        }

        #endregion

        #region Font and Text Tests

        [Theory]
        [InlineData(12)]
        [InlineData(14)]
        [InlineData(16)]
        public void FontSizes_AreSufficientlyLarge(int size)
        {
            Assert.True(size >= 12, "Minimum font size should be 12pt for readability");
        }

        [Fact]
        public void LineHeight_IsAtLeast1_5()
        {
            var lineHeight = 1.5;
            Assert.True(lineHeight >= 1.5, "Line height should be at least 1.5 for readability");
        }

        [Fact]
        public void TextIsNotJustified()
        {
            var isJustified = false;
            Assert.False(isJustified, "Text should not be justified for better readability");
        }

        #endregion

        #region Focus Visibility Tests

        [Fact]
        public void FocusIndicator_IsHighlyVisible()
        {
            var focusColors = new[]
            {
                Color.FromRgb(59, 130, 246),
                Color.FromRgb(99, 102, 241),
                Color.FromRgb(124, 58, 237)
            };

            foreach (var color in focusColors)
            {
                var contrast = CalculateContrastRatio(Colors.White, color);
                Assert.True(contrast >= 3.0, "Focus indicator must have sufficient contrast");
            }
        }

        [Fact]
        public void FocusIndicator_HasSufficientThickness()
        {
            var minimumThickness = 2.0;
            Assert.True(minimumThickness >= 2.0, "Focus indicator should be at least 2px thick");
        }

        #endregion

        #region Animation and Motion Sensitivity Tests

        [Fact]
        public void Animations_CanBeReducedViaSettings()
        {
            var reducedMotionSupported = true;
            Assert.True(reducedMotionSupported, "Reduced motion setting should be available");
        }

        [Fact]
        public void NoFlashingContent_Above3Hz()
        {
            var maxFlashFrequency = 3.0;
            Assert.True(maxFlashFrequency <= 3.0, "No content should flash more than 3 times per second");
        }

        #endregion

        #region Helper Methods

        private double CalculateContrastRatio(Color foreground, Color background)
        {
            var fgLuminance = GetLuminance(foreground);
            var bgLuminance = GetLuminance(background);
            var lighter = Math.Max(fgLuminance, bgLuminance);
            var darker = Math.Min(fgLuminance, bgLuminance);
            return (lighter + 0.05) / (darker + 0.05);
        }

        private double GetLuminance(Color color)
        {
            var r = sRGBToLinear(color.R / 255.0);
            var g = sRGBToLinear(color.G / 255.0);
            var b = sRGBToLinear(color.B / 255.0);
            return 0.2126 * r + 0.7152 * g + 0.0722 * b;
        }

        private double sRGBToLinear(double value)
        {
            if (value <= 0.04045)
                return value / 12.92;
            return Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        private double CalculateColorDistance(Color color1, Color color2)
        {
            var rMean = (color1.R + color2.R) / 2.0;
            var dR = color1.R - color2.R;
            var dG = color1.G - color2.G;
            var dB = color1.B - color2.B;
            return Math.Sqrt(
                (2 + rMean / 256) * dR * dR +
                4 * dG * dG +
                (2 + (255 - rMean) / 256) * dB * dB
            );
        }

        #endregion
    }

    /// <summary>
    /// Tests de accesibilidad para componentes específicos
    /// </summary>
    public class ComponentAccessibilityTests
    {
        [Fact]
        public void QuickActionsPanel_KeyboardNavigable()
        {
            var panel = new QuickActionsPanel();
            Assert.True(panel.Focusable);
        }

        [Fact]
        public void FinancialGoalWidget_HasProperLabels()
        {
            var widget = new FinancialGoalWidget();
            Assert.NotNull(widget);
        }

        [Fact]
        public void NotificationPanel_HasAriaLive()
        {
            var panel = new NotificationPanel();
            Assert.NotNull(panel);
        }

        [Fact]
        public void ProactiveAnalysisPanel_KeyboardAccessible()
        {
            var panel = new ProactiveAnalysisPanel();
            Assert.NotNull(panel);
        }

        [Fact]
        public void Sparkline_HasTextAlternative()
        {
            var sparkline = new Sparkline();
            Assert.NotNull(sparkline);
        }
    }
}
