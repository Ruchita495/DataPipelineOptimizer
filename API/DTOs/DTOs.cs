// DTOs/DTOs.cs — shapes sent to/from the API

namespace DataPipelineOptimizer.DTOs
{
    public class CreateDataEntryRequest
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitCost { get; set; }
        public string SourceSystem { get; set; } = "API";
    }

    public class DataEntryResponse
    {
        public int EntryId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public DateTime EntryDate { get; set; }
        public int Quantity { get; set; }
        public decimal UnitCost { get; set; }
        public string SourceSystem { get; set; } = string.Empty;
        public bool IsAnomalous { get; set; }
        public double? AnomalyScore { get; set; }
        public string? AnomalyReason { get; set; }
    }

    public class DashboardStatsResponse
    {
        public int TotalEntries { get; set; }
        public int TotalAnomalies { get; set; }
        public decimal AnomalyRatePercent { get; set; }
        public List<DailyTrend> Trend { get; set; } = new();
        public List<TopAnomalousProduct> TopAnomalousProducts { get; set; } = new();
    }

    public class DailyTrend
    {
        public DateTime Day { get; set; }
        public int Entries { get; set; }
        public int Anomalies { get; set; }
    }

    public class TopAnomalousProduct
    {
        public string ProductName { get; set; } = string.Empty;
        public int AnomalyCount { get; set; }
    }

    public class ResolveAnomalyRequest
    {
        public string ResolvedBy { get; set; } = string.Empty;
    }

    // Generic API wrapper — every endpoint returns this shape
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public T? Data { get; set; }

        public static ApiResponse<T> Ok(T data) =>
            new() { Success = true, Data = data };

        public static ApiResponse<T> Fail(string msg) =>
            new() { Success = false, Message = msg };
    }
}
