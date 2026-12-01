using KdpMasterSuite.Core.Interfaces;
using KdpMasterSuite.Core.Models;
using KdpMasterSuite.Data;
using Microsoft.Data.Sqlite;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;

namespace KdpMasterSuite.Data.Repositories
{
    public class KnowledgeBaseRepository : IKnowledgeBaseRepository
    {
        private readonly SqliteDbContext _dbContext;

        public KnowledgeBaseRepository(SqliteDbContext dbContext)
        {
            _dbContext = dbContext;
            _dbContext.EnsureSchema();
        }

        public async Task<int> InsertAsync(KnowledgeEntry entry)
        {
            using var connection = _dbContext.GetConnection();
            using var command = connection.CreateCommand();
            
            command.CommandText = @"
                INSERT INTO knowledge_base (project_id, video_id, content_type, content, checksum_md5, module_metadata, updated_at)
                VALUES ($projectId, $videoId, $contentType, $content, $checksum, $metadata, $updatedAt);
                SELECT last_insert_rowid();
            ";
            
            command.Parameters.AddWithValue("$projectId", entry.ProjectId ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("$videoId", entry.VideoId ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("$contentType", entry.ContentType);
            command.Parameters.AddWithValue("$content", entry.Content);
            command.Parameters.AddWithValue("$checksum", entry.ChecksumMd5 ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("$metadata", entry.ModuleMetadataJson ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("$updatedAt", DateTime.UtcNow.ToString("O"));

            var result = await Task.Run(() => command.ExecuteScalar());
            return Convert.ToInt32(result);
        }

        public async Task<KnowledgeEntry?> GetByIdAsync(int id)
        {
            using var connection = _dbContext.GetConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM knowledge_base WHERE id = $id";
            command.Parameters.AddWithValue("$id", id);

            using var reader = await Task.Run(() => command.ExecuteReader());
            if (await Task.Run(() => reader.Read()))
            {
                return MapEntry(reader);
            }
            return null;
        }

        public async Task<IEnumerable<KnowledgeEntry>> GetByVideoIdAsync(int videoId)
        {
            var results = new List<KnowledgeEntry>();
            using var connection = _dbContext.GetConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM knowledge_base WHERE video_id = $videoId";
            command.Parameters.AddWithValue("$videoId", videoId);

            using var reader = await Task.Run(() => command.ExecuteReader());
            while (await Task.Run(() => reader.Read()))
            {
                results.Add(MapEntry(reader));
            }
            return results;
        }

        public async Task<IEnumerable<KnowledgeEntry>> GetByChecksumAsync(string checksum)
        {
            var results = new List<KnowledgeEntry>();
            using var connection = _dbContext.GetConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM knowledge_base WHERE checksum_md5 = $checksum";
            command.Parameters.AddWithValue("$checksum", checksum);

            using var reader = await Task.Run(() => command.ExecuteReader());
            while (await Task.Run(() => reader.Read()))
            {
                results.Add(MapEntry(reader));
            }
            return results;
        }

        public async Task<bool> ExistsByChecksumAsync(string checksum)
        {
            using var connection = _dbContext.GetConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(1) FROM knowledge_base WHERE checksum_md5 = $checksum";
            command.Parameters.AddWithValue("$checksum", checksum);

            var result = await Task.Run(() => command.ExecuteScalar());
            return Convert.ToInt32(result) > 0;
        }

        public async Task<IEnumerable<KnowledgeEntry>> GetAllModulesAsync()
        {
            var results = new List<KnowledgeEntry>();
            using var connection = _dbContext.GetConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM knowledge_base WHERE content_type = 'module'";

            using var reader = await Task.Run(() => command.ExecuteReader());
            while (await Task.Run(() => reader.Read()))
            {
                results.Add(MapEntry(reader));
            }
            return results;
        }

        private KnowledgeEntry MapEntry(SqliteDataReader reader)
        {
            return new KnowledgeEntry
            {
                Id = reader.GetInt32(0),
                ProjectId = reader.IsDBNull(1) ? null : reader.GetInt32(1),
                VideoId = reader.IsDBNull(2) ? null : reader.GetInt32(2),
                ContentType = reader.GetString(3),
                Content = reader.GetString(4),
                ChecksumMd5 = reader.IsDBNull(5) ? null : reader.GetString(5),
                ModuleMetadataJson = reader.IsDBNull(6) ? null : reader.GetString(6),
                CreatedAt = DateTime.Parse(reader.GetString(7)),
                UpdatedAt = DateTime.Parse(reader.GetString(8))
            };
        }
    }

    public class TranscriptionRepository : ITranscriptionRepository
    {
        private readonly SqliteDbContext _dbContext;

        public TranscriptionRepository(SqliteDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IEnumerable<KnowledgeEntry>> GetTranscriptionsByVideoAsync(int videoId)
        {
            var results = new List<KnowledgeEntry>();
            using var connection = _dbContext.GetConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM knowledge_base WHERE video_id = $videoId AND content_type = 'transcription'";
            command.Parameters.AddWithValue("$videoId", videoId);

            using var reader = await Task.Run(() => command.ExecuteReader());
            while (await Task.Run(() => reader.Read()))
            {
                results.Add(MapEntry(reader));
            }
            return results;
        }

        public async Task<int> InsertTranscriptionAsync(int videoId, int? projectId, string content, string checksum)
        {
            using var connection = _dbContext.GetConnection();
            using var command = connection.CreateCommand();
            
            command.CommandText = @"
                INSERT INTO knowledge_base (project_id, video_id, content_type, content, checksum_md5, updated_at)
                VALUES ($projectId, $videoId, 'transcription', $content, $checksum, $updatedAt);
                SELECT last_insert_rowid();
            ";
            
            command.Parameters.AddWithValue("$projectId", projectId ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("$videoId", videoId);
            command.Parameters.AddWithValue("$content", content);
            command.Parameters.AddWithValue("$checksum", checksum);
            command.Parameters.AddWithValue("$updatedAt", DateTime.UtcNow.ToString("O"));

            var result = await Task.Run(() => command.ExecuteScalar());
            return Convert.ToInt32(result);
        }

        private KnowledgeEntry MapEntry(SqliteDataReader reader)
        {
            return new KnowledgeEntry
            {
                Id = reader.GetInt32(0),
                ProjectId = reader.IsDBNull(1) ? null : reader.GetInt32(1),
                VideoId = reader.IsDBNull(2) ? null : reader.GetInt32(2),
                ContentType = reader.GetString(3),
                Content = reader.GetString(4),
                ChecksumMd5 = reader.IsDBNull(5) ? null : reader.GetString(5),
                ModuleMetadataJson = reader.IsDBNull(6) ? null : reader.GetString(6),
                CreatedAt = DateTime.Parse(reader.GetString(7)),
                UpdatedAt = DateTime.Parse(reader.GetString(8))
            };
        }
    }
}
