using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using FinanzasPersonal.Core.Models;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    /// <summary>
    /// Interfaz base para el patrón Repository - Enterprise Pattern
    /// Provee operaciones CRUD genéricas con soporte para consultas específicas
    /// </summary>
    /// <typeparam name="T">Tipo de entidad</typeparam>
    public interface IRepository<T> where T : class
    {
        /// <summary>
        /// Obtiene una entidad por su ID
        /// </summary>
        Task<T?> GetByIdAsync(int id);

        /// <summary>
        /// Obtiene una entidad por su ID (object para compatibilidad)
        /// </summary>
        Task<T?> GetByIdAsync(object id);

        /// <summary>
        /// Obtiene todas las entidades
        /// </summary>
        Task<IEnumerable<T>> GetAllAsync();

        /// <summary>
        /// Busca entidades por expresión lambda
        /// </summary>
        Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate);

        /// <summary>
        /// Busca una única entidad por expresión lambda
        /// </summary>
        Task<T?> FindSingleAsync(Expression<Func<T, bool>> predicate);

        /// <summary>
        /// Busca una única entidad por expresión lambda (método legacy)
        /// </summary>
        Task<T?> SingleOrDefaultAsync(Expression<Func<T, bool>> predicate);

        /// <summary>
        /// Agrega una nueva entidad
        /// </summary>
        Task<T> AddAsync(T entity);

        /// <summary>
        /// Agrega múltiples entidades
        /// </summary>
        Task<IEnumerable<T>> AddRangeAsync(IEnumerable<T> entities);

        /// <summary>
        /// Actualiza una entidad existente
        /// </summary>
        Task<T> UpdateAsync(T entity);

        /// <summary>
        /// Actualiza una entidad existente (método legacy)
        /// </summary>
        Task Update(T entity);

        /// <summary>
        /// Actualiza múltiples entidades (método legacy)
        /// </summary>
        Task UpdateRange(IEnumerable<T> entities);

        /// <summary>
        /// Elimina una entidad
        /// </summary>
        Task<bool> DeleteAsync(int id);

        /// <summary>
        /// Elimina una entidad (método legacy)
        /// </summary>
        Task Remove(T entity);

        /// <summary>
        /// Elimina múltiples entidades
        /// </summary>
        Task<bool> DeleteRangeAsync(IEnumerable<T> entities);

        /// <summary>
        /// Elimina múltiples entidades (método legacy)
        /// </summary>
        Task RemoveRange(IEnumerable<T> entities);

        /// <summary>
        /// Cuenta todas las entidades
        /// </summary>
        Task<int> CountAsync();

        /// <summary>
        /// Cuenta entidades que cumplan con el predicado
        /// </summary>
        Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null);

        /// <summary>
        /// Verifica si existe al menos una entidad que cumpla el predicado
        /// </summary>
        Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate);

        /// <summary>
        /// Obtiene entidades con paginación
        /// </summary>
        Task<PagedResult<T>> GetPagedAsync(int page, int pageSize, Expression<Func<T, bool>>? predicate = null);
    }

    /// <summary>
    /// Interfaz base para todas las entidades del sistema
    /// </summary>
    public interface IEntity
    {
        int Id { get; set; }
        DateTime CreatedAt { get; set; }
        DateTime? UpdatedAt { get; set; }
        bool IsDeleted { get; set; }
    }
}