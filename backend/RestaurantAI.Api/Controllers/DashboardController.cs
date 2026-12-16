using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantAI.Api.Data;
using RestaurantAI.Api.Services;

namespace RestaurantAI.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly CurrentUserService _current;

    public DashboardController(AppDbContext db, CurrentUserService current)
    {
        _db = db;
        _current = current;
    }

    private sealed record PairRecord(int ReviewID, DateTime ReviewDate, int AspectID, string AspectCode, string AspectName, string SentimentCode);

    private async Task<(List<Models.Review> Reviews, List<PairRecord> Pairs)> LoadFilteredDataAsync(
        int? restaurantId,
        string? dataOrigin,
        string? method,
        string dataMode, // "Effective" (mặc định) | "ApprovedOnly" | "RawAI"
        DateTime? fromDate,
        DateTime? toDate)
    {
        var allowedIds = await _current.GetAllowedRestaurantIdsAsync(User);
        var query = _db.Reviews
            .Include(r => r.Restaurant)
            .Include(r => r.OfficialAnalysis)
                .ThenInclude(a => a!.Items).ThenInclude(i => i.Aspect)
            .Include(r => r.OfficialAnalysis)
                .ThenInclude(a => a!.EffectiveLabels).ThenInclude(e => e.Aspect)
            .Where(r => r.RecordStatus == "Active")
            .AsQueryable();

        if (allowedIds != null)
            query = query.Where(r => allowedIds.Contains(r.RestaurantID));
        if (restaurantId.HasValue)
            query = query.Where(r => r.RestaurantID == restaurantId.Value);
        if (!string.IsNullOrWhiteSpace(dataOrigin))
            query = query.Where(r => r.DataOrigin == dataOrigin);
        if (fromDate.HasValue)
            query = query.Where(r => r.ReviewDate >= fromDate.Value);
        if (toDate.HasValue)
            query = query.Where(r => r.ReviewDate <= toDate.Value.Date.AddDays(1).AddSeconds(-1));

        var reviews = await query.ToListAsync();
        var pairs = new List<PairRecord>();

        foreach (var r in reviews)
        {
            var a = r.OfficialAnalysis;
            if (a == null || a.IsOutdated) continue;
            if (!string.IsNullOrWhiteSpace(method) && a.Method != method) continue;
            if (dataMode == "ApprovedOnly" && r.ReviewStatus is not ("Confirmed" or "Corrected")) continue;

            if (dataMode == "RawAI")
            {
                foreach (var it in a.Items)
                    pairs.Add(new PairRecord(r.ReviewID, r.ReviewDate, it.AspectID, it.Aspect.AspectCode, it.Aspect.AspectName, it.SentimentCode));
            }
            else
            {
                foreach (var eff in a.EffectiveLabels.Where(e => !e.IsRemoved))
                    pairs.Add(new PairRecord(r.ReviewID, r.ReviewDate, eff.AspectID, eff.Aspect.AspectCode, eff.Aspect.AspectName, eff.SentimentCode));
            }
        }

        return (reviews, pairs);
    }

    /// <summary>
    /// Module 6: Định nghĩa rõ chỉ số "Tỷ lệ cảm xúc" tổng quan:
    /// 1) aspectLevelSentiment: Tỷ lệ theo cặp khía cạnh–cảm xúc hiệu lực (chỉ số chính).
    /// 2) reviewLevelSentiment: Phân bố cảm xúc tổng hợp ở cấp đánh giá (Positive / Neutral / Negative / Mixed / NoAspect).
    /// </summary>
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(
        [FromQuery] int? restaurantId,
        [FromQuery] string? dataOrigin,
        [FromQuery] string? method,
        [FromQuery] string dataMode = "Effective",
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var (reviews, pairs) = await LoadFilteredDataAsync(restaurantId, dataOrigin, method, dataMode, fromDate, toDate);

        int totalReviews = reviews.Count;
        int analyzedReviews = reviews.Count(r => r.OfficialAnalysis != null && !r.OfficialAnalysis.IsOutdated);
        int pendingReviewCount = reviews.Count(r => r.OfficialAnalysis != null && !r.OfficialAnalysis.IsOutdated && r.ReviewStatus == "PendingReview");
        int needsReanalysisCount = reviews.Count(r => r.AnalysisStatus == "NeedsReanalysis");

        // 1) Tỷ lệ cảm xúc theo cặp khía cạnh - cảm xúc hiệu lực (Aspect-Sentiment Pair Ratio)
        int totalPairs = pairs.Count;
        int posPairs = pairs.Count(p => p.SentimentCode == "Positive");
        int neuPairs = pairs.Count(p => p.SentimentCode == "Neutral");
        int negPairs = pairs.Count(p => p.SentimentCode == "Negative");

        double Pct(int n, int d) => d == 0 ? 0.0 : Math.Round((double)n * 100.0 / d, 2);

        // 2) Phân bố cảm xúc cấp Review (Review-Level Rollup)
        int revPos = 0, revNeg = 0, revNeu = 0, revMixed = 0, revNoAspect = 0;
        var pairsByReview = pairs.GroupBy(p => p.ReviewID).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var r in reviews.Where(x => x.OfficialAnalysis != null && !x.OfficialAnalysis.IsOutdated))
        {
            if (!pairsByReview.TryGetValue(r.ReviewID, out var rPairs) || rPairs.Count == 0)
            {
                revNoAspect++;
                continue;
            }
            int p = rPairs.Count(x => x.SentimentCode == "Positive");
            int n = rPairs.Count(x => x.SentimentCode == "Negative");
            if (p > n) revPos++;
            else if (n > p) revNeg++;
            else if (p == 0 && n == 0) revNeu++;
            else revMixed++;
        }

        // Thống kê theo khía cạnh & khía cạnh tiêu cực nổi bật
        var aspectStats = pairs
            .GroupBy(p => new { p.AspectID, p.AspectCode, p.AspectName })
            .Select(g =>
            {
                int cnt = g.Count();
                int p = g.Count(x => x.SentimentCode == "Positive");
                int u = g.Count(x => x.SentimentCode == "Neutral");
                int n = g.Count(x => x.SentimentCode == "Negative");
                return new
                {
                    g.Key.AspectID,
                    g.Key.AspectCode,
                    g.Key.AspectName,
                    totalMentions = cnt,
                    mentionSharePct = Pct(cnt, totalPairs),
                    positive = p,
                    neutral = u,
                    negative = n,
                    positivePct = Pct(p, cnt),
                    neutralPct = Pct(u, cnt),
                    negativePct = Pct(n, cnt)
                };
            })
            .OrderByDescending(x => x.totalMentions)
            .ToList();

        var topNegativeAspects = aspectStats
            .Where(a => a.negative > 0)
            .OrderByDescending(a => a.negative)
            .ThenByDescending(a => a.negativePct)
            .Take(5)
            .ToList();

        // Xu hướng theo ngày
        var trends = pairs
            .GroupBy(p => p.ReviewDate.Date)
            .OrderBy(g => g.Key)
            .Select(g => new
            {
                date = g.Key.ToString("yyyy-MM-dd"),
                reviewCount = g.Select(x => x.ReviewID).Distinct().Count(),
                positive = g.Count(x => x.SentimentCode == "Positive"),
                neutral = g.Count(x => x.SentimentCode == "Neutral"),
                negative = g.Count(x => x.SentimentCode == "Negative")
            })
            .ToList();

        // Thống kê vận hành & doanh thu theo đơn hàng (Module 9)
        var allOrders = await _db.Orders.ToListAsync();
        var completedOrders = allOrders.Where(o => o.Status == "Completed").ToList();
        var activeOrdersCount = allOrders.Count(o => o.Status is "Pending" or "Preparing" or "Served");
        var totalTables = await _db.DiningTables.CountAsync(t => t.IsActive);
        var occupiedTables = await _db.DiningTables.CountAsync(t => t.IsActive && t.Status == "Occupied");

        var revenueByDate = completedOrders
            .GroupBy(o => (o.CompletedAt ?? o.CreatedAt).Date)
            .OrderBy(g => g.Key)
            .Select(g => new
            {
                date = g.Key.ToString("yyyy-MM-dd"),
                orderCount = g.Count(),
                revenue = g.Sum(x => x.TotalAmount)
            })
            .ToList();

        return Ok(new
        {
            dataMode,
            metricDefinition = "Tỷ lệ cảm xúc tổng quan chính được tính theo tỷ lệ các cặp (Khía cạnh – Cảm xúc) hiệu lực thuộc bản phân tích chính thức còn hiệu lực (IsOfficial=1, IsOutdated=0).",
            operations = new
            {
                completedRevenue = completedOrders.Sum(o => o.TotalAmount),
                completedOrderCount = completedOrders.Count,
                activeOrderCount = activeOrdersCount,
                totalOrderCount = allOrders.Count,
                occupiedTables,
                totalTables,
                revenueByDate
            },
            kpi = new
            {
                totalReviews,
                analyzedReviews,
                pendingReviewCount,
                needsReanalysisCount,
                totalEffectivePairs = totalPairs,
                ratedReviews = reviews.Count(r => r.Rating.HasValue),
                avgRating = reviews.Any(r => r.Rating.HasValue)
                    ? Math.Round(reviews.Where(r => r.Rating.HasValue).Average(r => (double)r.Rating!.Value), 2)
                    : 0.0
            },
            aspectLevelSentiment = new
            {
                totalPairs,
                positive = posPairs,
                neutral = neuPairs,
                negative = negPairs,
                positivePct = Pct(posPairs, totalPairs),
                neutralPct = Pct(neuPairs, totalPairs),
                negativePct = Pct(negPairs, totalPairs)
            },
            reviewLevelSentiment = new
            {
                analyzedReviews,
                positive = revPos,
                neutral = revNeu,
                negative = revNeg,
                mixed = revMixed,
                noAspect = revNoAspect
            },
            aspectStats,
            topNegativeAspects,
            trends
        });
    }

    [HttpGet("export-csv")]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] int? restaurantId,
        [FromQuery] string? dataOrigin,
        [FromQuery] string? method,
        [FromQuery] string dataMode = "Effective",
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var (reviews, pairs) = await LoadFilteredDataAsync(restaurantId, dataOrigin, method, dataMode, fromDate, toDate);
        var pairsByReview = pairs.GroupBy(p => p.ReviewID).ToDictionary(g => g.Key, g => g.ToList());

        var sb = new StringBuilder();
        sb.AppendLine("ReviewID,Restaurant,ReviewDate,DataOrigin,Source,AnalysisStatus,ReviewStatus,Method,EffectiveLabels");

        static string Esc(string? s) => $"\"{(s ?? string.Empty).Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ")}\"";

        foreach (var r in reviews.OrderByDescending(x => x.ReviewDate))
        {
            var labels = pairsByReview.TryGetValue(r.ReviewID, out var list)
                ? string.Join("; ", list.Select(x => $"{x.AspectCode}:{x.SentimentCode}"))
                : "";
            sb.AppendLine(string.Join(",",
                r.ReviewID,
                Esc(r.Restaurant.Name),
                r.ReviewDate.ToString("yyyy-MM-dd"),
                r.DataOrigin,
                Esc(r.Source),
                r.AnalysisStatus,
                r.ReviewStatus,
                r.OfficialAnalysis?.Method ?? "",
                Esc(labels)));
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"restaurant_reviews_report_{DateTime.UtcNow:yyyyMMdd}.csv");
    }
}
