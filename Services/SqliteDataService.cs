using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public class SqliteDataService
    {
        private readonly string _connectionString;
        private readonly string _dbPath;

        public SqliteDataService(string? customDbPath = null)
        {
            if (string.IsNullOrEmpty(customDbPath))
            {
                var appData = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "FinanzasPersonal"
                );
                Directory.CreateDirectory(appData);
                _dbPath = Path.Combine(appData, "finanzas.db");
            }
            else
            {
                _dbPath = customDbPath;
            }
            
            _connectionString = $"Data Source={_dbPath};Version=3;";

            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            if (!File.Exists(_dbPath))
            {
                SQLiteConnection.CreateFile(_dbPath);
            }

            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();

            var createTransactionsTable = @"
                CREATE TABLE IF NOT EXISTS Transactions (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Date TEXT NOT NULL,
                    Description TEXT NOT NULL,
                    Category TEXT NOT NULL,
                    Amount REAL NOT NULL,
                    IsIncome INTEGER NOT NULL,
                    Notes TEXT,
                    CreatedAt TEXT NOT NULL
                )";

            var createContextFilesTable = @"
                CREATE TABLE IF NOT EXISTS ContextFiles (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    FileName TEXT NOT NULL,
                    FilePath TEXT NOT NULL,
                    FileType TEXT NOT NULL,
                    ExtractedText TEXT,
                    Checksum TEXT,
                    AddedDate TEXT NOT NULL
                )";

            var createKnowledgeTable = @"
                CREATE TABLE IF NOT EXISTS KnowledgeBase (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    KbId TEXT UNIQUE NOT NULL,
                    Domain TEXT NOT NULL,
                    Content TEXT NOT NULL,
                    Source TEXT,
                    CreatedAt TEXT NOT NULL
                )";

            var createQueueTable = @"
                CREATE TABLE IF NOT EXISTS QueueItems (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    VideoUrl TEXT NOT NULL,
                    Title TEXT,
                    Status TEXT NOT NULL,
                    Progress REAL,
                    Log TEXT,
                    AddedDate TEXT NOT NULL,
                    CompletedDate TEXT,
                    OutputFilePath TEXT
                )";

            var createSourcesTable = @"
                CREATE TABLE IF NOT EXISTS Sources (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Type TEXT NOT NULL,
                    Value TEXT NOT NULL,
                    IsActive INTEGER NOT NULL,
                    LastChecked TEXT
                )";

            using (var cmd = new SQLiteCommand(createTransactionsTable, conn))
                cmd.ExecuteNonQuery();

            using (var cmd = new SQLiteCommand(createContextFilesTable, conn))
                cmd.ExecuteNonQuery();

            using (var cmd = new SQLiteCommand(createKnowledgeTable, conn))
                cmd.ExecuteNonQuery();

            using (var cmd = new SQLiteCommand(createQueueTable, conn))
                cmd.ExecuteNonQuery();

            using (var cmd = new SQLiteCommand(createSourcesTable, conn))
                cmd.ExecuteNonQuery();
        }

        // =============================================
        // TRANSACTIONS
        // =============================================

        public async Task<List<Transaction>> GetAllTransactionsAsync()
        {
            var transactions = new List<Transaction>();

            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = "SELECT * FROM Transactions ORDER BY Date DESC";
            using var cmd = new SQLiteCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                transactions.Add(new Transaction
                {
                    Id = reader.GetInt32(0),
                    Date = DateTime.Parse(reader.GetString(1)),
                    Description = reader.GetString(2),
                    Category = reader.GetString(3),
                    Amount = (decimal)reader.GetDouble(4), // Cast to decimal for existing model
                    IsIncome = reader.GetInt32(5) == 1
                    // Notes not in existing Transaction model, ignored for now or can be added
                });
            }

            return transactions;
        }

        public async Task<List<Transaction>> GetRecentTransactionsAsync(int count)
        {
            var transactions = new List<Transaction>();
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = "SELECT * FROM Transactions ORDER BY Date DESC LIMIT @Count";
            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Count", count);
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                transactions.Add(new Transaction
                {
                    Id = reader.GetInt32(0),
                    Date = DateTime.Parse(reader.GetString(1)),
                    Description = reader.GetString(2),
                    Category = reader.GetString(3),
                    Amount = (decimal)reader.GetDouble(4),
                    IsIncome = reader.GetInt32(5) == 1
                });
            }
            return transactions;
        }

        public async Task AddTransactionAsync(Transaction transaction)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = @"
                INSERT INTO Transactions (Date, Description, Category, Amount, IsIncome, Notes, CreatedAt)
                VALUES (@Date, @Description, @Category, @Amount, @IsIncome, @Notes, @CreatedAt)";

            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Date", transaction.Date.ToString("yyyy-MM-dd HH:mm:ss"));
            cmd.Parameters.AddWithValue("@Description", transaction.Description);
            cmd.Parameters.AddWithValue("@Category", transaction.Category);
            cmd.Parameters.AddWithValue("@Amount", (double)transaction.Amount);
            cmd.Parameters.AddWithValue("@IsIncome", transaction.IsIncome ? 1 : 0);
            cmd.Parameters.AddWithValue("@Notes", DBNull.Value); // Placeholder
            cmd.Parameters.AddWithValue("@CreatedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<bool> TransactionExistsAsync(Transaction transaction)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = "SELECT COUNT(1) FROM Transactions WHERE Date = @Date AND Description = @Description AND Amount = @Amount AND IsIncome = @IsIncome";
            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Date", transaction.Date.ToString("yyyy-MM-dd HH:mm:ss"));
            cmd.Parameters.AddWithValue("@Description", transaction.Description);
            cmd.Parameters.AddWithValue("@Amount", (double)transaction.Amount);
            cmd.Parameters.AddWithValue("@IsIncome", transaction.IsIncome ? 1 : 0);

            var count = Convert.ToInt64(await cmd.ExecuteScalarAsync());
            return count > 0;
        }

        public async Task<FinancialSummary> GetFinancialSummaryAsync()
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var currentMonth = DateTime.Now.ToString("yyyy-MM");

            var sql = @"
                SELECT 
                    SUM(CASE WHEN IsIncome = 1 THEN Amount ELSE 0 END) as TotalIncome,
                    SUM(CASE WHEN IsIncome = 0 THEN Amount ELSE 0 END) as TotalExpenses,
                    COUNT(*) as TransactionCount
                FROM Transactions
                WHERE Date LIKE @Month || '%'";

            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Month", currentMonth);
            using var reader = await cmd.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                var income = reader.IsDBNull(0) ? 0 : reader.GetDouble(0);
                var expenses = reader.IsDBNull(1) ? 0 : reader.GetDouble(1);

                return new FinancialSummary
                {
                    MonthlyIncome = income,
                    MonthlyExpenses = expenses,
                    MonthlySavings = income - expenses,
                    TotalBalance = await GetTotalBalanceAsync(),
                    TransactionCount = reader.GetInt32(2)
                };
            }

            return new FinancialSummary();
        }

        private async Task<double> GetTotalBalanceAsync()
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = @"
                SELECT 
                    SUM(CASE WHEN IsIncome = 1 THEN Amount ELSE -Amount END) as Balance
                FROM Transactions";

            using var cmd = new SQLiteCommand(sql, conn);
            var result = await cmd.ExecuteScalarAsync();

            return result == DBNull.Value ? 0 : Convert.ToDouble(result);
        }

        // =============================================
        // CONTEXT FILES
        // =============================================

        public async Task AddContextFileAsync(ContextFile file)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = @"
                INSERT INTO ContextFiles (FileName, FilePath, FileType, ExtractedText, Checksum, AddedDate)
                VALUES (@FileName, @FilePath, @FileType, @ExtractedText, @Checksum, @AddedDate)";

            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@FileName", file.FileName);
            cmd.Parameters.AddWithValue("@FilePath", file.FilePath);
            cmd.Parameters.AddWithValue("@FileType", Path.GetExtension(file.FilePath));
            cmd.Parameters.AddWithValue("@ExtractedText", file.ExtractedText ?? "");
            cmd.Parameters.AddWithValue("@Checksum", file.Checksum ?? "");
            cmd.Parameters.AddWithValue("@AddedDate", file.AddedDate.ToString("yyyy-MM-dd HH:mm:ss"));

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task AddKnowledgeEntryAsync(KnowledgeEntry entry)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = @"
                INSERT INTO KnowledgeBase (KbId, Domain, Content, Source, CreatedAt)
                VALUES (@KbId, @Domain, @Content, @Source, @CreatedAt)";

            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@KbId", entry.KbId);
            cmd.Parameters.AddWithValue("@Domain", entry.Domain);
            cmd.Parameters.AddWithValue("@Content", entry.Content);
            cmd.Parameters.AddWithValue("@Source", entry.Source);
            cmd.Parameters.AddWithValue("@CreatedAt", entry.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"));

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<List<KnowledgeEntry>> SearchKnowledgeAsync(string query, string? domain = null)
        {
            var entries = new List<KnowledgeEntry>();
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = "SELECT * FROM KnowledgeBase WHERE Content LIKE @Query";
            if (!string.IsNullOrEmpty(domain))
            {
                sql += " AND Domain = @Domain";
            }
            sql += " ORDER BY CreatedAt DESC LIMIT 20";

            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Query", $"%{query}%");
            if (!string.IsNullOrEmpty(domain))
            {
                cmd.Parameters.AddWithValue("@Domain", domain);
            }

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                entries.Add(new KnowledgeEntry
                {
                    Id = reader.GetInt32(0),
                    KbId = reader.GetString(1),
                    Domain = reader.GetString(2),
                    Content = reader.GetString(3),
                    Source = reader.IsDBNull(4) ? "" : reader.GetString(4),
                    CreatedAt = DateTime.Parse(reader.GetString(5))
                });
            }
            return entries;
        }

        public async Task<List<ContextFile>> GetAllContextFilesAsync()
        {
            var files = new List<ContextFile>();

            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = "SELECT * FROM ContextFiles ORDER BY AddedDate DESC";
            using var cmd = new SQLiteCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                files.Add(new ContextFile
                {
                    Id = reader.GetInt32(0),
                    FileName = reader.GetString(1),
                    FilePath = reader.GetString(2),
                    FileType = reader.GetString(3),
                    ExtractedText = reader.GetString(4),
                    Checksum = reader.GetString(5),
                    AddedDate = DateTime.Parse(reader.GetString(6))
                });
            }

            return files;
        }

        public async Task<List<ContextFile>> SearchContextFilesAsync(string query)
        {
            var files = new List<ContextFile>();
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = "SELECT * FROM ContextFiles WHERE ExtractedText LIKE @Query OR FileName LIKE @Query ORDER BY AddedDate DESC LIMIT 50";
            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Query", $"%{query}%");
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                files.Add(new ContextFile
                {
                    Id = reader.GetInt32(0),
                    FileName = reader.GetString(1),
                    FilePath = reader.GetString(2),
                    FileType = reader.GetString(3),
                    ExtractedText = reader.GetString(4),
                    Checksum = reader.GetString(5),
                    AddedDate = DateTime.Parse(reader.GetString(6))
                });
            }
            return files;
        }

        // =============================================
        // QUEUE ITEMS
        // =============================================

        public async Task<List<QueueItem>> GetQueueItemsAsync()
        {
            var items = new List<QueueItem>();
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = "SELECT * FROM QueueItems ORDER BY AddedDate ASC";
            using var cmd = new SQLiteCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                items.Add(new QueueItem
                {
                    Id = reader.GetInt32(0),
                    VideoUrl = reader.GetString(1),
                    Title = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    Status = reader.GetString(3),
                    Progress = reader.GetDouble(4),
                    Log = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    AddedDate = DateTime.Parse(reader.GetString(6)),
                    CompletedDate = reader.IsDBNull(7) ? null : DateTime.Parse(reader.GetString(7)),
                    OutputFilePath = reader.IsDBNull(8) ? "" : reader.GetString(8)
                });
            }
            return items;
        }

        public async Task AddQueueItemAsync(QueueItem item)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = @"
                INSERT INTO QueueItems (VideoUrl, Title, Status, Progress, Log, AddedDate, OutputFilePath)
                VALUES (@VideoUrl, @Title, @Status, @Progress, @Log, @AddedDate, @OutputFilePath)";

            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@VideoUrl", item.VideoUrl);
            cmd.Parameters.AddWithValue("@Title", item.Title ?? "");
            cmd.Parameters.AddWithValue("@Status", item.Status);
            cmd.Parameters.AddWithValue("@Progress", item.Progress);
            cmd.Parameters.AddWithValue("@Log", item.Log ?? "");
            cmd.Parameters.AddWithValue("@AddedDate", item.AddedDate.ToString("yyyy-MM-dd HH:mm:ss"));
            cmd.Parameters.AddWithValue("@OutputFilePath", item.OutputFilePath ?? "");

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task UpdateQueueItemAsync(QueueItem item)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = @"
                UPDATE QueueItems 
                SET Status = @Status, Progress = @Progress, Log = @Log, CompletedDate = @CompletedDate, OutputFilePath = @OutputFilePath, Title = @Title
                WHERE Id = @Id";

            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Status", item.Status);
            cmd.Parameters.AddWithValue("@Progress", item.Progress);
            cmd.Parameters.AddWithValue("@Log", item.Log ?? "");
            cmd.Parameters.AddWithValue("@CompletedDate", item.CompletedDate.HasValue ? item.CompletedDate.Value.ToString("yyyy-MM-dd HH:mm:ss") : DBNull.Value);
            cmd.Parameters.AddWithValue("@OutputFilePath", item.OutputFilePath ?? "");
            cmd.Parameters.AddWithValue("@Title", item.Title ?? "");
            cmd.Parameters.AddWithValue("@Id", item.Id);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task ClearQueueAsync()
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new SQLiteCommand("DELETE FROM QueueItems", conn);
            await cmd.ExecuteNonQueryAsync();
        }

        // =============================================
        // SOURCES
        // =============================================

        public async Task<List<SourceItem>> GetSourcesAsync()
        {
            var items = new List<SourceItem>();
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = "SELECT * FROM Sources";
            using var cmd = new SQLiteCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                items.Add(new SourceItem
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Type = reader.GetString(2),
                    Value = reader.GetString(3),
                    IsActive = reader.GetInt32(4) == 1,
                    LastChecked = reader.IsDBNull(5) ? DateTime.MinValue : DateTime.Parse(reader.GetString(5))
                });
            }
            return items;
        }

        public async Task AddSourceAsync(SourceItem item)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = "INSERT INTO Sources (Name, Type, Value, IsActive, LastChecked) VALUES (@Name, @Type, @Value, @IsActive, @LastChecked)";
            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Name", item.Name);
            cmd.Parameters.AddWithValue("@Type", item.Type);
            cmd.Parameters.AddWithValue("@Value", item.Value);
            cmd.Parameters.AddWithValue("@IsActive", item.IsActive ? 1 : 0);
            cmd.Parameters.AddWithValue("@LastChecked", item.LastChecked.ToString("yyyy-MM-dd HH:mm:ss"));
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task UpdateSourceAsync(SourceItem item)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();
            var sql = "UPDATE Sources SET Name=@Name, Type=@Type, Value=@Value, IsActive=@IsActive, LastChecked=@LastChecked WHERE Id=@Id";
            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Name", item.Name);
            cmd.Parameters.AddWithValue("@Type", item.Type);
            cmd.Parameters.AddWithValue("@Value", item.Value);
            cmd.Parameters.AddWithValue("@IsActive", item.IsActive ? 1 : 0);
            cmd.Parameters.AddWithValue("@LastChecked", item.LastChecked.ToString("yyyy-MM-dd HH:mm:ss"));
            cmd.Parameters.AddWithValue("@Id", item.Id);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task DeleteSourceAsync(int id)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new SQLiteCommand("DELETE FROM Sources WHERE Id=@Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();
        }
    }
}