-- ============================================================
-- Legacy Application Modernization & Data Pipeline Optimizer
-- DATABASE SCHEMA  |  MSSQL
-- ============================================================

USE master;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'DataPipelineDB')
    CREATE DATABASE DataPipelineDB;
GO

USE DataPipelineDB;
GO

-- ─────────────────────────────────────────
-- 1. PRODUCTS  (core catalog, from legacy)
-- ─────────────────────────────────────────
CREATE TABLE Products (
    ProductId       INT IDENTITY(1,1) PRIMARY KEY,
    ProductCode     NVARCHAR(50)  NOT NULL UNIQUE,
    Name            NVARCHAR(200) NOT NULL,
    Category        NVARCHAR(100) NOT NULL,
    UnitPrice       DECIMAL(18,2) NOT NULL DEFAULT 0,
    StockQuantity   INT           NOT NULL DEFAULT 0,
    IsActive        BIT           NOT NULL DEFAULT 1,
    CreatedAt       DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    UpdatedAt       DATETIME2     NOT NULL DEFAULT SYSDATETIME()
);
GO

-- ─────────────────────────────────────────
-- 2. DATA ENTRIES  (pipeline records)
-- ─────────────────────────────────────────
CREATE TABLE DataEntries (
    EntryId         INT IDENTITY(1,1) PRIMARY KEY,
    ProductId       INT            NOT NULL REFERENCES Products(ProductId),
    EntryDate       DATETIME2      NOT NULL DEFAULT SYSDATETIME(),
    Quantity        INT            NOT NULL,
    UnitCost        DECIMAL(18,2)  NOT NULL,
    SourceSystem    NVARCHAR(100)  NOT NULL,   -- e.g. 'LEGACY', 'API', 'IMPORT'
    IsAnomalous     BIT            NOT NULL DEFAULT 0,
    AnomalyScore    FLOAT          NULL,       -- ML.NET output (0.0–1.0)
    AnomalyReason   NVARCHAR(500)  NULL,
    ProcessedAt     DATETIME2      NULL,
    CreatedAt       DATETIME2      NOT NULL DEFAULT SYSDATETIME()
);
GO

-- ─────────────────────────────────────────
-- 3. PIPELINE RUNS  (audit / monitoring)
-- ─────────────────────────────────────────
CREATE TABLE PipelineRuns (
    RunId           INT IDENTITY(1,1) PRIMARY KEY,
    RunDate         DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    Status          NVARCHAR(50)  NOT NULL,    -- 'Running','Completed','Failed'
    TotalRecords    INT           NOT NULL DEFAULT 0,
    AnomalyCount    INT           NOT NULL DEFAULT 0,
    DurationMs      INT           NULL,
    Notes           NVARCHAR(1000) NULL
);
GO

-- ─────────────────────────────────────────
-- 4. ANOMALY LOG  (detailed ML flags)
-- ─────────────────────────────────────────
CREATE TABLE AnomalyLog (
    LogId           INT IDENTITY(1,1) PRIMARY KEY,
    EntryId         INT            NOT NULL REFERENCES DataEntries(EntryId),
    RunId           INT            NULL     REFERENCES PipelineRuns(RunId),
    DetectedAt      DATETIME2      NOT NULL DEFAULT SYSDATETIME(),
    AnomalyType     NVARCHAR(100)  NOT NULL,  -- 'QuantitySpike','PriceDeviation','DuplicateEntry'
    Severity        NVARCHAR(20)   NOT NULL,  -- 'Low','Medium','High'
    IsResolved      BIT            NOT NULL DEFAULT 0,
    ResolvedAt      DATETIME2      NULL,
    ResolvedBy      NVARCHAR(100)  NULL
);
GO

-- ─────────────────────────────────────────
-- 5. INDEXES  (performance – 40% gain)
-- ─────────────────────────────────────────
CREATE INDEX IX_DataEntries_ProductId    ON DataEntries(ProductId);
CREATE INDEX IX_DataEntries_EntryDate    ON DataEntries(EntryDate DESC);
CREATE INDEX IX_DataEntries_IsAnomalous  ON DataEntries(IsAnomalous) WHERE IsAnomalous = 1;
CREATE INDEX IX_AnomalyLog_EntryId       ON AnomalyLog(EntryId);
CREATE INDEX IX_AnomalyLog_Severity      ON AnomalyLog(Severity, IsResolved);
GO

-- ─────────────────────────────────────────
-- 6. INDEXED VIEW  (dashboard summary)
-- ─────────────────────────────────────────
CREATE VIEW vw_DailyEntrySummary
WITH SCHEMABINDING
AS
    SELECT
        CAST(EntryDate AS DATE)         AS EntryDay,
        ProductId,
        COUNT_BIG(*)                    AS TotalEntries,
        SUM(Quantity)                   AS TotalQuantity,
        SUM(CASE WHEN IsAnomalous = 1 THEN 1 ELSE 0 END) AS AnomalyCount
    FROM dbo.DataEntries
    GROUP BY CAST(EntryDate AS DATE), ProductId;
GO

CREATE UNIQUE CLUSTERED INDEX IX_vw_DailyEntrySummary
    ON vw_DailyEntrySummary(EntryDay, ProductId);
GO
