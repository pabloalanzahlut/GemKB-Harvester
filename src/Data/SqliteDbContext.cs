using Microsoft.Data.Sqlite;
using System;
using System.IO;
using Windows.Storage;

namespace KdpMasterSuite.Data
{
    public class SqliteDbContext : IDisposable
    {
        private readonly string _connectionString;
        private SqliteConnection? _connection;

        public SqliteDbContext()
        {
            var localFolder = ApplicationData.Current.LocalFolder.Path;
            var dbPath = Path.Combine(localFolder, "data", "knowledge_base.db");
            Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
            _connectionString = $"Data Source={dbPath};Mode=ReadWriteCreate;Journal Mode=WAL;";
        }

        public SqliteConnection GetConnection()
        {
            if (_connection == null || _connection.State == System.Data.ConnectionState.Closed)
            {
                _connection = new SqliteConnection(_connectionString);
                _connection.Open();
            }
            return _connection;
        }

        public void EnsureSchema()
        {
            using var connection = GetConnection();
            
            // Habilitar extensiones FTS5
            using (var enableCommand = connection.CreateCommand())
            {
                enableCommand.CommandText = @"
                    -- Habilitar FTS5 (Full Text Search)
                    PRAGMA foreign_keys = ON;
                ";
                enableCommand.ExecuteNonQuery();
            }
            
            using var command = connection.CreateCommand();
            
            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS knowledge_base (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    project_id INTEGER,
                    video_id INTEGER,
                    content_type TEXT NOT NULL,
                    content TEXT NOT NULL,
                    checksum_md5 TEXT,
                    module_metadata TEXT,
                    created_at TEXT DEFAULT CURRENT_TIMESTAMP,
                    updated_at TEXT DEFAULT CURRENT_TIMESTAMP
                );
                
                CREATE INDEX IF NOT EXISTS idx_kb_content_type ON knowledge_base(content_type);
                CREATE INDEX IF NOT EXISTS idx_kb_checksum ON knowledge_base(checksum_md5);
                CREATE INDEX IF NOT EXISTS idx_kb_video ON knowledge_base(video_id);
                CREATE INDEX IF NOT EXISTS idx_kb_project ON knowledge_base(project_id);
                CREATE INDEX IF NOT EXISTS idx_kb_created ON knowledge_base(created_at);
                
                -- Verificar y crear tabla FTS5 virtual si es posible
                CREATE VIRTUAL TABLE IF NOT EXISTS knowledge_fts USING fts5(
                    content,
                    title,
                    keywords,
                    content_type UNINDEXED,
                    entry_id UNINDEXED,
                    tokenize='porter unicode61'
                );
            ";
            
            command.ExecuteNonQuery();
        }

        public void Dispose()
        {
            _connection?.Close();
            _connection?.Dispose();
            _connection = null;
        }
    }
}
