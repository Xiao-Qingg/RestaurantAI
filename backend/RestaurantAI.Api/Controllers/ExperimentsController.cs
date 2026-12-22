using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantAI.Api.Data;
using RestaurantAI.Api.Models;
using RestaurantAI.Api.Services;

namespace RestaurantAI.Api.Controllers;

/// <summary>
/// Module 7 (đã tinh gọn theo nhận xét):
/// - Cắt bỏ chức năng huấn luyện từ giao diện web (huấn luyện & đánh giá chạy qua CLI scripts).
/// - Tập trung vào: lưu kết quả thử nghiệm + lưu dự đoán chi tiết từng mẫu (ExperimentPredictions) và so sánh Baseline vs LLM.
/// </summary>
[ApiController]
[Route("api/experiments")]
[Authorize]
public class ExperimentsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly CurrentUserService _current;

    public ExperimentsController(AppDbContext db, CurrentUserService current)
    {
        _db = db;
        _current = current;
    }

    public record ImportPredictionDto(
        string SampleKey,
        string ReviewText,
        string TrueLabelsJson,
        string PredictedLabelsJson,
        bool IsAspectExactMatch,
        bool IsFullExactMatch,
        int? LatencyMs,
        string? ErrorMessage);

    public record ImportExperimentRequest(
        string Name,
        string Method,
        string ModelVersion,
        string? PromptVersion,
        string DatasetVersion,
        string SplitName,
        int SampleCount,
        string? ParametersJson,
        string MetricsJson,
        decimal? AvgLatencyMs,
        decimal? ErrorRate,
        decimal? TotalApiCost,
        string? Notes,
        List<ImportPredictionDto>? Predictions);

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? method, [FromQuery] string? splitName)
    {
        if (!_current.HasPermission(User, "experiments.view"))
            return Forbid();

        var query = _db.ModelExperiments.AsQueryable();
        if (!string.IsNullOrWhiteSpace(method))
            query = query.Where(e => e.Method == method);
        if (!string.IsNullOrWhiteSpace(splitName))
            query = query.Where(e => e.SplitName == splitName);

        var items = await query
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => new
            {
                e.ExperimentID,
                e.Name,
                e.Method,
                e.ModelVersion,
                e.PromptVersion,
                e.DatasetVersion,
                e.SplitName,
                e.SampleCount,
                e.ParametersJson,
                e.MetricsJson,
                e.AvgLatencyMs,
                e.ErrorRate,
                e.TotalApiCost,
                e.Notes,
                e.CreatedAt,
                predictionCount = e.Predictions.Count
            })
            .ToListAsync();

        return Ok(items);
    }

    private static object BuildConfusionMatrix(IEnumerable<ExperimentPrediction> predictions)
    {
        var labels = new[] { "Negative", "Neutral", "Positive" };
        var idx = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["Negative"] = 0,
            ["Neutral"] = 1,
            ["Positive"] = 2
        };
        var matrix = new int[3][];
        for (int i = 0; i < 3; i++) matrix[i] = new int[3];
        int totalMatchedPairs = 0;

        foreach (var p in predictions)
        {
            try
            {
                using var tDoc = JsonDocument.Parse(string.IsNullOrWhiteSpace(p.TrueLabelsJson) ? "[]" : p.TrueLabelsJson);
                using var pDoc = JsonDocument.Parse(string.IsNullOrWhiteSpace(p.PredictedLabelsJson) ? "[]" : p.PredictedLabelsJson);

                var trueMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var el in tDoc.RootElement.EnumerateArray())
                {
                    if (el.TryGetProperty("aspect", out var a) && el.TryGetProperty("sentiment", out var s))
                        trueMap[a.GetString() ?? ""] = s.GetString() ?? "";
                }

                foreach (var el in pDoc.RootElement.EnumerateArray())
                {
                    if (el.TryGetProperty("aspect", out var a) && el.TryGetProperty("sentiment", out var s))
                    {
                        var asp = a.GetString() ?? "";
                        var predSent = s.GetString() ?? "";
                        if (trueMap.TryGetValue(asp, out var trueSent)
                            && idx.TryGetValue(trueSent, out var r)
                            && idx.TryGetValue(predSent, out var c))
                        {
                            matrix[r][c]++;
                            totalMatchedPairs++;
                        }
                    }
                }
            }
            catch
            {
                // Bỏ qua dòng JSON lỗi định dạng
            }
        }

        return new { labels, matrix, totalMatchedPairs };
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetDetail(int id, [FromQuery] bool onlyErrors = false)
    {
        if (!_current.HasPermission(User, "experiments.view"))
            return Forbid();

        var exp = await _db.ModelExperiments
            .Include(e => e.Predictions)
            .FirstOrDefaultAsync(e => e.ExperimentID == id);
        if (exp == null) return NotFound();

        var confusionMatrix = BuildConfusionMatrix(exp.Predictions);
        var preds = exp.Predictions.AsEnumerable();
        if (onlyErrors)
            preds = preds.Where(p => !p.IsFullExactMatch || !string.IsNullOrEmpty(p.ErrorMessage));

        return Ok(new
        {
            exp.ExperimentID,
            exp.Name,
            exp.Method,
            exp.ModelVersion,
            exp.PromptVersion,
            exp.DatasetVersion,
            exp.SplitName,
            exp.SampleCount,
            exp.ParametersJson,
            exp.MetricsJson,
            exp.AvgLatencyMs,
            exp.ErrorRate,
            exp.TotalApiCost,
            exp.Notes,
            exp.CreatedAt,
            confusionMatrix,
            predictions = preds.OrderBy(p => p.SampleKey).Select(p => new
            {
                p.PredictionID,
                p.SampleKey,
                p.ReviewText,
                p.TrueLabelsJson,
                p.PredictedLabelsJson,
                p.IsAspectExactMatch,
                p.IsFullExactMatch,
                p.LatencyMs,
                p.ErrorMessage
            })
        });
    }

    [HttpGet("compare")]
    public async Task<IActionResult> Compare([FromQuery] int leftId, [FromQuery] int rightId)
    {
        if (!_current.HasPermission(User, "experiments.view"))
            return Forbid();

        var left = await _db.ModelExperiments.Include(e => e.Predictions).FirstOrDefaultAsync(e => e.ExperimentID == leftId);
        var right = await _db.ModelExperiments.Include(e => e.Predictions).FirstOrDefaultAsync(e => e.ExperimentID == rightId);
        if (left == null || right == null)
            return NotFound(new { message = "Không tìm thấy một trong hai thử nghiệm cần so sánh." });

        var rightMap = right.Predictions.ToDictionary(p => p.SampleKey, p => p);
        var pairedSamples = left.Predictions.OrderBy(p => p.SampleKey).Select(lp =>
        {
            rightMap.TryGetValue(lp.SampleKey, out var rp);
            return new
            {
                lp.SampleKey,
                lp.ReviewText,
                lp.TrueLabelsJson,
                leftPredictedJson = lp.PredictedLabelsJson,
                leftFullMatch = lp.IsFullExactMatch,
                rightPredictedJson = rp?.PredictedLabelsJson,
                rightFullMatch = rp?.IsFullExactMatch
            };
        }).ToList();

        return Ok(new
        {
            left = new { left.ExperimentID, left.Name, left.Method, left.ModelVersion, left.PromptVersion, left.MetricsJson, left.AvgLatencyMs, left.ErrorRate, left.TotalApiCost, confusionMatrix = BuildConfusionMatrix(left.Predictions) },
            right = new { right.ExperimentID, right.Name, right.Method, right.ModelVersion, right.PromptVersion, right.MetricsJson, right.AvgLatencyMs, right.ErrorRate, right.TotalApiCost, confusionMatrix = BuildConfusionMatrix(right.Predictions) },
            pairedSamples
        });
    }

    [HttpPost("import")]
    public async Task<IActionResult> ImportExperiment([FromBody] ImportExperimentRequest req)
    {
        if (!_current.HasPermission(User, "experiments.manage"))
            return Forbid();

        if (req.Method is not ("Baseline" or "LLM"))
            return BadRequest(new { message = "Method chỉ chấp nhận 'Baseline' hoặc 'LLM'." });

        var exp = new ModelExperiment
        {
            Name = req.Name.Trim(),
            Method = req.Method,
            ModelVersion = req.ModelVersion.Trim(),
            PromptVersion = req.PromptVersion?.Trim(),
            DatasetVersion = req.DatasetVersion.Trim(),
            SplitName = string.IsNullOrWhiteSpace(req.SplitName) ? "test" : req.SplitName.Trim(),
            SampleCount = req.SampleCount,
            ParametersJson = req.ParametersJson,
            MetricsJson = req.MetricsJson,
            AvgLatencyMs = req.AvgLatencyMs,
            ErrorRate = req.ErrorRate,
            TotalApiCost = req.TotalApiCost,
            Notes = req.Notes
        };
        _db.ModelExperiments.Add(exp);
        await _db.SaveChangesAsync();

        if (req.Predictions != null && req.Predictions.Count > 0)
        {
            foreach (var p in req.Predictions)
            {
                _db.ExperimentPredictions.Add(new ExperimentPrediction
                {
                    ExperimentID = exp.ExperimentID,
                    SampleKey = p.SampleKey,
                    ReviewText = p.ReviewText,
                    TrueLabelsJson = p.TrueLabelsJson,
                    PredictedLabelsJson = p.PredictedLabelsJson,
                    IsAspectExactMatch = p.IsAspectExactMatch,
                    IsFullExactMatch = p.IsFullExactMatch,
                    LatencyMs = p.LatencyMs,
                    ErrorMessage = p.ErrorMessage
                });
            }
            await _db.SaveChangesAsync();
        }

        await _current.LogActivityAsync(_current.GetUserId(User), "IMPORT_EXPERIMENT", "ModelExperiment", exp.ExperimentID.ToString(),
            $"{exp.Name} ({exp.Predictions.Count} dự đoán)");

        return Ok(new { exp.ExperimentID, predictionCount = req.Predictions?.Count ?? 0, message = "Đã lưu kết quả thử nghiệm và dự đoán mẫu." });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!_current.HasPermission(User, "experiments.manage"))
            return Forbid();

        var exp = await _db.ModelExperiments.FindAsync(id);
        if (exp == null) return NotFound();

        _db.ModelExperiments.Remove(exp);
        await _db.SaveChangesAsync();
        await _current.LogActivityAsync(_current.GetUserId(User), "DELETE_EXPERIMENT", "ModelExperiment", id.ToString());
        return Ok(new { message = "Đã xóa thử nghiệm." });
    }
}
