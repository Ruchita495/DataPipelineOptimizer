// Controllers/Controllers.cs
// FIX: Added 'using Microsoft.AspNetCore.Mvc;' explicitly
// (ImplicitUsings covers most things but not always MVC in multi-file setups)

using Microsoft.AspNetCore.Mvc;
using DataPipelineOptimizer.DTOs;
using DataPipelineOptimizer.Services;

namespace DataPipelineOptimizer.Controllers
{
    // ── /api/entries ─────────────────────────────────────────
    [ApiController]
    [Route("api/[controller]")]
    public class EntriesController : ControllerBase
    {
        private readonly IDataEntryService _dataService;
        private readonly IAnomalyDetectionService _mlService;

        public EntriesController(
            IDataEntryService dataService,
            IAnomalyDetectionService mlService)
        {
            _dataService = dataService;
            _mlService   = mlService;
        }

        // GET /api/entries?count=50
        [HttpGet]
        public async Task<IActionResult> GetRecent([FromQuery] int count = 50)
        {
            var entries = await _dataService.GetRecentEntriesAsync(count);
            return Ok(ApiResponse<object>.Ok(entries));
        }

        // POST /api/entries
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateDataEntryRequest req)
        {
            if (req.Quantity <= 0 || req.UnitCost <= 0)
                return BadRequest(ApiResponse<object>.Fail("Quantity and UnitCost must be positive."));

            var recent = await _dataService.GetRecentEntriesAsync(200);

            var (score, reason) = await _mlService.EvaluateAsync(
                req.ProductId, req.Quantity, req.UnitCost, recent);

            int newId = await _dataService.InsertEntryAsync(req, score, reason);

            return Ok(ApiResponse<object>.Ok(new
            {
                EntryId       = newId,
                AnomalyScore  = score,
                AnomalyReason = reason,
                IsFlagged     = score > 0.7
            }));
        }
    }

    // ── /api/dashboard ───────────────────────────────────────
    [ApiController]
    [Route("api/[controller]")]
    public class DashboardController : ControllerBase
    {
        private readonly IDataEntryService _dataService;

        public DashboardController(IDataEntryService dataService)
            => _dataService = dataService;

        // GET /api/dashboard/stats?daysBack=30
        [HttpGet("stats")]
        public async Task<IActionResult> GetStats([FromQuery] int daysBack = 30)
        {
            var stats = await _dataService.GetDashboardStatsAsync(daysBack);
            return Ok(ApiResponse<DashboardStatsResponse>.Ok(stats));
        }
    }

    // ── /api/anomalies ───────────────────────────────────────
    [ApiController]
    [Route("api/[controller]")]
    public class AnomaliesController : ControllerBase
    {
        private readonly IDataEntryService _dataService;

        public AnomaliesController(IDataEntryService dataService)
            => _dataService = dataService;

        // GET /api/anomalies
        [HttpGet]
        public async Task<IActionResult> GetOpen()
        {
            var anomalies = await _dataService.GetOpenAnomaliesAsync();
            return Ok(ApiResponse<object>.Ok(anomalies));
        }

        // PUT /api/anomalies/{id}/resolve
        [HttpPut("{id}/resolve")]
        public async Task<IActionResult> Resolve(
            int id,
            [FromBody] ResolveAnomalyRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.ResolvedBy))
                return BadRequest(ApiResponse<object>.Fail("ResolvedBy is required."));

            await _dataService.ResolveAnomalyAsync(id, req.ResolvedBy);
            return Ok(ApiResponse<object>.Ok(new { Resolved = true }));
        }
    }
}
