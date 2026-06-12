-- ============================================================
-- STORED PROCEDURES  |  DataPipelineDB
-- ============================================================
USE DataPipelineDB;
GO

-- ─────────────────────────────────────────
-- SP1: Insert a data entry, flag anomalies
-- ─────────────────────────────────────────
CREATE OR ALTER PROCEDURE sp_InsertDataEntry
    @ProductId      INT,
    @Quantity       INT,
    @UnitCost       DECIMAL(18,2),
    @SourceSystem   NVARCHAR(100),
    @AnomalyScore   FLOAT   = NULL,
    @AnomalyReason  NVARCHAR(500) = NULL,
    @NewEntryId     INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IsAnomalous BIT = 0;
    IF @AnomalyScore IS NOT NULL AND @AnomalyScore > 0.7
        SET @IsAnomalous = 1;

    INSERT INTO DataEntries
        (ProductId, Quantity, UnitCost, SourceSystem, IsAnomalous, AnomalyScore, AnomalyReason, ProcessedAt)
    VALUES
        (@ProductId, @Quantity, @UnitCost, @SourceSystem, @IsAnomalous, @AnomalyScore, @AnomalyReason, SYSDATETIME());

    SET @NewEntryId = SCOPE_IDENTITY();

    -- Auto-log high anomalies
    IF @IsAnomalous = 1
    BEGIN
        DECLARE @Severity NVARCHAR(20) =
            CASE
                WHEN @AnomalyScore >= 0.9 THEN 'High'
                WHEN @AnomalyScore >= 0.8 THEN 'Medium'
                ELSE 'Low'
            END;

        INSERT INTO AnomalyLog (EntryId, AnomalyType, Severity)
        VALUES (@NewEntryId, ISNULL(@AnomalyReason, 'MLDetected'), @Severity);
    END
END;
GO

-- ─────────────────────────────────────────
-- SP2: Dashboard stats (optimized)
-- ─────────────────────────────────────────
CREATE OR ALTER PROCEDURE sp_GetDashboardStats
    @DaysBack INT = 30
AS
BEGIN
    SET NOCOUNT ON;

    -- Total entries & anomalies
    SELECT
        COUNT(*)                                        AS TotalEntries,
        SUM(CASE WHEN IsAnomalous = 1 THEN 1 ELSE 0 END) AS TotalAnomalies,
        CAST(
            SUM(CASE WHEN IsAnomalous = 1 THEN 1.0 ELSE 0 END) * 100.0 / NULLIF(COUNT(*),0)
        AS DECIMAL(5,2))                               AS AnomalyRatePercent
    FROM DataEntries
    WHERE EntryDate >= DATEADD(DAY, -@DaysBack, SYSDATETIME());

    -- Trend: entries per day
    SELECT
        CAST(EntryDate AS DATE)  AS Day,
        COUNT(*)                 AS Entries,
        SUM(CASE WHEN IsAnomalous=1 THEN 1 ELSE 0 END) AS Anomalies
    FROM DataEntries
    WHERE EntryDate >= DATEADD(DAY, -@DaysBack, SYSDATETIME())
    GROUP BY CAST(EntryDate AS DATE)
    ORDER BY Day;

    -- Top anomalous products
    SELECT TOP 5
        p.Name        AS ProductName,
        COUNT(*)      AS AnomalyCount
    FROM DataEntries d
    JOIN Products p ON p.ProductId = d.ProductId
    WHERE d.IsAnomalous = 1
      AND d.EntryDate >= DATEADD(DAY, -@DaysBack, SYSDATETIME())
    GROUP BY p.Name
    ORDER BY AnomalyCount DESC;
END;
GO

-- ─────────────────────────────────────────
-- SP3: Resolve an anomaly
-- ─────────────────────────────────────────
CREATE OR ALTER PROCEDURE sp_ResolveAnomaly
    @LogId       INT,
    @ResolvedBy  NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE AnomalyLog
    SET IsResolved = 1,
        ResolvedAt = SYSDATETIME(),
        ResolvedBy = @ResolvedBy
    WHERE LogId = @LogId;
END;
GO
