using System;
using System.Collections.Generic;
using System.Linq;

namespace FinanzasPersonal.Services
{
    public class DashboardWidget
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsVisible { get; set; } = true;
        public int Order { get; set; }
    }

    public class DashboardConfigService
    {
        private List<DashboardWidget> _widgets;

        public DashboardConfigService()
        {
            // Default configuration
            _widgets = new List<DashboardWidget>
            {
                new DashboardWidget { Id = "QuickStats", Name = "Estadísticas Rápidas", Order = 1 },
                new DashboardWidget { Id = "WealthOS", Name = "Análisis Proactivo", Order = 2 },
                new DashboardWidget { Id = "TrendsChart", Name = "Gráfico de Tendencias", Order = 3 },
                new DashboardWidget { Id = "CategoryChart", Name = "Gráfico de Categorías", Order = 4 },
                new DashboardWidget { Id = "RecentTransactions", Name = "Transacciones Recientes", Order = 5 }
            };
        }

        public List<DashboardWidget> GetConfig() => _widgets.OrderBy(w => w.Order).ToList();

        public void ToggleWidget(string id, bool isVisible)
        {
            var widget = _widgets.FirstOrDefault(w => w.Id == id);
            if (widget != null) widget.IsVisible = isVisible;
        }
    }
}