using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    /// <summary>
    /// R-03: Servicio de acceso a datos SQLite con detección automática de disco
    /// y configuración óptima de busy_timeout para SSD y HDD.
    /// </summary>
    /// <remarks>
    /// Implementa:
    /// - Detección automática SSD vs HDD
    /// - busy_timeout dinámico: 5000ms (HDD) vs 500ms (SSD)
    /// - Modo WAL optimizado para rendimiento
    /// - Thread-safe para operaciones concurrentes
    /// </remarks>
    public class SqliteDataService
    {
        /// <summary>
        /// Obtiene la ruta completa al archivo de base de datos SQLite.
        /// </summary>
        public string DbPath => _dbPath;

        /// <summary>
        /// Obtiene la cadena de conexión para uso interno.
        /// </summary>
        public string ConnectionString => _connectionString;

        /// <summary>
        /// Obtiene el tipo de disco detectado.
        /// </summary>
        public DiskType CurrentDiskType => _currentDiskType;

        private readonly string _connectionString;
        private readonly string _dbPath;
        private readonly DiskType _currentDiskType;
        private readonly int _busyTimeout;

        /// <summary>
        /// Tipos de disco soportados.
        /// </summary>
        public enum DiskType
        {
            /// <summary>Disco de estado sólido (SSD)</summary>
            SSD,
            /// <summary>Disco mecánico tradicional (HDD)</summary>
            HDD,
            /// <summary>Tipo desconocido</summary>
            Unknown
        }

        /// <summary>
        /// Inicializa el servicio SQLite con detección automática de disco.
        /// </summary>
        /// <param name="customDbPath">Ruta personalizada a la base de datos.</param>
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

            // R-03: Detectar tipo de disco y configurar timeout
            _currentDiskType = DetectDiskType(_dbPath);
            _busyTimeout = GetOptimalBusyTimeout(_currentDiskType);

            // Construir conexión con pragmas optimizados
            _connectionString = BuildConnectionString();

            InitializeDatabase();
            ApplyMigrations();
        }

        /// <summary>
        /// R-03: Detecta si el disco es SSD o HDD.
        /// </summary>
        /// <param name="dbPath">Ruta de la base de datos.</param>
        /// <returns>Tipo de disco detectado.</returns>
        private static DiskType DetectDiskType(string dbPath)
        {
            try
            {
                var drive = new DriveInfo(Path.GetPathRoot(dbPath) ?? "C:\\");
                
                // Método 1: Verificar tipo de medio (0 = HDD, 1 = SSD)
                try
                {
                    using var process = new Process();
                    process.StartInfo = new ProcessStartInfo
                    {
                        FileName = "powershell",
                        Arguments = $"(Get-PhysicalDisk -UniqueId \"{drive.Name.TrimEnd('\\')}\" -ErrorAction SilentlyContinue).MediaType",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        CreateNoWindow = true
                    };
                    process.Start();
                    var output = process.StandardOutput.ReadToEnd().Trim();
                    process.WaitForExit();

                    if (!string.IsNullOrEmpty(output))
                    {
                        if (output.Contains("SSD") || output.Contains("Flash"))
                            return DiskType.SSD;
                        if (output.Contains("HDD") || output.Contains("HDD"))
                            return DiskType.HDD;
                    }
                }
                catch { }

                // Método 2: Benchmark simple (SSD es más rápido)
                return BenchmarkDiskSpeed(dbPath) ? DiskType.SSD : DiskType.HDD;
            }
            catch
            {
                return DiskType.Unknown;
            }
        }

        /// <summary>
        /// R-03: Benchmark simple para detectar velocidad del disco.
        /// </summary>
        private static bool BenchmarkDiskSpeed(string dbPath)
        {
            const int iterations = 100;
            var stopwatch = Stopwatch.StartNew();

            try
            {
                // Simular escritura secuencial
                var tempPath = Path.Combine(Path.GetDirectoryName(dbPath) ?? "", "speed_test.tmp");
                using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write))
                {
                    var buffer = new byte[4096];
                    for (int i = 0; i < iterations; i++)
                    {
                        fs.Write(buffer, 0, buffer.Length);
                    }
                }

                // Medir tiempo
                stopwatch.Stop();
                File.Delete(tempPath);

                // SSD típicamente escribe 100MB/s+ en escritura secuencial
                // HDD típicamente写得慢得多
                var speedMBps = (iterations * 4.0) / stopwatch.Elapsed.TotalSeconds / 1024;
                return speedMBps > 50; // >50 MB/s indica SSD
            }
            catch
            {
                stopwatch.Stop();
                return false;
            }
        }

        /// <summary>
        /// R-03: Obtiene el busy_timeout óptimo según el tipo de disco.
        /// </summary>
        /// <param name="diskType">Tipo de disco.</param>
        /// <returns>Timeout en milisegundos.</returns>
        private static int GetOptimalBusyTimeout(DiskType diskType)
        {
            return diskType switch
            {
                DiskType.SSD => 500,      // SSD rápido, timeout bajo
                DiskType.HDD => 5000,      // HDD lento, timeout alto
                _ => 1000                 // Unknown, timeout moderado
            };
        }

        /// <summary>
        /// R-03: Construye la cadena de conexión con pragmas optimizados.
        /// </summary>
        private string BuildConnectionString()
        {
            // Connection string base
            var sb = new System.Text.StringBuilder();
            sb.Append($"Data Source={_dbPath};Version=3;");

            // R-03: Timeout basado en tipo de disco
            sb.Append($"BusyTimeout={_busyTimeout};");

            // Habilitar WAL para mejor concurrencia
            sb.Append("Journal Mode=WAL;");

            // Sincronización: NORMAL para SSD (balance velocidad/seguridad), FULL para HDD
            sb.Append(_currentDiskType == DiskType.SSD 
                ? "Synchronous=NORMAL;" 
                : "Synchronous=FULL;");

            // Cache optimizada
            sb.Append("Cache Size=-64000;"); // 64MB cache

            return sb.ToString();
        }

        /// <summary>
        /// Ajusta el busy_timeout en tiempo de ejecución.
        /// Útil si el disco cambia durante la ejecución.
        /// </summary>
        /// <param name="timeout">Nuevo timeout en milisegundos.</param>
        public void UpdateBusyTimeout(int timeout)
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand($"PRAGMA busy_timeout={timeout}", conn);
            cmd.ExecuteNonQuery();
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

            var createYouTubeQueueTable = @"
                CREATE TABLE IF NOT EXISTS YouTubeQueueItems (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    VideoUrl TEXT NOT NULL,
                    Title TEXT,
                    Status TEXT NOT NULL,
                    Progress INTEGER,
                    Log TEXT,
                    AddedDate TEXT NOT NULL
                )";

            var createYouTubeVideosTable = @"
                CREATE TABLE IF NOT EXISTS YouTubeVideos (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Url TEXT NOT NULL,
                    Title TEXT,
                    Transcription TEXT,
                    ProcessedDate TEXT NOT NULL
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

            using (var cmd = new SQLiteCommand(createYouTubeQueueTable, conn))
                cmd.ExecuteNonQuery();

            using (var cmd = new SQLiteCommand(createYouTubeVideosTable, conn))
                cmd.ExecuteNonQuery();

            // Módulo 7: Asset Allocation Tables
            var createPortfolioAssetsTable = @"
                CREATE TABLE IF NOT EXISTS PortfolioAssets (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Symbol TEXT NOT NULL,
                    Type INTEGER NOT NULL,
                    Category TEXT,
                    TargetAllocation REAL NOT NULL,
                    CurrentValue REAL NOT NULL,
                    CostBasis REAL,
                    Quantity REAL,
                    AcquisitionDate TEXT NOT NULL,
                    Notes TEXT,
                    IsCoreHolding INTEGER NOT NULL DEFAULT 1,
                    AutoRebalance INTEGER NOT NULL DEFAULT 1,
                    CreatedAt TEXT NOT NULL,
                    UpdatedAt TEXT
                )";

            using (var cmd = new SQLiteCommand(createPortfolioAssetsTable, conn))
                cmd.ExecuteNonQuery();

            // Módulo 10: Tax Optimization Tables
            var createTaxProfileTable = @"
                CREATE TABLE IF NOT EXISTS TaxProfiles (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Country TEXT,
                    AnnualGrossIncome REAL,
                    FilingStatus TEXT,
                    LastUpdated TEXT
                )";

            using (var cmd = new SQLiteCommand(createTaxProfileTable, conn))
                cmd.ExecuteNonQuery();

            // Módulo 3: Risk Profile Table
            var createRiskProfileTable = @"
                CREATE TABLE IF NOT EXISTS RiskProfiles (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    RiskToleranceScore INTEGER,
                    RiskCategory TEXT,
                    TimeHorizon TEXT,
                    DetectedBiases TEXT,
                    AssessmentDate TEXT,
                    Recommendations TEXT
                )";
            using (var cmd = new SQLiteCommand(createRiskProfileTable, conn))
                cmd.ExecuteNonQuery();
            
            // Tabla de Versiones para Migraciones
            var createSchemaTable = "CREATE TABLE IF NOT EXISTS SchemaVersions (Version INTEGER PRIMARY KEY, AppliedDate TEXT)";
            using (var cmd = new SQLiteCommand(createSchemaTable, conn))
                cmd.ExecuteNonQuery();
        }

        private void ApplyMigrations()
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();

            int currentVersion = 0;
            using (var cmd = new SQLiteCommand("SELECT MAX(Version) FROM SchemaVersions", conn))
            {
                var result = cmd.ExecuteScalar();
                if (result != DBNull.Value) currentVersion = Convert.ToInt32(result);
            }

            if (currentVersion < 1)
            {
                using (var cmd = new SQLiteCommand("CREATE INDEX IF NOT EXISTS IDX_Transactions_Date ON Transactions(Date)", conn))
                    cmd.ExecuteNonQuery();
                
                using (var cmd = new SQLiteCommand("INSERT INTO SchemaVersions (Version, AppliedDate) VALUES (1, @Date)", conn))
                {
                    cmd.Parameters.AddWithValue("@Date", DateTime.Now.ToString("s"));
                    cmd.ExecuteNonQuery();
                }
            }

            if (currentVersion < 2)
            {
                using (var cmd = new SQLiteCommand("CREATE INDEX IF NOT EXISTS IDX_Transactions_IsIncome ON Transactions(IsIncome)", conn))
                    cmd.ExecuteNonQuery();
                
                using (var cmd = new SQLiteCommand("CREATE INDEX IF NOT EXISTS IDX_Transactions_Category ON Transactions(Category)", conn))
                    cmd.ExecuteNonQuery();

                using (var cmd = new SQLiteCommand("CREATE INDEX IF NOT EXISTS IDX_Transactions_Date_IsIncome ON Transactions(Date, IsIncome)", conn))
                    cmd.ExecuteNonQuery();

                using (var cmd = new SQLiteCommand("CREATE INDEX IF NOT EXISTS IDX_Transactions_Date_Category ON Transactions(Date, Category)", conn))
                    cmd.ExecuteNonQuery();

                using (var cmd = new SQLiteCommand("INSERT INTO SchemaVersions (Version, AppliedDate) VALUES (2, @Date)", conn))
                {
                    cmd.Parameters.AddWithValue("@Date", DateTime.Now.ToString("s"));
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void BackupDatabase(string destinationPath)
        {
            using var source = new SQLiteConnection(_connectionString);
            using var destination = new SQLiteConnection($"Data Source={destinationPath};Version=3;");
            
            source.Open();
            destination.Open();
            
            source.BackupDatabase(destination, "main", "main", -1, null, 0);
        }

        public bool ValidateDatabaseIntegrity()
        {
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand("PRAGMA integrity_check", conn);
            var result = cmd.ExecuteScalar() as string;
            return result == "ok";
        }

        // =============================================
        // TRANSACTIONS - OPTIMIZED WITH DATE RANGE FILTER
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
                    Amount = (decimal)reader.GetDouble(4),
                    IsIncome = reader.GetInt32(5) == 1
                });
            }

            return transactions;
        }

        public async Task<List<Transaction>> GetTransactionsByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            var transactions = new List<Transaction>();

            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = @"SELECT * FROM Transactions 
                        WHERE Date BETWEEN @StartDate AND @EndDate 
                        ORDER BY Date DESC";
            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@StartDate", startDate.ToString("yyyy-MM-dd HH:mm:ss"));
            cmd.Parameters.AddWithValue("@EndDate", endDate.ToString("yyyy-MM-dd HH:mm:ss"));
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

        public async Task<List<Transaction>> GetTransactionsByMonthAsync(int year, int month)
        {
            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1).AddHours(23).AddMinutes(59).AddSeconds(59);
            return await GetTransactionsByDateRangeAsync(startDate, endDate);
        }

        public async Task<List<Transaction>> GetTransactionsByTypeAsync(bool isIncome, DateTime? startDate = null, DateTime? endDate = null)
        {
            var transactions = new List<Transaction>();

            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            string sql;
            if (startDate.HasValue && endDate.HasValue)
            {
                sql = @"SELECT * FROM Transactions 
                        WHERE IsIncome = @IsIncome 
                        AND Date BETWEEN @StartDate AND @EndDate 
                        ORDER BY Date DESC";
            }
            else
            {
                sql = @"SELECT * FROM Transactions 
                        WHERE IsIncome = @IsIncome 
                        ORDER BY Date DESC";
            }

            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@IsIncome", isIncome ? 1 : 0);
            if (startDate.HasValue && endDate.HasValue)
            {
                cmd.Parameters.AddWithValue("@StartDate", startDate.Value.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("@EndDate", endDate.Value.ToString("yyyy-MM-dd HH:mm:ss"));
            }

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

        public async Task<List<Transaction>> GetTransactionsByCategoryAsync(string category, DateTime? startDate = null, DateTime? endDate = null)
        {
            var transactions = new List<Transaction>();

            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            string sql;
            if (startDate.HasValue && endDate.HasValue)
            {
                sql = @"SELECT * FROM Transactions 
                        WHERE Category = @Category 
                        AND Date BETWEEN @StartDate AND @EndDate 
                        ORDER BY Date DESC";
            }
            else
            {
                sql = @"SELECT * FROM Transactions 
                        WHERE Category = @Category 
                        ORDER BY Date DESC";
            }

            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Category", category);
            if (startDate.HasValue && endDate.HasValue)
            {
                cmd.Parameters.AddWithValue("@StartDate", startDate.Value.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("@EndDate", endDate.Value.ToString("yyyy-MM-dd HH:mm:ss"));
            }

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

        public async Task UpdateTransactionAsync(Transaction transaction)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = @"UPDATE Transactions 
                        SET Date = @Date, Description = @Description, Category = @Category, 
                            Amount = @Amount, IsIncome = @IsIncome
                        WHERE Id = @Id";

            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Id", transaction.Id);
            cmd.Parameters.AddWithValue("@Date", transaction.Date.ToString("yyyy-MM-dd HH:mm:ss"));
            cmd.Parameters.AddWithValue("@Description", transaction.Description);
            cmd.Parameters.AddWithValue("@Category", transaction.Category);
            cmd.Parameters.AddWithValue("@Amount", (double)transaction.Amount);
            cmd.Parameters.AddWithValue("@IsIncome", transaction.IsIncome ? 1 : 0);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task DeleteTransactionAsync(int id)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = "DELETE FROM Transactions WHERE Id = @Id";
            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Id", id);

            await cmd.ExecuteNonQueryAsync();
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

        public async Task<FinancialSummary> GetFinancialSummaryAsync(int? year = null, int? month = null)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            DateTime startDate;
            DateTime endDate;

            if (year.HasValue && month.HasValue)
            {
                startDate = new DateTime(year.Value, month.Value, 1);
                endDate = startDate.AddMonths(1).AddDays(-1).AddHours(23).AddMinutes(59).AddSeconds(59);
            }
            else
            {
                var currentMonth = DateTime.Now;
                startDate = new DateTime(currentMonth.Year, currentMonth.Month, 1);
                endDate = startDate.AddMonths(1).AddDays(-1).AddHours(23).AddMinutes(59).AddSeconds(59);
            }

            var sql = @"
                SELECT 
                    SUM(CASE WHEN IsIncome = 1 THEN Amount ELSE 0 END) as TotalIncome,
                    SUM(CASE WHEN IsIncome = 0 THEN Amount ELSE 0 END) as TotalExpenses,
                    COUNT(*) as TransactionCount
                FROM Transactions
                WHERE Date BETWEEN @StartDate AND @EndDate";

            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@StartDate", startDate.ToString("yyyy-MM-dd HH:mm:ss"));
            cmd.Parameters.AddWithValue("@EndDate", endDate.ToString("yyyy-MM-dd HH:mm:ss"));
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

        // =============================================
        // CONTEXT FILES - Missing Methods
        // =============================================

        public async Task DeleteContextFileAsync(int id)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new SQLiteCommand("DELETE FROM ContextFiles WHERE Id=@Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();
        }

        // =============================================
        // YOUTUBE QUEUE ITEMS - New Methods
        // =============================================

        public async Task AddYouTubeQueueItemAsync(YouTubeQueueItem item)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = @"
                INSERT INTO YouTubeQueueItems (VideoUrl, Title, Status, Progress, Log, AddedDate)
                VALUES (@VideoUrl, @Title, @Status, @Progress, @Log, @AddedDate)";

            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@VideoUrl", item.VideoUrl);
            cmd.Parameters.AddWithValue("@Title", item.Title ?? "");
            cmd.Parameters.AddWithValue("@Status", item.Status);
            cmd.Parameters.AddWithValue("@Progress", item.Progress);
            cmd.Parameters.AddWithValue("@Log", item.Log ?? "");
            cmd.Parameters.AddWithValue("@AddedDate", item.AddedDate.ToString("yyyy-MM-dd HH:mm:ss"));

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<List<YouTubeQueueItem>> GetPendingYouTubeQueueItemsAsync()
        {
            var items = new List<YouTubeQueueItem>();
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = "SELECT * FROM YouTubeQueueItems WHERE Status = 'Pending' ORDER BY AddedDate ASC";
            using var cmd = new SQLiteCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                items.Add(new YouTubeQueueItem
                {
                    Id = reader.GetInt32(0),
                    VideoUrl = reader.GetString(1),
                    Title = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    Status = reader.GetString(3),
                    Progress = reader.IsDBNull(4) ? 0 : reader.GetInt32(4),
                    Log = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    AddedDate = DateTime.Parse(reader.GetString(6))
                });
            }
            return items;
        }

        public async Task UpdateYouTubeQueueItemAsync(YouTubeQueueItem item)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = @"
                UPDATE YouTubeQueueItems 
                SET Status = @Status, Progress = @Progress, Log = @Log, Title = @Title
                WHERE Id = @Id";

            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Status", item.Status);
            cmd.Parameters.AddWithValue("@Progress", item.Progress);
            cmd.Parameters.AddWithValue("@Log", item.Log ?? "");
            cmd.Parameters.AddWithValue("@Title", item.Title ?? "");
            cmd.Parameters.AddWithValue("@Id", item.Id);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task ClearYouTubeQueueAsync()
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new SQLiteCommand("DELETE FROM YouTubeQueueItems", conn);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task DeleteYouTubeQueueItemAsync(int id)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new SQLiteCommand("DELETE FROM YouTubeQueueItems WHERE Id=@Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<List<YouTubeQueueItem>> GetAllYouTubeQueueItemsAsync()
        {
            var items = new List<YouTubeQueueItem>();
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = "SELECT * FROM YouTubeQueueItems ORDER BY AddedDate ASC";
            using var cmd = new SQLiteCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                items.Add(new YouTubeQueueItem
                {
                    Id = reader.GetInt32(0),
                    VideoUrl = reader.GetString(1),
                    Title = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    Status = reader.GetString(3),
                    Progress = reader.IsDBNull(4) ? 0 : reader.GetInt32(4),
                    Log = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    AddedDate = DateTime.Parse(reader.GetString(6))
                });
            }
            return items;
        }

        // =============================================
        // YOUTUBE VIDEOS - New Methods
        // =============================================

        public async Task AddYouTubeVideoAsync(YouTubeVideo video)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = @"
                INSERT INTO YouTubeVideos (Url, Title, Transcription, ProcessedDate)
                VALUES (@Url, @Title, @Transcription, @ProcessedDate)";

            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Url", video.Url);
            cmd.Parameters.AddWithValue("@Title", video.Title ?? "");
            cmd.Parameters.AddWithValue("@Transcription", video.Transcription ?? "");
            cmd.Parameters.AddWithValue("@ProcessedDate", video.ProcessedDate.ToString("yyyy-MM-dd HH:mm:ss"));

            await cmd.ExecuteNonQueryAsync();
        }

        // =============================================
        // ASSET ALLOCATION (MODULE 7)
        // =============================================

        public async Task<List<PortfolioAsset>> GetPortfolioAssetsAsync()
        {
            var assets = new List<PortfolioAsset>();
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = "SELECT * FROM PortfolioAssets";
            using var cmd = new SQLiteCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                assets.Add(new PortfolioAsset
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Symbol = reader.GetString(2),
                    Type = (AssetType)reader.GetInt32(3),
                    Category = reader.IsDBNull(4) ? null : reader.GetString(4),
                    TargetAllocation = (decimal)reader.GetDouble(5),
                    CurrentValue = (decimal)reader.GetDouble(6),
                    CostBasis = reader.IsDBNull(7) ? null : (decimal)reader.GetDouble(7),
                    Quantity = reader.IsDBNull(8) ? null : (decimal)reader.GetDouble(8),
                    AcquisitionDate = DateTime.Parse(reader.GetString(9)),
                    Notes = reader.IsDBNull(10) ? null : reader.GetString(10),
                    IsCoreHolding = reader.GetInt32(11) == 1,
                    AutoRebalance = reader.GetInt32(12) == 1,
                    CreatedAt = DateTime.Parse(reader.GetString(13)),
                    UpdatedAt = reader.IsDBNull(14) ? null : DateTime.Parse(reader.GetString(14))
                });
            }
            return assets;
        }

        public async Task AddPortfolioAssetAsync(PortfolioAsset asset)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = @"
                INSERT INTO PortfolioAssets (Name, Symbol, Type, Category, TargetAllocation, CurrentValue, CostBasis, Quantity, AcquisitionDate, Notes, IsCoreHolding, AutoRebalance, CreatedAt)
                VALUES (@Name, @Symbol, @Type, @Category, @TargetAllocation, @CurrentValue, @CostBasis, @Quantity, @AcquisitionDate, @Notes, @IsCoreHolding, @AutoRebalance, @CreatedAt)";

            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Name", asset.Name);
            cmd.Parameters.AddWithValue("@Symbol", asset.Symbol);
            cmd.Parameters.AddWithValue("@Type", (int)asset.Type);
            cmd.Parameters.AddWithValue("@Category", asset.Category ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@TargetAllocation", (double)asset.TargetAllocation);
            cmd.Parameters.AddWithValue("@CurrentValue", (double)asset.CurrentValue);
            cmd.Parameters.AddWithValue("@CostBasis", asset.CostBasis.HasValue ? (double)asset.CostBasis.Value : (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@Quantity", asset.Quantity.HasValue ? (double)asset.Quantity.Value : (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@AcquisitionDate", asset.AcquisitionDate.ToString("yyyy-MM-dd HH:mm:ss"));
            cmd.Parameters.AddWithValue("@Notes", asset.Notes ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@IsCoreHolding", asset.IsCoreHolding ? 1 : 0);
            cmd.Parameters.AddWithValue("@AutoRebalance", asset.AutoRebalance ? 1 : 0);
            cmd.Parameters.AddWithValue("@CreatedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task DeletePortfolioAssetAsync(int id)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new SQLiteCommand("DELETE FROM PortfolioAssets WHERE Id=@Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();
        }

        // =============================================
        // TAX OPTIMIZATION (MODULE 10)
        // =============================================

        public async Task<TaxProfile> GetTaxProfileAsync()
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            var sql = "SELECT * FROM TaxProfiles ORDER BY Id DESC LIMIT 1";
            using var cmd = new SQLiteCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return new TaxProfile
                {
                    Id = reader.GetInt32(0),
                    Country = reader.IsDBNull(1) ? "General" : reader.GetString(1),
                    AnnualGrossIncome = (decimal)reader.GetDouble(2),
                    FilingStatus = reader.IsDBNull(3) ? "Individual" : reader.GetString(3),
                    LastUpdated = DateTime.Parse(reader.GetString(4))
                };
            }
            return new TaxProfile { AnnualGrossIncome = 0 };
        }

        public async Task SaveTaxProfileAsync(TaxProfile profile)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();

            // Simple approach: Insert new record (history)
            var sql = "INSERT INTO TaxProfiles (Country, AnnualGrossIncome, FilingStatus, LastUpdated) VALUES (@Country, @Income, @Status, @Date)";
            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Country", profile.Country);
            cmd.Parameters.AddWithValue("@Income", (double)profile.AnnualGrossIncome);
            cmd.Parameters.AddWithValue("@Status", profile.FilingStatus);
            cmd.Parameters.AddWithValue("@Date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            await cmd.ExecuteNonQueryAsync();
        }

        // =============================================
        // RISK ASSESSMENT (MODULE 3)
        // =============================================

        public async Task<RiskProfile?> GetLatestRiskProfileAsync()
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();
            var sql = "SELECT * FROM RiskProfiles ORDER BY AssessmentDate DESC LIMIT 1";
            using var cmd = new SQLiteCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new RiskProfile
                {
                    Id = reader.GetInt32(0),
                    RiskToleranceScore = reader.GetInt32(1),
                    RiskCategory = reader.GetString(2),
                    TimeHorizon = reader.GetString(3),
                    DetectedBiases = reader.GetString(4).Split('|', StringSplitOptions.RemoveEmptyEntries).ToList(),
                    AssessmentDate = DateTime.Parse(reader.GetString(5)),
                    Recommendations = reader.IsDBNull(6) ? "" : reader.GetString(6)
                };
            }
            return null;
        }

        public async Task SaveRiskProfileAsync(RiskProfile profile)
        {
            using var conn = new SQLiteConnection(_connectionString);
            await conn.OpenAsync();
            var sql = @"INSERT INTO RiskProfiles (RiskToleranceScore, RiskCategory, TimeHorizon, DetectedBiases, AssessmentDate, Recommendations) 
                        VALUES (@Score, @Category, @Horizon, @Biases, @Date, @Recs)";
            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Score", profile.RiskToleranceScore);
            cmd.Parameters.AddWithValue("@Category", profile.RiskCategory);
            cmd.Parameters.AddWithValue("@Horizon", profile.TimeHorizon);
            cmd.Parameters.AddWithValue("@Biases", string.Join("|", profile.DetectedBiases));
            cmd.Parameters.AddWithValue("@Date", profile.AssessmentDate.ToString("yyyy-MM-dd HH:mm:ss"));
            cmd.Parameters.AddWithValue("@Recs", profile.Recommendations);
            await cmd.ExecuteNonQueryAsync();
        }
    }
}