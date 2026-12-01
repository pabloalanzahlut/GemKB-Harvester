using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Modules
{
    public interface IModuleManager
    {
        Task RegisterModuleAsync(IModule module);
        Task UnregisterModuleAsync(string moduleName);
        Task InitializeAllAsync();
        Task ShutdownAllAsync();
        Task<ModuleHealthResult> GetModuleHealthAsync(string moduleName);
        Task<Dictionary<string, ModuleHealthResult>> GetAllModulesHealthAsync();
        Task RestartModuleAsync(string moduleName);
        Task EnableModuleAsync(string moduleName);
        Task DisableModuleAsync(string moduleName);
        Dictionary<string, IModule> GetRegisteredModules();
        Task<ModuleHealthReport> GenerateSystemHealthReportAsync();
    }

    public class ModuleManager : IModuleManager
    {
        private readonly ConcurrentDictionary<string, IModule> _modules = new();
        private readonly object _lock = new();

        public async Task RegisterModuleAsync(IModule module)
        {
            if (module == null)
            {
                ModuleLogger.Log("ModuleManager", "Cannot register null module", LogLevel.Warning);
                return;
            }

            _modules[module.ModuleName] = module;

            module.StateChanged += OnModuleStateChanged;
            module.ErrorOccurred += OnModuleErrorOccurred;

            ModuleLogger.Log("ModuleManager", $"Module '{module.ModuleName}' v{module.ModuleVersion} registered", LogLevel.Info);
        }

        public async Task UnregisterModuleAsync(string moduleName)
        {
            if (_modules.TryRemove(moduleName, out var module))
            {
                await module.ShutdownAsync();
                module.StateChanged -= OnModuleStateChanged;
                module.ErrorOccurred -= OnModuleErrorOccurred;

                ModuleLogger.Log("ModuleManager", $"Module '{moduleName}' unregistered", LogLevel.Info);
            }
        }

        public async Task InitializeAllAsync()
        {
            ModuleLogger.Log("ModuleManager", "Initializing all modules...", LogLevel.Info);

            var initializationTasks = _modules.Values.Select(async module =>
            {
                try
                {
                    ModuleLogger.Log("ModuleManager", $"Initializing '{module.ModuleName}'...", LogLevel.Info);
                    await module.InitializeAsync();
                    ModuleLogger.Log("ModuleManager", $"Module '{module.ModuleName}' initialized successfully", LogLevel.Info);
                }
                catch (Exception ex)
                {
                    ModuleLogger.Log("ModuleManager",
                        $"Failed to initialize module '{module.ModuleName}': {ex.Message}",
                        LogLevel.Error,
                        ex.StackTrace);

                    if (module.IsCritical)
                    {
                        throw;
                    }
                }
            });

            await Task.WhenAll(initializationTasks);
            ModuleLogger.Log("ModuleManager", "All modules initialization completed", LogLevel.Info);
        }

        public async Task ShutdownAllAsync()
        {
            ModuleLogger.Log("ModuleManager", "Shutting down all modules...", LogLevel.Info);

            var shutdownTasks = _modules.Values.Select(async module =>
            {
                try
                {
                    await module.ShutdownAsync();
                    ModuleLogger.Log("ModuleManager", $"Module '{module.ModuleName}' shut down successfully", LogLevel.Info);
                }
                catch (Exception ex)
                {
                    ModuleLogger.Log("ModuleManager",
                        $"Error shutting down module '{module.ModuleName}': {ex.Message}",
                        LogLevel.Warning);
                }
            });

            await Task.WhenAll(shutdownTasks);
            ModuleLogger.Log("ModuleManager", "All modules shutdown completed", LogLevel.Info);
        }

        public async Task<ModuleHealthResult> GetModuleHealthAsync(string moduleName)
        {
            if (_modules.TryGetValue(moduleName, out var module))
            {
                return await module.GetHealthAsync();
            }

            return new ModuleHealthResult
            {
                IsHealthy = false,
                Message = $"Module '{moduleName}' not found",
                LastChecked = DateTime.Now
            };
        }

        public async Task<Dictionary<string, ModuleHealthResult>> GetAllModulesHealthAsync()
        {
            var healthResults = new Dictionary<string, ModuleHealthResult>();

            foreach (var kvp in _modules)
            {
                try
                {
                    healthResults[kvp.Key] = await kvp.Value.GetHealthAsync();
                }
                catch (Exception ex)
                {
                    healthResults[kvp.Key] = new ModuleHealthResult
                    {
                        IsHealthy = false,
                        Message = $"Health check failed: {ex.Message}",
                        LastChecked = DateTime.Now
                    };
                }
            }

            return healthResults;
        }

        public async Task RestartModuleAsync(string moduleName)
        {
            if (_modules.TryGetValue(moduleName, out var module))
            {
                ModuleLogger.Log("ModuleManager", $"Restarting module '{moduleName}'...", LogLevel.Info);

                try
                {
                    await module.ShutdownAsync();
                    await module.InitializeAsync();
                    ModuleLogger.Log("ModuleManager", $"Module '{moduleName}' restarted successfully", LogLevel.Info);
                }
                catch (Exception ex)
                {
                    ModuleLogger.Log("ModuleManager",
                        $"Failed to restart module '{moduleName}': {ex.Message}",
                        LogLevel.Error,
                        ex.StackTrace);
                }
            }
        }

        public async Task EnableModuleAsync(string moduleName)
        {
            if (_modules.TryGetValue(moduleName, out var module))
            {
                ModuleLogger.Log("ModuleManager", $"Enabling module '{moduleName}'...", LogLevel.Info);

                if (module.State == ModuleState.Disabled)
                {
                    await InitializeModuleSafely(module);
                }
            }
        }

        public async Task DisableModuleAsync(string moduleName)
        {
            if (_modules.TryGetValue(moduleName, out var module))
            {
                ModuleLogger.Log("ModuleManager", $"Disabling module '{moduleName}'...", LogLevel.Info);

                if (module.State != ModuleState.Disabled && !module.IsCritical)
                {
                    await module.ShutdownAsync();
                    ModuleLogger.Log("ModuleManager", $"Module '{moduleName}' disabled", LogLevel.Info);
                }
                else if (module.IsCritical)
                {
                    ModuleLogger.Log("ModuleManager",
                        $"Cannot disable critical module '{moduleName}'",
                        LogLevel.Warning);
                }
            }
        }

        public Dictionary<string, IModule> GetRegisteredModules()
        {
            return _modules.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
        }

        public async Task<ModuleHealthReport> GenerateSystemHealthReportAsync()
        {
            var healthResults = await GetAllModulesHealthAsync();
            var report = new ModuleHealthReport
            {
                GeneratedAt = DateTime.Now,
                TotalModules = _modules.Count,
                HealthyModules = healthResults.Values.Count(h => h.IsHealthy),
                UnhealthyModules = healthResults.Values.Count(h => !h.IsHealthy),
                ModuleStates = healthResults.ToDictionary(
                    kvp => kvp.Key,
                    kvp => _modules[kvp.Key].State),
                ModuleHealthDetails = healthResults
            };

            return report;
        }

        private void OnModuleStateChanged(object? sender, ModuleStateChangedEventArgs e)
        {
            ModuleLogger.Log("ModuleManager",
                $"Module '{e.ModuleName}' state changed: {e.PreviousState} -> {e.NewState}",
                LogLevel.Info);

            if (e.NewState == ModuleState.Error)
            {
                HandleModuleErrorState(e.ModuleName);
            }
        }

        private void OnModuleErrorOccurred(object? sender, ModuleErrorEventArgs e)
        {
            ModuleLogger.Log("ModuleManager",
                $"Error in module '{e.ModuleName}': {e.ErrorInfo.ErrorMessage}",
                LogLevel.Error,
                e.ErrorInfo.StackTrace);

            if (e.ErrorInfo.RecoveryAction != RecoveryAction.None)
            {
                ExecuteRecoveryAction(e.ModuleName, e.ErrorInfo.RecoveryAction);
            }
        }

        private async void HandleModuleErrorState(string moduleName)
        {
            if (_modules.TryGetValue(moduleName, out var module))
            {
                if (module.IsCritical)
                {
                    ModuleLogger.Log("ModuleManager",
                        $"CRITICAL: Module '{moduleName}' is in error state. System may be unstable.",
                        LogLevel.Critical);
                }
                else
                {
                    ModuleLogger.Log("ModuleManager",
                        $"Non-critical module '{moduleName}' is in error state. System continues to operate.",
                        LogLevel.Warning);

                    await Task.Delay(5000);

                    try
                    {
                        await module.InitializeAsync();
                    }
                    catch (Exception ex)
                    {
                        ModuleLogger.Log("ModuleManager",
                            $"Failed to auto-recover module '{moduleName}': {ex.Message}",
                            LogLevel.Warning);
                    }
                }
            }
        }

        private async void ExecuteRecoveryAction(string moduleName, RecoveryAction action)
        {
            try
            {
                switch (action)
                {
                    case RecoveryAction.Restart:
                        ModuleLogger.Log("ModuleManager",
                            $"Executing recovery action 'Restart' for module '{moduleName}'",
                            LogLevel.Info);
                        await RestartModuleAsync(moduleName);
                        break;

                    case RecoveryAction.Fallback:
                        ModuleLogger.Log("ModuleManager",
                            $"Executing recovery action 'Fallback' for module '{moduleName}'",
                            LogLevel.Info);
                        break;

                    case RecoveryAction.Skip:
                        ModuleLogger.Log("ModuleManager",
                            $"Executing recovery action 'Skip' for module '{moduleName}'",
                            LogLevel.Info);
                        break;

                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
                ModuleLogger.Log("ModuleManager",
                    $"Recovery action failed for module '{moduleName}': {ex.Message}",
                    LogLevel.Error);
            }
        }

        private async Task InitializeModuleSafely(IModule module)
        {
            try
            {
                await module.InitializeAsync();
            }
            catch (Exception ex)
            {
                ModuleLogger.Log("ModuleManager",
                    $"Failed to initialize module '{module.ModuleName}': {ex.Message}",
                    LogLevel.Error,
                    ex.StackTrace);
            }
        }
    }

    public class ModuleHealthReport
    {
        public DateTime GeneratedAt { get; set; }
        public int TotalModules { get; set; }
        public int HealthyModules { get; set; }
        public int UnhealthyModules { get; set; }
        public Dictionary<string, ModuleState> ModuleStates { get; set; } = new();
        public Dictionary<string, ModuleHealthResult> ModuleHealthDetails { get; set; } = new();

        public double HealthPercentage => TotalModules > 0 ? (double)HealthyModules / TotalModules * 100 : 0;

        public string GetSummaryMessage()
        {
            if (UnhealthyModules == 0)
                return $"✅ Sistema saludable: {HealthyModules}/{TotalModules} módulos operativos";
            else
                return $"⚠️ Sistema con advertencias: {HealthyModules}/{TotalModules} módulos operativos, {UnhealthyModules} con problemas";
        }
    }
}
