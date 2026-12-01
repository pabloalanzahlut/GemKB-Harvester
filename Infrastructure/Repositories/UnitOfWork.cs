using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Storage;
using FinanzasPersonal.Core.Interfaces;
using FinanzasPersonal.Data;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Infrastructure.Repositories
{
    /// <summary>
    /// Implementación del patrón Unit of Work - Enterprise Pattern
    /// Coordina múltiples repositories y gestiona transacciones
    /// </summary>
    public class UnitOfWork : IUnitOfWork
    {
        private readonly FinanzasDbContext _context;
        private IDbContextTransaction? _transaction;
        private bool _disposed;

        // Repositories
        private IRepository<Transaction>? _transactions;
        private IRepository<ContextFile>? _contextFiles;
        private IRepository<AuditLogEntry>? _auditLogs;
        private IRepository<User>? _users;
        private IRepository<Role>? _roles;
        private IRepository<BackupRecord>? _backups;

        public UnitOfWork(FinanzasDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public IRepository<Transaction> Transactions =>
            _transactions ??= new Repository<Transaction>(_context);

        public IRepository<ContextFile> ContextFiles =>
            _contextFiles ??= new Repository<ContextFile>(_context);

        public IRepository<AuditLogEntry> AuditLogs =>
            _auditLogs ??= new Repository<AuditLogEntry>(_context);

        public IRepository<User> Users =>
            _users ??= new Repository<User>(_context);

        public IRepository<Role> Roles =>
            _roles ??= new Repository<Role>(_context);

        public IRepository<BackupRecord> Backups =>
            _backups ??= new Repository<BackupRecord>(_context);

        public bool HasChanges => _context.ChangeTracker.HasChanges();

        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public async Task<ITransaction> BeginTransactionAsync()
        {
            if (_transaction != null)
                throw new InvalidOperationException("Ya existe una transacción activa");

            _transaction = await _context.Database.BeginTransactionAsync();
            return new DbTransactionWrapper(_transaction);
        }

        public async Task CommitAsync()
        {
            if (_transaction == null)
                throw new InvalidOperationException("No hay transacción activa");

            try
            {
                await _context.SaveChangesAsync();
                await _transaction.CommitAsync();
            }
            catch
            {
                await _transaction.RollbackAsync();
                throw;
            }
            finally
            {
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        public async Task RollbackAsync()
        {
            if (_transaction == null)
                throw new InvalidOperationException("No hay transacción activa");

            await _transaction.RollbackAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    _transaction?.Dispose();
                    _context.Dispose();
                }
                _disposed = true;
            }
        }

        /// <summary>
        /// Wrapper para transacciones de Entity Framework
        /// </summary>
        private class DbTransactionWrapper : ITransaction
        {
            private readonly IDbContextTransaction _transaction;

            public DbTransactionWrapper(IDbContextTransaction transaction)
            {
                _transaction = transaction;
            }

            public Task CommitAsync()
            {
                return _transaction.CommitAsync();
            }

            public Task RollbackAsync()
            {
                return _transaction.RollbackAsync();
            }

            public void Dispose()
            {
                _transaction.Dispose();
            }
        }
    }
}
