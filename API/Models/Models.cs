// Models/Models.cs — C# classes mirroring database tables

namespace DataPipelineOptimizer.Models
{
    public class Product
    {
        public int ProductId { get; set; }
        public string ProductCode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int StockQuantity { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class DataEntry
    {
        public int EntryId { get; set; }
        public int ProductId { get; set; }
        public DateTime EntryDate { get; set; }
        public int Quantity { get; set; }
        public decimal UnitCost { get; set; }
        public string SourceSystem { get; set; } = string.Empty;
        public bool IsAnomalous { get; set; }
        public double? AnomalyScore { get; set; }
        public string? AnomalyReason { get; set; }
        public DateTime? ProcessedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? ProductName { get; set; }   // populated by JOIN
    }

    public class AnomalyLog
    {
        public int LogId { get; set; }
        public int EntryId { get; set; }
        public int? RunId { get; set; }
        public DateTime DetectedAt { get; set; }
        public string AnomalyType { get; set; } = string.Empty;
        public string Severity { get; set; } = string.Empty;
        public bool IsResolved { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public string? ResolvedBy { get; set; }
        public string? ProductName { get; set; }   // populated by JOIN
        public int? Quantity { get; set; }          // populated by JOIN
        public double? AnomalyScore { get; set; }  // populated by JOIN
    }

    public class PipelineRun
    {
        public int RunId { get; set; }
        public DateTime RunDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public int TotalRecords { get; set; }
        public int AnomalyCount { get; set; }
        public int? DurationMs { get; set; }
        public string? Notes { get; set; }
    }
}
