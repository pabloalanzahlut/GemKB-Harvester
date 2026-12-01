using System;
using Microsoft.Data.Sqlite;
using System.IO;

namespace KDP_MASTER_NET.TranscriptionsCore.Data
{
    public static class TranscriptionDb
    {
        private static string DbPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "KdpMasterNet",
            "knowledge_base.db");

        public static void EnsureSchema()
        {
            var dir = Path.GetDirectoryName(DbPath) ?? throw new Exception("Invalid DB path");
            Directory.CreateDirectory(dir);
            using var conn = new SqliteConnection($"Data Source={DbPath}");
            conn.Open();
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS knowledge_base (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    project_id INTEGER,
                    video_id INTEGER,
                    content_type TEXT,
                    content TEXT,
                    checksum_md5 TEXT,
                    module_metadata TEXT,
                    created_at TEXT DEFAULT CURRENT_TIMESTAMP,
                    updated_at TEXT DEFAULT CURRENT_TIMESTAMP
                );
            ";
            cmd.ExecuteNonQuery();
        }

        public static int InsertKnowledge(int videoId, int? projectId, string contentType, string content, string? checksumMd5, string? moduleMetadataJson)
        {
            using var conn = new SqliteConnection($"Data Source={DbPath}");
            conn.Open();
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"INSERT INTO knowledge_base (project_id, video_id, content_type, content, checksum_md5, module_metadata) VALUES ($p, $v, $t, $c, $md5, $m)";
            cmd.Parameters.AddWithValue("$p", projectId);
            cmd.Parameters.AddWithValue("$v", videoId);
            cmd.Parameters.AddWithValue("$t", contentType);
            cmd.Parameters.AddWithValue("$c", content);
            cmd.Parameters.AddWithValue("$md5", checksumMd5 ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("$m", moduleMetadataJson ?? (object)DBNull.Value);
            cmd.ExecuteNonQuery();
            return (int)conn.LastInsertRowId;
        }
    }
}
