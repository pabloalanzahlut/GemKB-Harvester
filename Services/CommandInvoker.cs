using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FinanzasPersonal.Core.Patterns.Command;

namespace FinanzasPersonal.Services
{
    /// <summary>
    /// Implementación del invocador de comandos.
    /// Mantiene un historial de comandos y permite Undo/Redo.
    /// </summary>
    public class CommandInvoker : ICommandInvoker
    {
        private readonly Stack<IUndoableCommand> _undoStack = new();
        private readonly Stack<IUndoableCommand> _redoStack = new();
        private readonly int _maxHistorySize;
        private readonly object _lock = new();

        public CommandInvoker(int maxHistorySize = 50)
        {
            _maxHistorySize = maxHistorySize;
        }

        /// <summary>
        /// Evento que se dispara cuando cambia el estado de Undo/Redo.
        /// </summary>
        public event EventHandler? HistoryChanged;

        public void Execute(ICommand command)
        {
            if (!command.CanExecute())
            {
                throw new InvalidOperationException("Command cannot be executed.");
            }

            command.Execute();

            // Si es undoable, agregar al stack
            if (command is IUndoableCommand undoable)
            {
                lock (_lock)
                {
                    _undoStack.Push(undoable);
                    _redoStack.Clear(); // Clear redo stack on new command
                    TrimHistory();
                }
                
                OnHistoryChanged();
            }
        }

        public async Task ExecuteAsync(IAsyncCommand command)
        {
            if (!command.CanExecute())
            {
                throw new InvalidOperationException("Command cannot be executed.");
            }

            await command.ExecuteAsync();
            OnHistoryChanged();
        }

        public void Undo()
        {
            lock (_lock)
            {
                if (_undoStack.Count == 0)
                {
                    return;
                }

                var command = _undoStack.Pop();
                
                if (command.CanUndo())
                {
                    command.Undo();
                    _redoStack.Push(command);
                }
            }
            
            OnHistoryChanged();
        }

        public void Redo()
        {
            lock (_lock)
            {
                if (_redoStack.Count == 0)
                {
                    return;
                }

                var command = _redoStack.Pop();
                command.Execute();
                _undoStack.Push(command);
            }
            
            OnHistoryChanged();
        }

        public bool CanUndo()
        {
            lock (_lock)
            {
                return _undoStack.Count > 0 && _undoStack.Peek().CanUndo();
            }
        }

        public bool CanRedo()
        {
            lock (_lock)
            {
                return _redoStack.Count > 0;
            }
        }

        public void ClearHistory()
        {
            lock (_lock)
            {
                _undoStack.Clear();
                _redoStack.Clear();
            }
            
            OnHistoryChanged();
        }

        /// <summary>
        /// Obtiene la cantidad de comandos en el historial de undo.
        /// </summary>
        public int UndoCount
        {
            get
            {
                lock (_lock)
                {
                    return _undoStack.Count;
                }
            }
        }

        /// <summary>
        /// Obtiene la cantidad de comandos en el historial de redo.
        /// </summary>
        public int RedoCount
        {
            get
            {
                lock (_lock)
                {
                    return _redoStack.Count;
                }
            }
        }

        private void TrimHistory()
        {
            // Mantener el historial dentro del límite máximo
            while (_undoStack.Count > _maxHistorySize)
            {
                // Convertir a array temporal para remover el más antiguo
                var temp = _undoStack.ToArray();
                _undoStack.Clear();
                foreach (var cmd in temp.Take(_maxHistorySize))
                {
                    _undoStack.Push(cmd);
                }
            }
        }

        private void OnHistoryChanged()
        {
            HistoryChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
