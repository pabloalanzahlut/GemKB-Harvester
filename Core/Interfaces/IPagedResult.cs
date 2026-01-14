using System.Collections.Generic;

namespace FinanzasPersonal.Core.Interfaces
{
    /// <summary>
    /// Representa un resultado paginado de una consulta
    /// </summary>
    public interface IPagedResult<T>
    {
        /// <summary>
        /// Elementos de la página actual
        /// </summary>
        IEnumerable<T> Items { get; }
        
        /// <summary>
        /// Número de página actual (1-indexed)
        /// </summary>
        int PageNumber { get; }
        
        /// <summary>
        /// Tamaño de página
        /// </summary>
        int PageSize { get; }
        
        /// <summary>
        /// Total de elementos en todas las páginas
        /// </summary>
        int TotalCount { get; }
        
        /// <summary>
        /// Total de páginas disponibles
        /// </summary>
        int TotalPages { get; }
        
        /// <summary>
        /// Indica si hay una página anterior
        /// </summary>
        bool HasPreviousPage { get; }
        
        /// <summary>
        /// Indica si hay una página siguiente
        /// </summary>
        bool HasNextPage { get; }
    }
}
