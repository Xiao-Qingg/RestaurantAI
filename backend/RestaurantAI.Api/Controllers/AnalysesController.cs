using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantAI.Api.Data;
using RestaurantAI.Api.Models;
using RestaurantAI.Api.Services;

namespace RestaurantAI.Api.Controllers;

[ApiController]
[Route("api/analyses")]
[Authorize]
public class AnalysesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly CurrentUserService _current;
    private readonly AiClientService _aiClient;

    public AnalysesController(AppDbContext db, CurrentUserService current, AiClientService aiClient)
    {
        _db = db;
        _current = current;
        _aiClient = aiClient;
    }

    public record AnalyzeSingleRequest(string? Method); // "Baseline" | "LLM" | "Both"
    public record AnalyzeBatchRequest(List<int> ReviewIds, string? Method);

    private async Task<string> ResolveMethodAsync(string? method)
    {
        if (method is "Baseline" or "LLM" or "Both") return method;
        var setting = await _db.SystemSettings.FindAsync("DefaultAnalysisMethod");
        return setting?.SettingValue is "LLM" ? "LLM" : "Baseline";
    }

    private async Task<AIAnalysis> ExecuteSingleMethodAsync(Review review, string method, List<AspectCategory> activeAspects, int actorId)
    {
        var aspectLookup = activeAspects.ToDictionary(a => a.AspectCode, a => a.AspectID, StringComparer.OrdinalIgnoreCase);

        var aiReq = new AiAnalyzeRequestDto
        {
            ReviewId = review.ReviewID,
            Text = review.ReviewText,
            Method = method,
            AllowedAspects = activeAspects.Select(a => new AiAspectDefinitionDto
            {
                AspectCode = a.AspectCode,
                AspectName = a.AspectName,
                Description = a.Description
            }).ToList()
        };

        // State Diagram: chuyển sang trạng thái Analyzing trước khi gọi AI Service
        review.AnalysisStatus = "Analyzing";
        review.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var startedAt = DateTime.UtcNow;
        var aiRes = await _aiClient.AnalyzeAsync(aiReq);

        var analysis = new AIAnalysis
        {
            ReviewID = review.ReviewID,
            Method = method,
            ModelVersion = string.IsNullOrWhiteSpace(aiRes.ModelVersion) ? "unknown" : aiRes.ModelVersion,
            PromptVersion = aiRes.PromptVersion,
            ReviewContentVersion = review.ContentVersion,
            Status = aiRes.Status is "Completed" or "CompletedEmpty" or "Failed" ? aiRes.Status : "Failed",
            IsOfficial = false,
            IsOutdated = false,
            SentenceCount = aiRes.SentenceCount,
            SentencesJson = JsonSerializer.Serialize(aiRes.Sentences),
            LatencyMs = aiRes.LatencyMs,
            EstimatedCost = aiRes.EstimatedCost,
            RawResponse = aiRes.RawResponse,
            ErrorMessage = aiRes.ErrorMessage,
            CreatedBy = actorId,
            StartedAt = startedAt,
            CompletedAt = DateTime.UtcNow
        };

        _db.AIAnalyses.Add(analysis);
        await _db.SaveChangesAsync();

        // Lưu dự đoán gốc (AIAnalysisItems - immutable) và khởi tạo nhãn hiệu lực duy nhất (không trùng cặp Aspect+Sentiment)
        var seenEffective = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var it in aiRes.Items)
        {
            if (!aspectLookup.TryGetValue(it.AspectCode, out var aspectId)) continue;
            if (it.Sentiment is not ("Negative" or "Neutral" or "Positive")) continue;

            var aiItem = new AIAnalysisItem
            {
                AnalysisID = analysis.AnalysisID,
                SentenceIndex = it.SentenceIndex,
                SentenceText = it.SentenceText,
                AspectID = aspectId,
                SentimentCode = it.Sentiment,
                Confidence = it.Confidence,
                EvidenceText = it.EvidenceText
            };
            _db.AIAnalysisItems.Add(aiItem);
            await _db.SaveChangesAsync();

            if (seenEffective.Add($"{aspectId}|{it.Sentiment}"))
            {
                _db.EffectiveAnalysisLabels.Add(new EffectiveAnalysisLabel
                {
                    AnalysisID = analysis.AnalysisID,
                    SourceAnalysisItemID = aiItem.AnalysisItemID,
                    AspectID = aspectId,
                    SentimentCode = it.Sentiment,
                    OriginType = "AIOriginal",
                    IsRemoved = false,
                    EvidenceText = it.EvidenceText,
                    LastUpdatedBy = actorId,
                    LastUpdatedAt = DateTime.UtcNow
                });
            }
        }
        await _db.SaveChangesAsync();

        // Quy tắc kết quả chính thức (Module 4):
        // - Nếu thất bại: chỉ cập nhật AnalysisStatus = Failed nếu chưa có bản chính thức hợp lệ.
        // - Nếu thành công (Completed / CompletedEmpty):
        //   Tự động đặt làm kết quả chính thức nếu chưa có bản chính thức, hoặc bản cũ đã Outdated,
        //   hoặc bản cũ chưa được Manager duyệt (PendingReview / NotApplicable).
        if (analysis.Status is "Completed" or "CompletedEmpty")
        {
            var currentOfficial = await _db.AIAnalyses
                .FirstOrDefaultAsync(a => a.ReviewID == review.ReviewID && a.IsOfficial);

            // BR04 (Module 6): Nếu đã có một bản phân tích chính thức hợp lệ của phiên bản nội dung hiện tại
            // (ví dụ Baseline đã chạy xong), KHÔNG tự động ghi đè bằng lần chạy tiếp theo (ví dụ LLM);
            // Manager sẽ chủ động đối chiếu và chọn kết quả chính thức qua SetOfficial.
            bool shouldPromote =
                currentOfficial == null ||
                currentOfficial.IsOutdated ||
                currentOfficial.ReviewContentVersion < review.ContentVersion;

            if (shouldPromote)
            {
                if (currentOfficial != null)
                {
                    currentOfficial.IsOfficial = false;
                    await _db.SaveChangesAsync();
                }

                analysis.IsOfficial = true;
                review.OfficialAnalysisID = analysis.AnalysisID;
                review.AnalysisStatus = analysis.Status == "CompletedEmpty" ? "AnalyzedEmpty" : "Analyzed";
                review.ReviewStatus = analysis.Status == "CompletedEmpty" ? "PendingReview" : "PendingReview";
                review.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
            }
        }
        else if (review.OfficialAnalysisID == null || review.AnalysisStatus == "NeedsReanalysis")
        {
            review.AnalysisStatus = "Failed";
            review.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        return analysis;
    }

    [HttpPost("reviews/{reviewId:int}")]
    public async Task<IActionResult> AnalyzeSingle(int reviewId, [FromBody] AnalyzeSingleRequest? req)
    {
        if (!_current.HasPermission(User, "ai.analyze"))
            return Forbid();

        var review = await _db.Reviews.FindAsync(reviewId);
        if (review == null) return NotFound();
        if (!await _current.CanAccessRestaurantAsync(User, review.RestaurantID))
            return Forbid();

        var method = await ResolveMethodAsync(req?.Method);
        var activeAspects = await _db.AspectCategories.Where(a => a.IsActive).OrderBy(a => a.DisplayOrder).ToListAsync();
        var actorId = _current.GetUserId(User);

        var created = new List<AIAnalysis>();
        if (method == "Both")
        {
            created.Add(await ExecuteSingleMethodAsync(review, "Baseline", activeAspects, actorId));
            created.Add(await ExecuteSingleMethodAsync(review, "LLM", activeAspects, actorId));
        }
        else
        {
            created.Add(await ExecuteSingleMethodAsync(review, method, activeAspects, actorId));
        }

        await _current.LogActivityAsync(actorId, "ANALYZE_REVIEW", "Review", reviewId.ToString(), $"Method={method}");

        return Ok(new
        {
            reviewId,
            review.AnalysisStatus,
            review.ReviewStatus,
            review.OfficialAnalysisID,
            analyses = created.Select(a => new
            {
                a.AnalysisID,
                a.Method,
                a.ModelVersion,
                a.Status,
                a.IsOfficial,
                a.SentenceCount,
                a.LatencyMs,
                a.ErrorMessage
            })
        });
    }

    [HttpPost("batch")]
    public async Task<IActionResult> AnalyzeBatch([FromBody] AnalyzeBatchRequest req)
    {
        if (!_current.HasPermission(User, "ai.analyze"))
            return Forbid();

        if (req.ReviewIds == null || req.ReviewIds.Count == 0)
            return BadRequest(new { message = "Vui lòng chọn ít nhất 1 đánh giá để phân tích." });

        var maxSetting = await _db.SystemSettings.FindAsync("MaxBatchSize");
        int maxBatch = int.TryParse(maxSetting?.SettingValue, out var m) ? m : 100;
        var ids = req.ReviewIds.Distinct().Take(maxBatch).ToList();

        var allowedIds = await _current.GetAllowedRestaurantIdsAsync(User);
        var reviews = await _db.Reviews
            .Where(r => ids.Contains(r.ReviewID) && r.RecordStatus == "Active")
            .ToListAsync();

        if (allowedIds != null)
            reviews = reviews.Where(r => allowedIds.Contains(r.RestaurantID)).ToList();

        var method = await ResolveMethodAsync(req.Method);
        if (method == "Both") method = "Baseline"; // Batch mặc định chạy 1 phương pháp rõ ràng

        var activeAspects = await _db.AspectCategories.Where(a => a.IsActive).OrderBy(a => a.DisplayOrder).ToListAsync();
        var actorId = _current.GetUserId(User);

        int completed = 0, emptyCount = 0, failed = 0;
        var details = new List<object>();

        foreach (var review in reviews)
        {
            var res = await ExecuteSingleMethodAsync(review, method, activeAspects, actorId);
            if (res.Status == "Completed") completed++;
            else if (res.Status == "CompletedEmpty") emptyCount++;
            else failed++;

            details.Add(new
            {
                review.ReviewID,
                res.AnalysisID,
                res.Status,
                res.IsOfficial,
                res.LatencyMs,
                res.ErrorMessage
            });
        }

        await _current.LogActivityAsync(actorId, "ANALYZE_BATCH", "Review", null,
            $"Method={method}, Total={reviews.Count}, Completed={completed}, Empty={emptyCount}, Failed={failed}");

        return Ok(new
        {
            method,
            total = reviews.Count,
            completed,
            emptyCount,
            failed,
            details
        });
    }

    /// <summary>
    /// Module 4: Cho phép quản lý chủ động chọn một bản phân tích thành công (Baseline hoặc LLM) làm kết quả chính thức.
    /// </summary>
    [HttpPost("{analysisId:int}/set-official")]
    public async Task<IActionResult> SetOfficial(int analysisId)
    {
        if (!_current.HasPermission(User, "ai.analyze"))
            return Forbid();

        var target = await _db.AIAnalyses
            .Include(a => a.Review)
            .Include(a => a.Corrections)
            .FirstOrDefaultAsync(a => a.AnalysisID == analysisId);

        if (target == null) return NotFound();
        if (!await _current.CanAccessRestaurantAsync(User, target.Review.RestaurantID))
            return Forbid();

        if (target.Status is not ("Completed" or "CompletedEmpty"))
            return BadRequest(new { message = "Chỉ có thể đặt bản phân tích thành công làm kết quả chính thức." });

        var others = await _db.AIAnalyses
            .Where(a => a.ReviewID == target.ReviewID && a.IsOfficial && a.AnalysisID != analysisId)
            .ToListAsync();

        foreach (var o in others) o.IsOfficial = false;
        await _db.SaveChangesAsync();

        target.IsOfficial = true;
        target.Review.OfficialAnalysisID = target.AnalysisID;
        target.Review.AnalysisStatus = target.IsOutdated
            ? "NeedsReanalysis"
            : (target.Status == "CompletedEmpty" ? "AnalyzedEmpty" : "Analyzed");

        if (target.Corrections.Any(c => c.ActionType is "AddLabel" or "ModifyLabel" or "RemoveLabel"))
            target.Review.ReviewStatus = "Corrected";
        else if (target.Corrections.Any(c => c.ActionType is "Confirm" or "BulkConfirm"))
            target.Review.ReviewStatus = "Confirmed";
        else
            target.Review.ReviewStatus = "PendingReview";

        target.Review.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _current.LogActivityAsync(_current.GetUserId(User), "SET_OFFICIAL_ANALYSIS", "AIAnalysis", analysisId.ToString(), $"ReviewID={target.ReviewID}, Method={target.Method}");
        return Ok(new { message = $"Đã đặt bản phân tích #{analysisId} ({target.Method}) làm kết quả chính thức." });
    }
}
