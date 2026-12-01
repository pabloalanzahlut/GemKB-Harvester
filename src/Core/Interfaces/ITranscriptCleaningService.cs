using KdpMasterSuite.Core.Models.Transcriptions;
using System.Threading;
using System.Threading.Tasks;

namespace KdpMasterSuite.Core.Interfaces
{
    /// <summary>
    /// Servicio de limpieza de transcripciones con soporte Unicode NFC y métricas detalladas
    /// </summary>
    public interface ITranscriptCleaningService
    {
        /// <summary>
        /// Limpia el contenido de una transcripción
        /// </summary>
        /// <param name="content">Contenido a limpiar</param>
        /// <param name="config">Configuración opcional</param>
        /// <param name="cancellationToken">Token de cancelación</param>
        /// <returns>Resultado de la limpieza con métricas</returns>
        Task<CleaningResult> CleanAsync(
            string content, 
            CleaningConfiguration? config = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Lee y detecta el tipo de archivo de transcripción
        /// </summary>
        /// <param name="filePath">Ruta al archivo</param>
        /// <param name="cancellationToken">Token de cancelación</param>
        /// <returns>Información del archivo detectado</returns>
        Task<TranscriptFileInfo> ReadFileAsync(
            string filePath, 
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Limpia un archivo completo
        /// </summary>
        /// <param name="filePath">Ruta al archivo</param>
        /// <param name="config">Configuración opcional</param>
        /// <param name="cancellationToken">Token de cancelación</param>
        /// <returns>Resultado de la limpieza</returns>
        Task<CleaningResult> CleanFileAsync(
            string filePath,
            CleaningConfiguration? config = null,
            CancellationToken cancellationToken = default);
    }
}
