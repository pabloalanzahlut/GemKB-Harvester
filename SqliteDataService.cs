using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using FinanzasPersonal.Models;
using Dapper; // Recomendado para SQLite ligero, o usar ADO.NET puro si no se permite Dapper

namespace FinanzasPersonal.Services
{
    public class SqliteDataService : ITransactionService, IAssetLiabilityService
    {
        private readonly string _connectionString;

        public SqliteDataService()
        {
            // Ruta local en AppData para garantizar permisos y persistencia
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FinanzasPersonal");
            Directory.CreateDirectory(folder);
            var dbPath = Path.Combine(folder, "finanzas.db");
            _connectionString = $"Data Source={dbPath}";
            
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            
            // Tabla Transacciones
            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS Transactions (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Date TEXT NOT NULL,
                    Description TEXT,
                    Category TEXT,
                    Amount DECIMAL(18,2) NOT NULL,
                    Type INTEGER NOT NULL,
                    Hash TEXT UNIQUE
                );
                CREATE INDEX IF NOT EXISTS idx_date ON Transactions(Date);
            ";
            cmd.ExecuteNonQuery();
        }

        public async Task<List<Transaction>> GetAllTransactionsAsync()
        {
            using var connection = new SqliteConnection(_connectionString);
            // Ejemplo usando Dapper para brevedad, o mapeo manual
            return (await connection.QueryAsync<Transaction>("SELECT * FROM Transactions ORDER BY Date DESC")).AsList();
        }

        // Implementación de ITransactionService
        public async Task<List<Transaction>> GetTransactionsForPeriodAsync(DateTime start, DateTime end)
        {
            using var connection = new SqliteConnection(_connectionString);
            return (await connection.QueryAsync<Transaction>(
                "SELECT * FROM Transactions WHERE Date >= @Start AND Date <= @End ORDER BY Date DESC", 
                new { Start = start, End = end })).AsList();
        }

        public async Task AddTransactionAsync(Transaction transaction)
        {
            using var connection = new SqliteConnection(_connectionString);
            var sql = @"
                INSERT INTO Transactions (Date, Description, Category, Amount, Type, Hash)
                VALUES (@Date, @Description, @Category, @Amount, @Type, @Hash)";
            
            await connection.ExecuteAsync(sql, transaction);
        }

        // ... Resto de implementaciones de interfaces
    }
}