using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Core.Modules;

namespace FinanzasPersonal.Core.Interfaces
{
    /// <summary>
    /// Factory para creación dinámica de módulos.
    /// Implementa el Factory Pattern para desacoplar la creación de módulos.
    /// </summary>
    public interface IModuleFactory
    {
        /// <summary>
        /// Crea una instancia de un módulo por su tipo.
        /// </summary>
        IModule CreateModule<T>() where T : IModule, new();
        
        /// <summary>
        /// Crea una instancia de un módulo por su nombre.
        /// </summary>
        IModule CreateModule(string moduleName);
        
        /// <summary>
        /// Registra un tipo de módulo en la factory.
        /// </summary>
        void RegisterModule<T>(string moduleName) where T : IModule, new();
        
        /// <summary>
        /// Verifica si un módulo está registrado.
        /// </summary>
        bool IsModuleRegistered(string moduleName);
        
        /// <summary>
        /// Obtiene todos los nombres de módulos registrados.
        /// </summary>
        IEnumerable<string> GetRegisteredModuleNames();
    }
}
