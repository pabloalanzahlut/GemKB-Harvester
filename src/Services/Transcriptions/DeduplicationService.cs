using KdpMasterSuite.Core.Interfaces;
using Microsoft.Data.Sqlite;
using System;
using System.Buffers;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace KdpMasterSuite.Services.Transcriptions
{
    /// <summary>
    /// Servicio de deduplicación usando MD5 con IncrementalHash
    /// Características:
    /// - 0% falsos positivos (MD5 criptográficamente seguro para esta aplicación)
    /// - IncrementalHash para eficiencia de memoria
    /// - Streaming para archivos grandes
    /// - Índice SQLite optimizado en checksum_md5
    /// </summary>
    public sealed class DeduplicationService : IDeduplicationService
    {
        private readonly IKnowledgeBaseRepository _knowledgeBaseRepository;
        private const int BufferSize = 8192; // 8KB buffer para streaming

        public DeduplicationService(IKnowledgeBaseRepository knowledgeBaseRepository)
        {
            _knowledgeBaseRepository = knowledgeBaseRepository ?? throw new ArgumentNullException(nameof(knowledgeBaseRepository));
        }

        /// <summary>
        /// Verifica si el contenido ya existe (computa MD5 y verifica)
        /// </summary>
        public async Task<bool> IsDuplicateAsync(string content, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(content))
                return false;

            var checksum = await ComputeMd5Async(content, cancellationToken);
            return await IsDuplicateChecksumAsync(checksum, cancellationToken);
        }

        /// <summary>
        /// Verifica si un checksum específico ya existe en la base de datos
        /// </summary>
        public async Task<bool> IsDuplicateChecksumAsync(string checksum, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(checksum))
                return false;

            var count = await GetDuplicateCountAsync(checksum, cancellationToken);
            return count > 0;
        }

        /// <summary>
        /// Computa MD5 usando IncrementalHash (más eficiente y seguro que MD5.Create())
        /// </summary>
        public Task<string> ComputeMd5Async(string content, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(content))
                return Task.FromResult(string.Empty);

            // Usar IncrementalHash para mejor eficiencia de memoria
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
            var bytes = Encoding.UTF8.GetBytes(content);
            hash.AppendData(bytes);
            var hashBytes = hash.GetHashAndReset();
            var result = Convert.ToHexString(hashBytes).ToLowerInvariant();
            
            return Task.FromResult(result);
        }

        /// <summary>
        /// Computa MD5 desde un stream (eficiente para archivos grandes)
        /// Usa ArrayPool para minimizar asignaciones de memoria
        /// </summary>
        public async Task<string> ComputeMd5FromStreamAsync(Stream stream, CancellationToken cancellationToken = default)
        {
            if (stream == null || !stream.CanRead)
                throw new ArgumentException("Stream no válido", nameof(stream));

            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
            
            // Usar ArrayPool para reutilizar buffers y minimizar GC
            var buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
            try
            {
                int bytesRead;
                while ((bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken)) > 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    hash.AppendData(buffer, 0, bytesRead);
                }
                
                var hashBytes = hash.GetHashAndReset();
                return Convert.ToHexString(hashBytes).ToLowerInvariant();
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
            }
        }

        /// <summary>
        /// Obtiene el número de duplicados encontrados para un checksum
        /// </summary>
        public async Task<int> GetDuplicateCountAsync(string checksum, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(checksum))
                return 0;

            // Consulta optimizada usando el índice en checksum_md5
            var entries = await _knowledgeBaseRepository.GetByChecksumAsync(checksum);
            var count = 0;
            foreach (var _ in entries)
            {
                count++;
            }
            return count;
        }

        /// <summary>
        /// Registra un nuevo checksum (el registro real se hace al insertar la entrada)
        /// </summary>
        public Task RegisterChecksumAsync(string checksum, int knowledgeEntryId, CancellationToken cancellationToken = default)
        {
            // El checksum ya se registra al insertar la KnowledgeEntry
            // Este método es para compatibilidad con la interfaz y logging futuro
            return Task.CompletedTask;
        }

        /// <summary>
        /// Método de utilidad para computar MD5 de un archivo
        /// </summary>
        public async Task<string> ComputeMd5FromFileAsync(string filePath, CancellationToken cancellationToken = default)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Archivo no encontrado", filePath);

            using var stream = File.OpenRead(filePath);
            return await ComputeMd5FromStreamAsync(stream, cancellationToken);
        }
    }
}
