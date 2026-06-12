// Services/AnomalyDetectionService.cs
// Statistical anomaly detection using z-score analysis.
// Flags entries where quantity or price deviates heavily from recent history.

using DataPipelineOptimizer.Models;

namespace DataPipelineOptimizer.Services
{
    public interface IAnomalyDetectionService
    {
        Task<(double Score, string? Reason)> EvaluateAsync(
            int productId, int quantity, decimal unitCost,
            IEnumerable<DataEntry> recentEntries);
    }

    public class AnomalyDetectionService : IAnomalyDetectionService
    {
        private const double AnomalyThreshold = 0.7;

        public Task<(double Score, string? Reason)> EvaluateAsync(
            int productId,
            int quantity,
            decimal unitCost,
            IEnumerable<DataEntry> recentEntries)
        {
            var productEntries = recentEntries
                .Where(e => e.ProductId == productId && !e.IsAnomalous)
                .ToList();

            // Not enough history to make a judgment
            if (productEntries.Count < 5)
                return Task.FromResult((0.0, (string?)null));

            double score = 0.0;
            string? reason = null;

            // ── Check 1: Quantity spike (3-sigma rule) ────────
            var quantities = productEntries.Select(e => (double)e.Quantity).ToList();
            double qMean   = quantities.Average();
            double qStdDev = StdDev(quantities);

            if (qStdDev > 0)
            {
                double zScore = Math.Abs(quantity - qMean) / qStdDev;
                if (zScore > 3.0)
                {
                    score  = Math.Min(1.0, 0.5 + (zScore - 3.0) * 0.1);
                    reason = "QuantitySpike";
                }
            }

            // ── Check 2: Price deviation (2.5-sigma) ──────────
            var costs    = productEntries.Select(e => (double)e.UnitCost).ToList();
            double cMean = costs.Average();
            double cStd  = StdDev(costs);

            if (cStd > 0)
            {
                double zCost      = Math.Abs((double)unitCost - cMean) / cStd;
                double priceScore = Math.Min(1.0, 0.45 + (zCost - 2.5) * 0.1);
                if (zCost > 2.5 && priceScore > score)
                {
                    score  = priceScore;
                    reason = "PriceDeviation";
                }
            }

            return Task.FromResult((
                Math.Round(score, 4),
                score >= AnomalyThreshold ? reason : null
            ));
        }

        private static double StdDev(IEnumerable<double> values)
        {
            var list     = values.ToList();
            double mean  = list.Average();
            double variance = list.Average(v => Math.Pow(v - mean, 2));
            return Math.Sqrt(variance);
        }
    }
}
