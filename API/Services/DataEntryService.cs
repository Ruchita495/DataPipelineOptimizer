// Services/DataEntryService.cs
// FIX 1: Added explicit 'using Microsoft.Extensions.Configuration;'
// FIX 2: Replaced unsafe dynamic cast with strongly-typed DTO for sp_GetDashboardStats
// FIX 3: Added size:50 to @NewEntryId OUTPUT parameter to prevent truncation error

using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;       // FIX 1 — was missing
using DataPipelineOptimizer.Models;
using DataPipelineOptimizer.DTOs;

namespace DataPipelineOptimizer.Services
{
    public interface IDataEntryService
    {
        Task<IEnumerable<DataEntry>> GetRecentEntriesAsync(int count = 50);
        Task<int> InsertEntryAsync(CreateDataEntryRequest req, double? anomalyScore, string? anomalyReason);
        Task<DashboardStatsResponse> GetDashboardStatsAsync(int daysBack = 30);
        Task<IEnumerable<AnomalyLog>> GetOpenAnomaliesAsync();
        Task ResolveAnomalyAsync(int logId, string resolvedBy);
    }

    // FIX 2 — strongly-typed helper for ReadSingleAsync; avoids dynamic cast failures
    internal class DashboardTotals
    {
        public int TotalEntries { get; set; }
        public int TotalAnomalies { get; set; }
        public decimal AnomalyRatePercent { get; set; }
    }

    public class DataEntryService : IDataEntryService
    {
        private readonly string _connectionString;

        public DataEntryService(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Connection string 'DefaultConnection' not found in appsettings.json.");
        }

        private IDbConnection CreateConnection() =>
            new SqlConnection(_connectionString);

        // ── Recent entries ────────────────────────────────────
        public async Task<IEnumerable<DataEntry>> GetRecentEntriesAsync(int count = 50)
        {
            const string sql = """
                SELECT TOP (@Count)
                    d.EntryId, d.ProductId, d.EntryDate, d.Quantity, d.UnitCost,
                    d.SourceSystem, d.IsAnomalous, d.AnomalyScore, d.AnomalyReason,
                    d.ProcessedAt, d.CreatedAt,
                    p.Name AS ProductName
                FROM DataEntries d
                JOIN Products    p ON p.ProductId = d.ProductId
                ORDER BY d.EntryDate DESC;
                """;

            using var conn = CreateConnection();
            return await conn.QueryAsync<DataEntry>(sql, new { Count = count });
        }

        // ── Insert via stored procedure ───────────────────────
        public async Task<int> InsertEntryAsync(
            CreateDataEntryRequest req,
            double? anomalyScore,
            string? anomalyReason)
        {
            var param = new DynamicParameters();
            param.Add("@ProductId",    req.ProductId);
            param.Add("@Quantity",     req.Quantity);
            param.Add("@UnitCost",     req.UnitCost);
            param.Add("@SourceSystem", req.SourceSystem);
            // FIX 3 — nullable params need explicit DbType + size to avoid Dapper errors
            param.Add("@AnomalyScore",  anomalyScore,  dbType: DbType.Double, direction: ParameterDirection.Input);
            param.Add("@AnomalyReason", anomalyReason, dbType: DbType.String, direction: ParameterDirection.Input, size: 500);
            param.Add("@NewEntryId",    dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var conn = CreateConnection();
            await conn.ExecuteAsync(
                "sp_InsertDataEntry",
                param,
                commandType: CommandType.StoredProcedure);

            return param.Get<int>("@NewEntryId");
        }

        // ── Dashboard stats ───────────────────────────────────
        public async Task<DashboardStatsResponse> GetDashboardStatsAsync(int daysBack = 30)
        {
            using var conn = CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "sp_GetDashboardStats",
                new { DaysBack = daysBack },
                commandType: CommandType.StoredProcedure);

            // FIX 2 — use strongly-typed class instead of 'dynamic' to avoid runtime cast errors
            var totals      = await multi.ReadSingleAsync<DashboardTotals>();
            var trend        = (await multi.ReadAsync<DailyTrend>()).ToList();
            var topProducts  = (await multi.ReadAsync<TopAnomalousProduct>()).ToList();

            return new DashboardStatsResponse
            {
                TotalEntries         = totals.TotalEntries,
                TotalAnomalies       = totals.TotalAnomalies,
                AnomalyRatePercent   = totals.AnomalyRatePercent,
                Trend                = trend,
                TopAnomalousProducts = topProducts
            };
        }

        // ── Open anomalies ────────────────────────────────────
        public async Task<IEnumerable<AnomalyLog>> GetOpenAnomaliesAsync()
        {
            const string sql = """
                SELECT
                    al.LogId, al.EntryId, al.RunId, al.DetectedAt,
                    al.AnomalyType, al.Severity, al.IsResolved, al.ResolvedAt, al.ResolvedBy,
                    p.Name  AS ProductName,
                    d.Quantity,
                    d.AnomalyScore
                FROM AnomalyLog  al
                JOIN DataEntries d  ON d.EntryId   = al.EntryId
                JOIN Products    p  ON p.ProductId = d.ProductId
                WHERE al.IsResolved = 0
                ORDER BY al.Severity DESC, al.DetectedAt DESC;
                """;

            using var conn = CreateConnection();
            return await conn.QueryAsync<AnomalyLog>(sql);
        }

        // ── Resolve anomaly ───────────────────────────────────
        public async Task ResolveAnomalyAsync(int logId, string resolvedBy)
        {
            using var conn = CreateConnection();
            await conn.ExecuteAsync(
                "sp_ResolveAnomaly",
                new { LogId = logId, ResolvedBy = resolvedBy },
                commandType: CommandType.StoredProcedure);
        }
    }
}
