using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace FinanzasPersonal.ViewModels
{
    public partial class ModuleStatusIndicatorViewModel : BaseViewModel
    {
        [ObservableProperty]
        private ObservableCollection<ModuleStatusItem> _moduleStatuses = new()
        {
            new() { ModuleIndex = 1, ModuleName = "Diagnóstico Inicial", Status = ModuleStatus.Pending, Description = "Pendiente" },
            new() { ModuleIndex = 2, ModuleName = "Cash Flow", Status = ModuleStatus.Blocked, Description = "Bloqueado" },
            new() { ModuleIndex = 3, ModuleName = "Perfil de Riesgo", Status = ModuleStatus.Blocked, Description = "Bloqueado" },
            new() { ModuleIndex = 4, ModuleName = "Hábitos", Status = ModuleStatus.Blocked, Description = "Bloqueado" },
            new() { ModuleIndex = 5, ModuleName = "Inversión", Status = ModuleStatus.Blocked, Description = "Bloqueado" },
            new() { ModuleIndex = 6, ModuleName = "Vehículos FIRE", Status = ModuleStatus.Blocked, Description = "Bloqueado" },
            new() { ModuleIndex = 7, ModuleName = "Asignación", Status = ModuleStatus.Blocked, Description = "Bloqueado" },
            new() { ModuleIndex = 8, ModuleName = "Rebalanceo", Status = ModuleStatus.Blocked, Description = "Bloqueado" },
            new() { ModuleIndex = 9, ModuleName = "Resiliencia", Status = ModuleStatus.Blocked, Description = "Bloqueado" },
            new() { ModuleIndex = 10, ModuleName = "Fiscal", Status = ModuleStatus.Blocked, Description = "Bloqueado" },
            new() { ModuleIndex = 11, ModuleName = "Seguimiento", Status = ModuleStatus.Blocked, Description = "Bloqueado" },
            new() { ModuleIndex = 12, ModuleName = "Legado", Status = ModuleStatus.Blocked, Description = "Bloqueado" }
        };

        [ObservableProperty]
        private int _completedModulesCount;

        [ObservableProperty]
        private int _totalModulesCount = 12;

        [ObservableProperty]
        private double _overallProgress;

        public ModuleStatusIndicatorViewModel()
        {
            CalculateProgress();
        }

        public void UpdateModuleStatus(int moduleIndex, ModuleStatus newStatus)
        {
            var module = _moduleStatuses.FirstOrDefault(m => m.ModuleIndex == moduleIndex);
            if (module != null)
            {
                module.Status = newStatus;
                module.Description = newStatus switch
                {
                    ModuleStatus.Completed => "Completado",
                    ModuleStatus.InProgress => "En progreso",
                    ModuleStatus.Pending => "Pendiente",
                    ModuleStatus.Blocked => "Bloqueado",
                    _ => "Desconocido"
                };
                CalculateProgress();
            }
        }

        public void MarkModuleCompleted(int moduleIndex)
        {
            UpdateModuleStatus(moduleIndex, ModuleStatus.Completed);
            UnblockNextModule(moduleIndex);
        }

        private void UnblockNextModule(int completedModuleIndex)
        {
            var nextModule = _moduleStatuses.FirstOrDefault(m => m.ModuleIndex == completedModuleIndex + 1);
            if (nextModule != null && nextModule.Status == ModuleStatus.Blocked)
            {
                UpdateModuleStatus(completedModuleIndex + 1, ModuleStatus.Pending);
            }
        }

        private void CalculateProgress()
        {
            CompletedModulesCount = _moduleStatuses.Count(m => m.Status == ModuleStatus.Completed);
            OverallProgress = TotalModulesCount > 0 ? (CompletedModulesCount * 100.0) / TotalModulesCount : 0;
        }

        public string GetModuleProgressText()
        {
            return $"[{CompletedModulesCount}/{TotalModulesCount}] módulos completados ({OverallProgress:F0}%)";
        }
    }

    public enum ModuleStatus
    {
        Completed,
        InProgress,
        Pending,
        Blocked
    }

    public partial class ModuleStatusItem : ObservableObject
    {
        [ObservableProperty]
        private int _moduleIndex;

        [ObservableProperty]
        private string _moduleName = string.Empty;

        [ObservableProperty]
        private ModuleStatus _status;

        [ObservableProperty]
        private string _description = string.Empty;
    }
}