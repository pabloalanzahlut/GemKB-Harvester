-- =====================================================
-- SQLite Migration Script: v2.5 → v3.0
-- FinanzPersonal / GemKB Harvester
-- =====================================================
-- Purpose: Schema evolution for enhanced features
-- - Asset Allocation (Module 7)
-- - Tax Optimization (Module 10)
-- - Risk Assessment (Module 3)
-- - Performance indexes
-- - YouTube queue improvements
-- =====================================================

-- Ensure we're working with the correct database
-- Run: sqlite3 finanzas.db < migration_sqlite_v2_5_to_v3_0.sql

-- =====================================================
-- STEP 1: Create backup of existing data (optional)
-- =====================================================
-- .backup finanzas_backup_v2_5.db

-- =====================================================
-- STEP 2: Add new tables if they don't exist
-- =====================================================

-- Module 7: Portfolio Assets Table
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
);

-- Module 10: Tax Profiles Table
CREATE TABLE IF NOT EXISTS TaxProfiles (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Country TEXT,
    AnnualGrossIncome REAL,
    FilingStatus TEXT,
    LastUpdated TEXT
);

-- Module 3: Risk Profiles Table
CREATE TABLE IF NOT EXISTS RiskProfiles (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    RiskToleranceScore INTEGER,
    RiskCategory TEXT,
    TimeHorizon TEXT,
    DetectedBiases TEXT,
    AssessmentDate TEXT,
    Recommendations TEXT
);

-- YouTube Videos Table (enhanced)
CREATE TABLE IF NOT EXISTS YouTubeVideos (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Url TEXT NOT NULL,
    Title TEXT,
    Transcription TEXT,
    ProcessedDate TEXT NOT NULL
);

-- =====================================================
-- STEP 3: Add new columns to existing tables
-- =====================================================

-- Add Notes column to Transactions if not exists
ALTER TABLE Transactions ADD COLUMN Notes TEXT;

-- Add CompletedDate column to QueueItems if not exists
ALTER TABLE QueueItems ADD COLUMN CompletedDate TEXT;

-- Add OutputFilePath column to QueueItems if not exists
ALTER TABLE QueueItems ADD COLUMN OutputFilePath TEXT;

-- =====================================================
-- STEP 4: Create performance indexes
-- =====================================================

CREATE INDEX IF NOT EXISTS IDX_Transactions_Date ON Transactions(Date);
CREATE INDEX IF NOT EXISTS IDX_Transactions_Category ON Transactions(Category);
CREATE INDEX IF NOT EXISTS IDX_Transactions_IsIncome ON Transactions(IsIncome);
CREATE INDEX IF NOT EXISTS IDX_QueueItems_Status ON QueueItems(Status);
CREATE INDEX IF NOT EXISTS IDX_KnowledgeBase_Domain ON KnowledgeBase(Domain);
CREATE INDEX IF NOT EXISTS IDX_ContextFiles_FileType ON ContextFiles(FileType);
CREATE INDEX IF NOT EXISTS IDX_YouTubeQueueItems_Status ON YouTubeQueueItems(Status);
CREATE INDEX IF NOT EXISTS IDX_PortfolioAssets_Type ON PortfolioAssets(Type);
CREATE INDEX IF NOT EXISTS IDX_PortfolioAssets_Category ON PortfolioAssets(Category);

-- =====================================================
-- STEP 5: Update schema version
-- =====================================================

-- Create SchemaVersions table if not exists
CREATE TABLE IF NOT EXISTS SchemaVersions (Version INTEGER PRIMARY KEY, AppliedDate TEXT);

-- Insert version 3 record
INSERT OR IGNORE INTO SchemaVersions (Version, AppliedDate) VALUES (3, datetime('now'));

-- =====================================================
-- STEP 6: Data migration (populate new fields)
-- =====================================================

-- Set default values for new columns in existing records
UPDATE Transactions SET Notes = '' WHERE Notes IS NULL;
UPDATE QueueItems SET CompletedDate = NULL WHERE CompletedDate IS NULL;
UPDATE QueueItems SET OutputFilePath = '' WHERE OutputFilePath IS NULL;

-- =====================================================
-- STEP 7: Create views for common queries
-- =====================================================

-- Monthly summary view
CREATE VIEW IF NOT EXISTS VW_MonthlySummary AS
SELECT 
    strftime('%Y-%m', Date) as Month,
    SUM(CASE WHEN IsIncome = 1 THEN Amount ELSE 0 END) as TotalIncome,
    SUM(CASE WHEN IsIncome = 0 THEN Amount ELSE 0 END) as TotalExpenses,
    COUNT(*) as TransactionCount
FROM Transactions
GROUP BY strftime('%Y-%m', Date)
ORDER BY Month DESC;

-- Category breakdown view
CREATE VIEW IF NOT EXISTS VW_CategoryBreakdown AS
SELECT 
    Category,
    SUM(CASE WHEN IsIncome = 0 THEN Amount ELSE 0 END) as TotalSpent,
    COUNT(*) as TransactionCount
FROM Transactions
WHERE IsIncome = 0
GROUP BY Category
ORDER BY TotalSpent DESC;

-- =====================================================
-- STEP 8: Create triggers for automation
-- =====================================================

-- Auto-update UpdatedAt timestamp on PortfolioAssets
CREATE TRIGGER IF NOT EXISTS TRG_PortfolioAssets_UpdatedAt 
AFTER UPDATE ON PortfolioAssets
FOR EACH ROW
BEGIN
    UPDATE PortfolioAssets SET UpdatedAt = datetime('now') WHERE Id = NEW.Id;
END;

-- =====================================================
-- VERIFICATION QUERIES
-- =====================================================

-- Check migration status
-- SELECT * FROM SchemaVersions;

-- List all tables
-- SELECT name FROM sqlite_master WHERE type='table' ORDER BY name;

-- List all indexes
-- SELECT name FROM sqlite_master WHERE type='index' ORDER BY name;

-- List all views
-- SELECT name FROM sqlite_master WHERE type='view' ORDER BY name;

-- =====================================================
-- ROLLBACK INSTRUCTIONS
-- =====================================================
-- To rollback this migration:
-- 1. sqlite3 finanzas.db
-- 2. DROP TABLE IF EXISTS PortfolioAssets;
-- 3. DROP TABLE IF EXISTS TaxProfiles;
-- 4. DROP TABLE IF EXISTS RiskProfiles;
-- 5. DROP VIEW IF EXISTS VW_MonthlySummary;
-- 6. DROP VIEW IF EXISTS VW_CategoryBreakdown;
-- 7. DROP TRIGGER IF EXISTS TRG_PortfolioAssets_UpdatedAt;
-- 8. DELETE FROM SchemaVersions WHERE Version = 3;
-- 9. .restore finanzas_backup_v2_5.db (if backup was created)
-- =====================================================
