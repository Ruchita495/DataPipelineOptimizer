-- ============================================================
-- SEED DATA  |  DataPipelineDB  (dev/demo use)
-- ============================================================
USE DataPipelineDB;
GO

INSERT INTO Products (ProductCode, Name, Category, UnitPrice, StockQuantity) VALUES
('PKG-001', 'Foam Sheet 10mm',     'Foam',      12.50, 500),
('PKG-002', 'Foam Block 50x50',    'Foam',      45.00, 200),
('PKG-003', 'Poly Bag 12x16',      'Packaging',  2.25, 1000),
('PKG-004', 'Bubble Wrap Roll',    'Packaging',  18.75, 300),
('PKG-005', 'Cardboard Box Med',   'Boxes',      3.10, 800);
GO

-- Normal entries
INSERT INTO DataEntries (ProductId, Quantity, UnitCost, SourceSystem) VALUES
(1, 100, 12.00, 'LEGACY'),
(2,  50, 44.50, 'LEGACY'),
(3, 200,  2.20, 'API'),
(4,  80, 18.00, 'API'),
(5, 150,  3.00, 'IMPORT');
GO

-- Anomalous entry (quantity spike)
EXEC sp_InsertDataEntry
    @ProductId     = 1,
    @Quantity      = 9999,
    @UnitCost      = 12.50,
    @SourceSystem  = 'LEGACY',
    @AnomalyScore  = 0.95,
    @AnomalyReason = 'QuantitySpike',
    @NewEntryId    = NULL;
GO

-- Pipeline run record
INSERT INTO PipelineRuns (Status, TotalRecords, AnomalyCount, DurationMs, Notes)
VALUES ('Completed', 6, 1, 340, 'Initial seed run');
GO
