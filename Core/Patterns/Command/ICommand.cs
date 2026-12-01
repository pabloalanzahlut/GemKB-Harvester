using System;
using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Patterns.Command
{
    /// <summary>
    /// Interfaz base para el Command Pattern.
    /// Permite encapsular operaciones como objetos.
    /// </summary>
    public interface ICommand
    {
        /// <summary>
        /// Ejecuta el comando.
        /// </summary>
        void Execute();
        
        /// <summary>
        /// Indica si el comando puede ejecutarse.
        /// </summary>
        bool CanExecute();
    }

    /// <summary>
    /// Interfaz para comandos asíncronos.
    /// </summary>
    public interface IAsyncCommand
    {
        /// <summary>
        /// Ejecuta el comando de forma asíncrona.
        /// </summary>
        Task ExecuteAsync();
        
        /// <summary>
        /// Indica si el comando puede ejecutarse.
        /// </summary>
        bool CanExecute();
    }

    /// <summary>
    /// Interfaz para comandos con resultado.
    /// </summary>
    public interface ICommand<out TResult>
    {
        /// <summary>
        /// Ejecuta el comando y retorna un resultado.
        /// </summary>
        TResult Execute();
        
        /// <summary>
        /// Indica si el comando puede ejecutarse.
        /// </summary>
        bool CanExecute();
    }

    /// <summary>
    /// Interfaz para comandos asíncronos con resultado.
    /// </summary>
    public interface IAsyncCommand<TResult>
    {
        /// <summary>
        /// Ejecuta el comando de forma asíncrona y retorna un resultado.
        /// </summary>
        Task<TResult> ExecuteAsync();
        
        /// <summary>
        /// Indica si el comando puede ejecutarse.
        /// </summary>
        bool CanExecute();
    }

    /// <summary>
    /// Interfaz para comandos que pueden deshacerse (Undo).
    /// </summary>
    public interface IUndoableCommand : ICommand
    {
        /// <summary>
        /// Deshace la operación del comando.
        /// </summary>
        void Undo();
        
        /// <summary>
        /// Indica si el comando puede deshacerse.
        /// </summary>
        bool CanUndo();
    }

    /// <summary>
    /// Invocador de comandos. Permite ejecutar, deshacer y rehacer comandos.
    /// </summary>
    public interface ICommandInvoker
    {
        /// <summary>
        /// Ejecuta un comando.
        /// </summary>
        void Execute(ICommand command);
        
        /// <summary>
        /// Ejecuta un comando asíncrono.
        /// </summary>
        Task ExecuteAsync(IAsyncCommand command);
        
        /// <summary>
        /// Deshace el último comando ejecutado.
        /// </summary>
        void Undo();
        
        /// <summary>
        /// Rehace el último comando deshecho.
        /// </summary>
        void Redo();
        
        /// <summary>
        /// Indica si se puede deshacer.
        /// </summary>
        bool CanUndo();
        
        /// <summary>
        /// Indica si se puede rehacer.
        /// </summary>
        bool CanRedo();
        
        /// <summary>
        /// Limpia el historial de comandos.
        /// </summary>
        void ClearHistory();
    }
}
