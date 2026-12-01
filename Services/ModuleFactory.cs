using System;
using System.Collections.Generic;
using System.Linq;
using FinanzasPersonal.Core.Interfaces;
using FinanzasPersonal.Core.Modules;

namespace FinanzasPersonal.Services
{
    /// <summary>
    /// Implementación del Factory Pattern para creación dinámica de módulos.
    /// Permite registrar y crear módulos sin conocer sus tipos concretos.
    /// </summary>
    public class ModuleFactory : IModuleFactory
    {
        private readonly Dictionary<string, Type> _registeredModules = new();
        private readonly object _lock = new();

        /// <summary>
        /// Crea una instancia de un módulo por su tipo genérico.
        /// </summary>
        public IModule CreateModule<T>() where T : IModule, new()
        {
            var module = new T();
            ModuleLogger.Log("ModuleFactory", $"Created module: {module.ModuleName}");
            return module;
        }

        /// <summary>
        /// Crea una instancia de un módulo por su nombre registrado.
        /// </summary>
        public IModule CreateModule(string moduleName)
        {
            lock (_lock)
            {
                if (!_registeredModules.TryGetValue(moduleName, out var moduleType))
                {
                    throw new InvalidOperationException(
                        $"Module '{moduleName}' is not registered. " +
                        $"Available modules: {string.Join(", ", GetRegisteredModuleNames())}");
                }

                try
                {
                    var module = (IModule)Activator.CreateInstance(moduleType)!;
                    ModuleLogger.Log("ModuleFactory", $"Created module '{moduleName}' of type {moduleType.Name}");
                    return module;
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException(
                        $"Failed to create module '{moduleName}' of type {moduleType.Name}", ex);
                }
            }
        }

        /// <summary>
        /// Registra un tipo de módulo en la factory.
        /// </summary>
        public void RegisterModule<T>(string moduleName) where T : IModule, new()
        {
            lock (_lock)
            {
                var type = typeof(T);
                
                if (_registeredModules.ContainsKey(moduleName))
                {
                    throw new InvalidOperationException(
                        $"Module with name '{moduleName}' is already registered.");
                }

                _registeredModules[moduleName] = type;
                ModuleLogger.Log("ModuleFactory", $"Registered module: {moduleName} -> {type.Name}");
            }
        }

        /// <summary>
        /// Verifica si un módulo está registrado.
        /// </summary>
        public bool IsModuleRegistered(string moduleName)
        {
            lock (_lock)
            {
                return _registeredModules.ContainsKey(moduleName);
            }
        }

        /// <summary>
        /// Obtiene todos los nombres de módulos registrados.
        /// </summary>
        public IEnumerable<string> GetRegisteredModuleNames()
        {
            lock (_lock)
            {
                return _registeredModules.Keys.ToList();
            }
        }

        /// <summary>
        /// Registra los módulos estándar del sistema.
        /// </summary>
        public void RegisterStandardModules()
        {
            // Módulos serán registrados aquí por nombre
            // Ejemplo:
            // RegisterModule<TransactionsModule>("transactions");
            // RegisterModule<AnalyticsModule>("analytics");
            // RegisterModule<ExcelImportModule>("excel-import");
            
            ModuleLogger.Log("ModuleFactory", $"Registered {_registeredModules.Count} standard modules");
        }
    }
}
