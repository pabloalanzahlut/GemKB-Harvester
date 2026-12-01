using System;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    /// <summary>
    /// Interfaz para el patrón Unit of Work - Enterprise Pattern
    /// Mantiene el control transaccional y coordina múltiples repositories
    /// </summary>
    public interface IUnitOfWork : IDisposable
    {
        /// <summary>
        /// Repositorio de transacciones financieras
        /// </summary>
        IRepository<Transaction> Transactions { get; }

        /// <summary>
        /// Repositorio de archivos de contexto
        /// </summary>
        IRepository<ContextFile> ContextFiles { get; }

        /// <summary>
        /// Repositorio de auditoría
        /// </summary>
        IRepository<AuditLogEntry> AuditLogs { get; }

        /// <summary>
        /// Repositorio de usuarios (para RBAC)
        /// </summary>
        IRepository<User> Users { get; }

        /// <summary>
        /// Repositorio de roles (para RBAC)
        /// </summary>
        IRepository<Role> Roles { get; }

        /// <summary>
        /// Repositorio de respaldos
        /// </summary>
        IRepository<BackupRecord> Backups { get; }

        /// <summary>
        /// Guarda todos los cambios en la base de datos
        /// </summary>
        Task<int> SaveChangesAsync();

        /// <summary>
        /// Inicia una transacción explícita
        /// </summary>
        Task<ITransaction> BeginTransactionAsync();

        /// <summary>
        /// Commit de todos los cambios
        /// </summary>
        Task CommitAsync();

        /// <summary>
        /// Rollback de todos los cambios
        /// </summary>
        Task RollbackAsync();

        /// <summary>
        /// Indica si hay cambios pendientes
        /// </summary>
        bool HasChanges { get; }
    }

    /// <summary>
    /// Interfaz para transacciones explícitas
    /// </summary>
    public interface ITransaction : IDisposable
    {
        Task CommitAsync();
        Task RollbackAsync();
    }
}
