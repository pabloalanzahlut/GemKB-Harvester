using KdpMasterSuite.Core.Models;
using KdpMasterSuite.Data;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace KdpMasterSuite.Services.Search
{
    /// <summary>
    /// Servicio de búsqueda semántica usando FTS5 de SQLite
    /// - Índice full-text para contenido de módulos
    /// - Búsqueda por palabras clave, frases y operadores booleanos
    /// - Ranking por relevancia
    /// - Soporta búsqueda en español e inglés
    /// </summary>
    public sealed class SemanticSearchService : IDisposable
    {
        private readonly SqliteDbContext _dbContext;
        private readonly ILogger<SemanticSearchService> _logger;

        public SemanticSearchService(SqliteDbContext dbContext, ILogger<SemanticSearchService> logger)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            InitializeFtsIndexAsync().GetAwaiter().GetResult();
        }

        /// <summary>
        /// Inicializa el índice FTS5 en SQLite
        /// </summary>
        private async Task InitializeFtsIndexAsync()
        {
            try
            {
                using var connection = _dbContext.GetConnection();
                using var command = connection.CreateCommand();
                
                // Crear tabla virtual FTS5
                command.CommandText = @"
                    -- Crear tabla FTS5 virtual para búsqueda full-text
                    CREATE VIRTUAL TABLE IF NOT EXISTS knowledge_fts USING fts5(
                        content,
                        title,
                        keywords,
                        content_type UNINDEXED,
                        entry_id UNINDEXED,
                        tokenize='porter unicode61'
                    );
                    
                    -- Tabla para mantener sincronización
                    CREATE TABLE IF NOT EXISTS fts_sync_status (
                        last_sync TEXT,
                        total_indexed INTEGER DEFAULT 0
                    );
                    
                    -- Trigger para mantener FTS sincronizado en inserts
                    CREATE TRIGGER IF NOT EXISTS kb_insert_fts AFTER INSERT ON knowledge_base
                    WHEN NEW.content_type = 'module'
                    BEGIN
                        INSERT INTO knowledge_fts(content, title, keywords, content_type, entry_id)
                        SELECT 
                            NEW.content,
                            COALESCE(json_extract(NEW.module_metadata, '$.title'), ''),
                            COALESCE(json_extract(NEW.module_metadata, '$.keywords'), ''),
                            NEW.content_type,
                            NEW.id;
                    END;
                    
                    -- Trigger para mantener FTS sincronizado en updates
                    CREATE TRIGGER IF NOT EXISTS kb_update_fts AFTER UPDATE ON knowledge_base
                    WHEN NEW.content_type = 'module'
                    BEGIN
                        DELETE FROM knowledge_fts WHERE entry_id = OLD.id;
                        INSERT INTO knowledge_fts(content, title, keywords, content_type, entry_id)
                        SELECT 
                            NEW.content,
                            COALESCE(json_extract(NEW.module_metadata, '$.title'), ''),
                            COALESCE(json_extract(NEW.module_metadata, '$.keywords'), ''),
                            NEW.content_type,
                            NEW.id;
                    END;
                    
                    -- Trigger para mantener FTS sincronizado en deletes
                    CREATE TRIGGER IF NOT EXISTS kb_delete_fts AFTER DELETE ON knowledge_base
                    BEGIN
                        DELETE FROM knowledge_fts WHERE entry_id = OLD.id;
                    END;
                ";
                
                await Task.Run(() => command.ExecuteNonQuery());
                _logger.LogInformation("Índice FTS5 inicializado correctamente");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inicializando índice FTS5");
                throw;
            }
        }

        /// <summary>
        /// Realiza búsqueda semántica con ranking por relevancia
        /// </summary>
        public async Task<List<SearchResult>> SearchAsync(
            string query, 
            SearchOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            options ??= new SearchOptions();
            
            if (string.IsNullOrWhiteSpace(query))
                return new List<SearchResult>();

            try
            {
                // Normalizar y preparar query para FTS
                var ftsQuery = NormalizeFtsQuery(query);
                
                using var connection = _dbContext.GetConnection();
                using var command = connection.CreateCommand();
                
                // Query con ranking por relevancia (bm25)
                command.CommandText = @"
                    SELECT 
                        fts.entry_id,
                        fts.content,
                        fts.title,
                        fts.keywords,
                        fts.content_type,
                        kb.project_id,
                        kb.video_id,
                        kb.checksum_md5,
                        kb.module_metadata,
                        kb.created_at,
                        bm25(knowledge_fts, 1.0, 0.5, 2.0) as relevance_score
                    FROM knowledge_fts fts
                    JOIN knowledge_base kb ON fts.entry_id = kb.id
                    WHERE knowledge_fts MATCH $query
                    ORDER BY relevance_score ASC
                    LIMIT $limit OFFSET $offset;
                ";
                
                command.Parameters.AddWithValue("$query", ftsQuery);
                command.Parameters.AddWithValue("$limit", options.MaxResults);
                command.Parameters.AddWithValue("$offset", options.Offset);
                
                var results = new List<SearchResult>();
                
                using var reader = await Task.Run(() => command.ExecuteReader(), cancellationToken);
                while (await Task.Run(() => reader.Read(), cancellationToken))
                {
                    results.Add(MapSearchResult(reader));
                }
                
                _logger.LogInformation("Búsqueda FTS completada: '{Query}' → {Count} resultados", 
                    query, results.Count);
                
                return results;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en búsqueda FTS: {Query}", query);
                return new List<SearchResult>();
            }
        }

        /// <summary>
        /// Búsqueda avanzada con filtros
        /// </summary>
        public async Task<List<SearchResult>> SearchAdvancedAsync(
            SearchAdvancedRequest request,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var ftsQuery = NormalizeFtsQuery(request.Query);
                
                using var connection = _dbContext.GetConnection();
                using var command = connection.CreateCommand();
                
                var whereClauses = new List<string> { "knowledge_fts MATCH $query" };
                
                if (request.ProjectId.HasValue)
                    whereClauses.Add("kb.project_id = $projectId");
                
                if (request.VideoId.HasValue)
                    whereClauses.Add("kb.video_id = $videoId");
                
                if (request.DateFrom.HasValue)
                    whereClauses.Add("kb.created_at >= $dateFrom");
                
                if (request.DateTo.HasValue)
                    whereClauses.Add("kb.created_at <= $dateTo");
                
                var whereClause = string.Join(" AND ", whereClauses);
                
                command.CommandText = $@"
                    SELECT 
                        fts.entry_id,
                        fts.content,
                        fts.title,
                        fts.keywords,
                        fts.content_type,
                        kb.project_id,
                        kb.video_id,
                        kb.checksum_md5,
                        kb.module_metadata,
                        kb.created_at,
                        bm25(knowledge_fts, 1.0, 0.5, 2.0) as relevance_score
                    FROM knowledge_fts fts
                    JOIN knowledge_base kb ON fts.entry_id = kb.id
                    WHERE {whereClause}
                    ORDER BY relevance_score ASC
                    LIMIT $limit OFFSET $offset;
                ";
                
                command.Parameters.AddWithValue("$query", ftsQuery);
                command.Parameters.AddWithValue("$limit", request.MaxResults);
                command.Parameters.AddWithValue("$offset", request.Offset);
                
                if (request.ProjectId.HasValue)
                    command.Parameters.AddWithValue("$projectId", request.ProjectId.Value);
                
                if (request.VideoId.HasValue)
                    command.Parameters.AddWithValue("$videoId", request.VideoId.Value);
                
                if (request.DateFrom.HasValue)
                    command.Parameters.AddWithValue("$dateFrom", request.DateFrom.Value.ToString("O"));
                
                if (request.DateTo.HasValue)
                    command.Parameters.AddWithValue("$dateTo", request.DateTo.Value.ToString("O"));
                
                var results = new List<SearchResult>();
                
                using var reader = await Task.Run(() => command.ExecuteReader(), cancellationToken);
                while (await Task.Run(() => reader.Read(), cancellationToken))
                {
                    results.Add(MapSearchResult(reader));
                }
                
                return results;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en búsqueda avanzada");
                return new List<SearchResult>();
            }
        }

        /// <summary>
        /// Búsqueda por keywords específicas
        /// </summary>
        public async Task<List<SearchResult>> SearchByKeywordsAsync(
            IEnumerable<string> keywords,
            SearchOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            options ??= new SearchOptions();
            
            if (!keywords.Any())
                return new List<SearchResult>();
            
            // Construir query: keyword1 OR keyword2 OR ...
            var query = string.Join(" OR ", keywords.Select(k => $"\"{k}\""));
            return await SearchAsync(query, options, cancellationToken);
        }

        /// <summary>
        /// Reconstruye el índice FTS completamente
        /// </summary>
        public async Task<int> RebuildIndexAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                using var connection = _dbContext.GetConnection();
                
                // Limpiar índice existente
                using (var deleteCmd = connection.CreateCommand())
                {
                    deleteCmd.CommandText = "DELETE FROM knowledge_fts;";
                    await Task.Run(() => deleteCmd.ExecuteNonQuery(), cancellationToken);
                }
                
                // Reconstruir desde knowledge_base
                using (var insertCmd = connection.CreateCommand())
                {
                    insertCmd.CommandText = @"
                        INSERT INTO knowledge_fts(content, title, keywords, content_type, entry_id)
                        SELECT 
                            kb.content,
                            COALESCE(json_extract(kb.module_metadata, '$.title'), ''),
                            COALESCE(json_extract(kb.module_metadata, '$.keywords'), ''),
                            kb.content_type,
                            kb.id
                        FROM knowledge_base kb
                        WHERE kb.content_type = 'module';
                    ";
                    
                    var affected = await Task.Run(() => insertCmd.ExecuteNonQuery(), cancellationToken);
                    
                    // Optimizar índice
                    using var optimizeCmd = connection.CreateCommand();
                    optimizeCmd.CommandText = "INSERT INTO knowledge_fts(knowledge_fts) VALUES('optimize');";
                    await Task.Run(() => optimizeCmd.ExecuteNonQuery(), cancellationToken);
                    
                    _logger.LogInformation("Índice FTS reconstruido: {Count} entradas indexadas", affected);
                    return affected;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reconstruyendo índice FTS");
                throw;
            }
        }

        /// <summary>
        /// Obtiene sugerencias de búsqueda basadas en texto parcial
        /// </summary>
        public async Task<List<string>> GetSuggestionsAsync(
            string partialQuery, 
            int maxSuggestions = 5,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(partialQuery) || partialQuery.Length < 3)
                return new List<string>();

            try
            {
                using var connection = _dbContext.GetConnection();
                using var command = connection.CreateCommand();
                
                command.CommandText = @"
                    SELECT DISTINCT snippet(knowledge_fts, 0, '', '', '', 30) as suggestion
                    FROM knowledge_fts
                    WHERE knowledge_fts MATCH $query || '*'
                    LIMIT $limit;
                ";
                
                command.Parameters.AddWithValue("$query", partialQuery);
                command.Parameters.AddWithValue("$limit", maxSuggestions);
                
                var suggestions = new List<string>();
                
                using var reader = await Task.Run(() => command.ExecuteReader(), cancellationToken);
                while (await Task.Run(() => reader.Read(), cancellationToken))
                {
                    var suggestion = reader.GetString(0);
                    if (!string.IsNullOrWhiteSpace(suggestion))
                        suggestions.Add(suggestion);
                }
                
                return suggestions;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error obteniendo sugerencias");
                return new List<string>();
            }
        }

        /// <summary>
        /// Obtiene estadísticas del índice FTS
        /// </summary>
        public async Task<FtsStatistics> GetStatisticsAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                using var connection = _dbContext.GetConnection();
                
                using var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT 
                        (SELECT COUNT(*) FROM knowledge_fts) as total_indexed,
                        (SELECT COUNT(*) FROM knowledge_base WHERE content_type = 'module') as total_modules;
                ";
                
                using var reader = await Task.Run(() => command.ExecuteReader(), cancellationToken);
                if (await Task.Run(() => reader.Read(), cancellationToken))
                {
                    return new FtsStatistics
                    {
                        TotalIndexed = reader.GetInt32(0),
                        TotalModules = reader.GetInt32(1),
                        IsHealthy = !reader.IsDBNull(0)
                    };
                }
                
                return new FtsStatistics();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error obteniendo estadísticas FTS");
                return new FtsStatistics { IsHealthy = false };
            }
        }

        /// <summary>
        /// Normaliza query para FTS5
        /// </summary>
        private string NormalizeFtsQuery(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return "";
            
            // Eliminar caracteres especiales peligrosos
            var normalized = query
                .Replace("'", "")  // Eliminar comillas simples
                .Replace("\"", "") // Eliminar comillas dobles
                .Replace(";", "")  // Eliminar punto y coma
                .Trim();
            
            // Si contiene operadores booleanos (AND, OR, NOT), mantenerlos
            var upperQuery = normalized.ToUpperInvariant();
            if (upperQuery.Contains(" AND ") || upperQuery.Contains(" OR ") || upperQuery.Contains(" NOT "))
                return normalized;
            
            // Si son múltiples palabras, buscar como frase
            var words = normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length > 1 && !normalized.Contains("*"))
            {
                // Buscar como frase exacta
                return $"\"{normalized}\"";
            }
            
            return normalized;
        }

        private SearchResult MapSearchResult(SqliteDataReader reader)
        {
            return new SearchResult
            {
                EntryId = reader.GetInt32(0),
                Content = reader.GetString(1),
                Title = reader.IsDBNull(2) ? null : reader.GetString(2),
                Keywords = reader.IsDBNull(3) ? null : reader.GetString(3),
                ContentType = reader.GetString(4),
                ProjectId = reader.IsDBNull(5) ? null : reader.GetInt32(5),
                VideoId = reader.IsDBNull(6) ? null : reader.GetInt32(6),
                ChecksumMd5 = reader.IsDBNull(7) ? null : reader.GetString(7),
                ModuleMetadataJson = reader.IsDBNull(8) ? null : reader.GetString(8),
                CreatedAt = DateTime.Parse(reader.GetString(9)),
                RelevanceScore = reader.IsDBNull(10) ? 0 : reader.GetDouble(10)
            };
        }

        public void Dispose()
        {
            // Cleanup si es necesario
        }
    }

    /// <summary>
    /// Opciones de búsqueda
    /// </summary>
    public sealed record SearchOptions
    {
        public int MaxResults { get; init; } = 20;
        public int Offset { get; init; } = 0;
        public string Language { get; init; } = "es";
    }

    /// <summary>
    /// Request de búsqueda avanzada
    /// </summary>
    public sealed record SearchAdvancedRequest
    {
        public string Query { get; init; } = string.Empty;
        public int? ProjectId { get; init; }
        public int? VideoId { get; init; }
        public DateTime? DateFrom { get; init; }
        public DateTime? DateTo { get; init; }
        public int MaxResults { get; init; } = 20;
        public int Offset { get; init; } = 0;
    }

    /// <summary>
    /// Resultado de búsqueda
    /// </summary>
    public sealed record SearchResult
    {
        public int EntryId { get; init; }
        public string Content { get; init; } = string.Empty;
        public string? Title { get; init; }
        public string? Keywords { get; init; }
        public string ContentType { get; init; } = string.Empty;
        public int? ProjectId { get; init; }
        public int? VideoId { get; init; }
        public string? ChecksumMd5 { get; init; }
        public string? ModuleMetadataJson { get; init; }
        public DateTime CreatedAt { get; init; }
        public double RelevanceScore { get; init; }
        
        /// <summary>
        /// Score normalizado 0-1
        /// </summary>
        public double NormalizedScore => Math.Max(0, Math.Min(1, 1.0 / (1.0 + RelevanceScore)));
    }

    /// <summary>
    /// Estadísticas del índice FTS
    /// </summary>
    public sealed record FtsStatistics
    {
        public int TotalIndexed { get; init; }
        public int TotalModules { get; init; }
        public bool IsHealthy { get; init; }
        public double CoveragePercentage => TotalModules > 0 
            ? (double)TotalIndexed / TotalModules * 100 
            : 0;
    }
}
