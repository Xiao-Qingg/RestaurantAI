using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantAI.Api.Data;
using RestaurantAI.Api.Models;
using RestaurantAI.Api.Services;

namespace RestaurantAI.Api.Controllers;

[ApiController]
[Route("api/corrections")]
[Authorize]
public class CorrectionsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly CurrentUserService _current;

    public CorrectionsController(AppDbContext db, CurrentUserService current)
    {
        _db = db;
        _current = current;
    }

    public record ConfirmRequest(string? Note);
    public record BulkConfirmRequest(List<int> AnalysisIds, string? Note);
    public record AddLabelRequest(int AspectID, string SentimentCode, string? EvidenceText, string? Note);
    public record ModifyLabelRequest(int AspectID, string SentimentCode, string? Note);
    public record RemoveLabelRequest(string? Note);

    [HttpGet("queue")]
    public async Task<IActionResult> GetQueue(
        [FromQuery] int? restaurantId,
        [FromQuery] string? reviewStatus, // PendingReview | Confirmed | Corrected | All
        [FromQuery] string? method,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (!_current.HasPermission(User, "corrections.review"))
            return Forbid();

        var allowedIds = await _current.GetAllowedRestaurantIdsAsync(User);
        var query = _db.Reviews
            .Include(r => r.Restaurant)
            .Include(r => r.OfficialAnalysis)
                .ThenInclude(a => a!.EffectiveLabels.Where(e => !e.IsRemoved))
                    .ThenInclude(e => e.Aspect)
            .Include(r => r.OfficialAnalysis)
                .ThenInclude(a => a!.Items)
                    .ThenInclude(i => i.Aspect)
            .Where(r => r.RecordStatus == "Active" && r.OfficialAnalysisID != null)
            .AsQueryable();

        if (allowedIds != null)
            query = query.Where(r => allowedIds.Contains(r.RestaurantID));

        if (restaurantId.HasValue)
            query = query.Where(r => r.RestaurantID == restaurantId.Value);

        if (!string.IsNullOrWhiteSpace(reviewStatus) && reviewStatus != "All")
            query = query.Where(r => r.ReviewStatus == reviewStatus);

        if (!string.IsNullOrWhiteSpace(method))
            query = query.Where(r => r.OfficialAnalysis != null && r.OfficialAnalysis.Method == method);

        var total = await query.CountAsync();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var items = await query
            .OrderBy(r => r.ReviewStatus == "PendingReview" ? 0 : 1)
            .ThenByDescending(r => r.ReviewDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new
            {
                r.ReviewID,
                analysisId = r.OfficialAnalysisID!.Value,
                r.RestaurantID,
                restaurantName = r.Restaurant.Name,
                r.ReviewText,
                r.ReviewDate,
                r.AnalysisStatus,
                r.ReviewStatus,
                method = r.OfficialAnalysis!.Method,
                modelVersion = r.OfficialAnalysis.ModelVersion,
                isOutdated = r.OfficialAnalysis.IsOutdated,
                aiOriginalCount = r.OfficialAnalysis.Items.Count,
                effectiveLabels = r.OfficialAnalysis.EffectiveLabels
                    .Where(e => !e.IsRemoved)
                    .Select(e => new
                    {
                        e.EffectiveLabelID,
                        e.AspectID,
                        aspectCode = e.Aspect.AspectCode,
                        aspectName = e.Aspect.AspectName,
                        e.SentimentCode,
                        e.OriginType
                    }).ToList()
            })
            .ToListAsync();

        return Ok(new { total, page, pageSize, items });
    }

    [HttpGet("{analysisId:int}")]
    public async Task<IActionResult> GetAnalysisForCorrection(int analysisId)
    {
        if (!_current.HasPermission(User, "corrections.review"))
            return Forbid();

        var analysis = await _db.AIAnalyses
            .Include(a => a.Review).ThenInclude(r => r.Restaurant)
            .Include(a => a.Items).ThenInclude(i => i.Aspect)
            .Include(a => a.EffectiveLabels).ThenInclude(e => e.Aspect)
            .Include(a => a.Corrections).ThenInclude(c => c.CorrectedByUser)
            .FirstOrDefaultAsync(a => a.AnalysisID == analysisId);

        if (analysis == null) return NotFound();
        if (!await _current.CanAccessRestaurantAsync(User, analysis.Review.RestaurantID))
            return Forbid();

        var aspectsMap = await _db.AspectCategories.ToDictionaryAsync(a => a.AspectID, a => a.AspectName);

        var siblingAnalyses = await _db.AIAnalyses
            .Include(a => a.Items).ThenInclude(i => i.Aspect)
            .Where(a => a.ReviewID == analysis.ReviewID)
            .OrderByDescending(a => a.StartedAt)
            .ToListAsync();

        return Ok(new
        {
            analysis.AnalysisID,
            analysis.ReviewID,
            restaurantName = analysis.Review.Restaurant.Name,
            reviewText = analysis.Review.ReviewText,
            reviewDate = analysis.Review.ReviewDate,
            reviewStatus = analysis.Review.ReviewStatus,
            analysisStatus = analysis.Review.AnalysisStatus,
            analysis.Method,
            analysis.ModelVersion,
            analysis.PromptVersion,
            analysis.Status,
            analysis.IsOfficial,
            analysis.IsOutdated,
            analysis.SentenceCount,
            analysis.SentencesJson,
            allAnalyses = siblingAnalyses.Select(sa => new
            {
                sa.AnalysisID,
                sa.Method,
                sa.ModelVersion,
                sa.Status,
                sa.IsOfficial,
                sa.IsOutdated,
                sa.LatencyMs,
                analyzedAt = sa.StartedAt,
                items = sa.Items.OrderBy(i => i.SentenceIndex).Select(i => new
                {
                    aspectCode = i.Aspect.AspectCode,
                    aspectName = i.Aspect.AspectName,
                    i.SentimentCode,
                    i.Confidence
                })
            }),
            aiOriginalItems = analysis.Items.OrderBy(i => i.SentenceIndex).Select(i => new
            {
                i.AnalysisItemID,
                i.SentenceIndex,
                i.SentenceText,
                i.AspectID,
                aspectCode = i.Aspect.AspectCode,
                aspectName = i.Aspect.AspectName,
                i.SentimentCode,
                i.Confidence,
                i.EvidenceText
            }),
            effectiveLabels = analysis.EffectiveLabels.OrderBy(e => e.EffectiveLabelID).Select(e => new
            {
                e.EffectiveLabelID,
                e.SourceAnalysisItemID,
                e.AspectID,
                aspectCode = e.Aspect.AspectCode,
                aspectName = e.Aspect.AspectName,
                e.SentimentCode,
                e.OriginType,
                e.IsRemoved,
                e.EvidenceText,
                e.LastUpdatedAt
            }),
            history = analysis.Corrections.OrderByDescending(c => c.CorrectedAt).Select(c => new
            {
                c.CorrectionID,
                c.ActionType,
                originalAspectName = c.OriginalAspectID.HasValue && aspectsMap.TryGetValue(c.OriginalAspectID.Value, out var oa) ? oa : null,
                c.OriginalSentimentCode,
                newAspectName = c.NewAspectID.HasValue && aspectsMap.TryGetValue(c.NewAspectID.Value, out var na) ? na : null,
                c.NewSentimentCode,
                c.Note,
                correctedByName = c.CorrectedByUser.FullName,
                c.CorrectedAt
            })
        });
    }

    [HttpPost("{analysisId:int}/confirm")]
    public async Task<IActionResult> ConfirmSingle(int analysisId, [FromBody] ConfirmRequest? req)
    {
        if (!_current.HasPermission(User, "corrections.review"))
            return Forbid();

        var analysis = await _db.AIAnalyses.Include(a => a.Review).FirstOrDefaultAsync(a => a.AnalysisID == analysisId);
        if (analysis == null) return NotFound();
        if (!await _current.CanAccessRestaurantAsync(User, analysis.Review.RestaurantID))
            return Forbid();

        var actorId = _current.GetUserId(User);
        _db.ReviewCorrections.Add(new ReviewCorrection
        {
            AnalysisID = analysisId,
            ActionType = "Confirm",
            Note = req?.Note,
            CorrectedBy = actorId
        });

        if (analysis.IsOfficial && analysis.Review.ReviewStatus != "Corrected")
            analysis.Review.ReviewStatus = "Confirmed";

        analysis.Review.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await _current.LogActivityAsync(actorId, "CONFIRM_ANALYSIS", "AIAnalysis", analysisId.ToString());
        return Ok(new { message = "Đã xác nhận kết quả phân tích." });
    }

    /// <summary>
    /// Module 5: Xác nhận hàng loạt nhiều kết quả AI đang chờ duyệt.
    /// </summary>
    [HttpPost("bulk-confirm")]
    public async Task<IActionResult> BulkConfirm([FromBody] BulkConfirmRequest req)
    {
        if (!_current.HasPermission(User, "corrections.review"))
            return Forbid();

        if (req.AnalysisIds == null || req.AnalysisIds.Count == 0)
            return BadRequest(new { message = "Vui lòng chọn ít nhất 1 kết quả để xác nhận." });

        var allowedIds = await _current.GetAllowedRestaurantIdsAsync(User);
        var analyses = await _db.AIAnalyses
            .Include(a => a.Review)
            .Where(a => req.AnalysisIds.Contains(a.AnalysisID))
            .ToListAsync();

        if (allowedIds != null)
            analyses = analyses.Where(a => allowedIds.Contains(a.Review.RestaurantID)).ToList();

        var actorId = _current.GetUserId(User);
        int count = 0;

        foreach (var a in analyses)
        {
            _db.ReviewCorrections.Add(new ReviewCorrection
            {
                AnalysisID = a.AnalysisID,
                ActionType = "BulkConfirm",
                Note = req.Note ?? "Xác nhận hàng loạt",
                CorrectedBy = actorId
            });

            if (a.IsOfficial && a.Review.ReviewStatus != "Corrected")
                a.Review.ReviewStatus = "Confirmed";

            a.Review.UpdatedAt = DateTime.UtcNow;
            count++;
        }

        await _db.SaveChangesAsync();
        await _current.LogActivityAsync(actorId, "BULK_CONFIRM", "AIAnalysis", null, $"Đã xác nhận hàng loạt {count} kết quả");
        return Ok(new { confirmedCount = count, message = $"Đã xác nhận hàng loạt {count} kết quả." });
    }

    /// <summary>
    /// Module 5: Thêm nhãn khía cạnh mới vào nhãn hiệu lực (AI bỏ sót). Không ghi đè AIAnalysisItems.
    /// </summary>
    [HttpPost("{analysisId:int}/labels")]
    public async Task<IActionResult> AddLabel(int analysisId, [FromBody] AddLabelRequest req)
    {
        if (!_current.HasPermission(User, "corrections.review"))
            return Forbid();

        if (req.SentimentCode is not ("Negative" or "Neutral" or "Positive"))
            return BadRequest(new { message = "Cảm xúc chỉ chấp nhận Negative, Neutral hoặc Positive." });

        var analysis = await _db.AIAnalyses.Include(a => a.Review).FirstOrDefaultAsync(a => a.AnalysisID == analysisId);
        if (analysis == null) return NotFound();
        if (!await _current.CanAccessRestaurantAsync(User, analysis.Review.RestaurantID))
            return Forbid();

        if (!await _db.AspectCategories.AnyAsync(a => a.AspectID == req.AspectID && a.IsActive))
            return BadRequest(new { message = "Khía cạnh không tồn tại hoặc đã bị tắt." });

        bool exists = await _db.EffectiveAnalysisLabels.AnyAsync(e =>
            e.AnalysisID == analysisId && !e.IsRemoved && e.AspectID == req.AspectID && e.SentimentCode == req.SentimentCode);
        if (exists)
            return Conflict(new { message = "Nhãn hiệu lực này đã tồn tại trên bản phân tích (không ghi trùng)." });

        var actorId = _current.GetUserId(User);
        var label = new EffectiveAnalysisLabel
        {
            AnalysisID = analysisId,
            SourceAnalysisItemID = null,
            AspectID = req.AspectID,
            SentimentCode = req.SentimentCode,
            OriginType = "ManagerAdded",
            IsRemoved = false,
            EvidenceText = req.EvidenceText?.Trim(),
            LastUpdatedBy = actorId,
            LastUpdatedAt = DateTime.UtcNow
        };
        _db.EffectiveAnalysisLabels.Add(label);
        await _db.SaveChangesAsync();

        _db.ReviewCorrections.Add(new ReviewCorrection
        {
            AnalysisID = analysisId,
            EffectiveLabelID = label.EffectiveLabelID,
            ActionType = "AddLabel",
            NewAspectID = req.AspectID,
            NewSentimentCode = req.SentimentCode,
            Note = req.Note,
            CorrectedBy = actorId
        });

        if (analysis.IsOfficial)
        {
            analysis.Review.ReviewStatus = "Corrected";
            if (analysis.Review.AnalysisStatus == "AnalyzedEmpty")
                analysis.Review.AnalysisStatus = "Analyzed";
        }
        analysis.Review.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _current.LogActivityAsync(actorId, "ADD_EFFECTIVE_LABEL", "AIAnalysis", analysisId.ToString());
        return Ok(new { label.EffectiveLabelID, message = "Đã thêm nhãn hiệu lực mới." });
    }

    /// <summary>
    /// Module 5: Sửa khía cạnh hoặc cảm xúc của nhãn hiệu lực. Dự đoán gốc AIAnalysisItems giữ nguyên.
    /// </summary>
    [HttpPut("labels/{effectiveLabelId:int}")]
    public async Task<IActionResult> ModifyLabel(int effectiveLabelId, [FromBody] ModifyLabelRequest req)
    {
        if (!_current.HasPermission(User, "corrections.review"))
            return Forbid();

        if (req.SentimentCode is not ("Negative" or "Neutral" or "Positive"))
            return BadRequest(new { message = "Cảm xúc chỉ chấp nhận Negative, Neutral hoặc Positive." });

        var label = await _db.EffectiveAnalysisLabels
            .Include(e => e.Analysis).ThenInclude(a => a.Review)
            .FirstOrDefaultAsync(e => e.EffectiveLabelID == effectiveLabelId);

        if (label == null) return NotFound();
        if (!await _current.CanAccessRestaurantAsync(User, label.Analysis.Review.RestaurantID))
            return Forbid();

        if (!await _db.AspectCategories.AnyAsync(a => a.AspectID == req.AspectID && a.IsActive))
            return BadRequest(new { message = "Khía cạnh không tồn tại hoặc đã bị tắt." });

        bool dup = await _db.EffectiveAnalysisLabels.AnyAsync(e =>
            e.EffectiveLabelID != effectiveLabelId &&
            e.AnalysisID == label.AnalysisID &&
            !e.IsRemoved &&
            e.AspectID == req.AspectID &&
            e.SentimentCode == req.SentimentCode);
        if (dup)
            return Conflict(new { message = "Nhãn hiệu lực với cặp khía cạnh và cảm xúc này đã tồn tại (không ghi trùng)." });

        var actorId = _current.GetUserId(User);
        var oldAspectId = label.AspectID;
        var oldSentiment = label.SentimentCode;

        label.AspectID = req.AspectID;
        label.SentimentCode = req.SentimentCode;
        label.OriginType = label.SourceAnalysisItemID == null ? "ManagerAdded" : "ManagerModified";
        label.IsRemoved = false;
        label.LastUpdatedBy = actorId;
        label.LastUpdatedAt = DateTime.UtcNow;

        _db.ReviewCorrections.Add(new ReviewCorrection
        {
            AnalysisID = label.AnalysisID,
            EffectiveLabelID = label.EffectiveLabelID,
            ActionType = "ModifyLabel",
            OriginalAspectID = oldAspectId,
            OriginalSentimentCode = oldSentiment,
            NewAspectID = req.AspectID,
            NewSentimentCode = req.SentimentCode,
            Note = req.Note,
            CorrectedBy = actorId
        });

        if (label.Analysis.IsOfficial)
            label.Analysis.Review.ReviewStatus = "Corrected";
        label.Analysis.Review.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        await _current.LogActivityAsync(actorId, "MODIFY_EFFECTIVE_LABEL", "EffectiveAnalysisLabel", effectiveLabelId.ToString());
        return Ok(new { message = "Đã hiệu chỉnh nhãn hiệu lực." });
    }

    /// <summary>
    /// Module 5: Gỡ bỏ nhãn hiệu lực (AI dự đoán thừa). Bản gốc AIAnalysisItems vẫn được bảo toàn để đánh giá độ chính xác AI.
    /// </summary>
    [HttpDelete("labels/{effectiveLabelId:int}")]
    public async Task<IActionResult> RemoveLabel(int effectiveLabelId, [FromBody] RemoveLabelRequest? req)
    {
        if (!_current.HasPermission(User, "corrections.review"))
            return Forbid();

        var label = await _db.EffectiveAnalysisLabels
            .Include(e => e.Analysis).ThenInclude(a => a.Review)
            .FirstOrDefaultAsync(e => e.EffectiveLabelID == effectiveLabelId);

        if (label == null) return NotFound();
        if (!await _current.CanAccessRestaurantAsync(User, label.Analysis.Review.RestaurantID))
            return Forbid();

        var actorId = _current.GetUserId(User);
        label.IsRemoved = true;
        label.LastUpdatedBy = actorId;
        label.LastUpdatedAt = DateTime.UtcNow;

        _db.ReviewCorrections.Add(new ReviewCorrection
        {
            AnalysisID = label.AnalysisID,
            EffectiveLabelID = label.EffectiveLabelID,
            ActionType = "RemoveLabel",
            OriginalAspectID = label.AspectID,
            OriginalSentimentCode = label.SentimentCode,
            Note = req?.Note,
            CorrectedBy = actorId
        });

        if (label.Analysis.IsOfficial)
            label.Analysis.Review.ReviewStatus = "Corrected";
        label.Analysis.Review.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        await _current.LogActivityAsync(actorId, "REMOVE_EFFECTIVE_LABEL", "EffectiveAnalysisLabel", effectiveLabelId.ToString());
        return Ok(new { message = "Đã gỡ nhãn khỏi tập nhãn hiệu lực." });
    }
}
