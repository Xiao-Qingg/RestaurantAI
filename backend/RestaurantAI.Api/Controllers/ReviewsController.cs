using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantAI.Api.Data;
using RestaurantAI.Api.Models;
using RestaurantAI.Api.Services;

namespace RestaurantAI.Api.Controllers;

[ApiController]
[Route("api/reviews")]
[Authorize]
public class ReviewsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly CurrentUserService _current;

    public ReviewsController(AppDbContext db, CurrentUserService current)
    {
        _db = db;
        _current = current;
    }

    public record CreateReviewRequest(
        int? RestaurantID,
        string ReviewText,
        DateTime? ReviewDate,
        string? DataOrigin,
        string? Source,
        string? ExternalReviewKey);

    public record UpdateReviewRequest(
        string ReviewText,
        DateTime? ReviewDate,
        string? Source);

    public record RecordStatusRequest(string RecordStatus);
    public record ReplyReviewRequest(string ReplyText);

    private async Task<bool> IsDuplicateAsync(int restaurantId, string contentHash, DateTime reviewDate, string? externalKey, int? excludeReviewId = null)
    {
        var activeQuery = _db.Reviews.Where(r => r.RestaurantID == restaurantId && r.RecordStatus == "Active");
        if (excludeReviewId.HasValue)
            activeQuery = activeQuery.Where(r => r.ReviewID != excludeReviewId.Value);

        // Quy tắc trùng 1: cùng (RestaurantID, ExternalReviewKey)
        if (!string.IsNullOrWhiteSpace(externalKey))
        {
            var extKey = externalKey.Trim();
            if (await activeQuery.AnyAsync(r => r.ExternalReviewKey == extKey))
                return true;
        }

        // Quy tắc trùng 2: cùng (RestaurantID, ContentHash, ngày đánh giá)
        var dateStart = reviewDate.Date;
        var dateEnd = dateStart.AddDays(1);
        return await activeQuery.AnyAsync(r =>
            r.ContentHash == contentHash &&
            r.ReviewDate >= dateStart &&
            r.ReviewDate < dateEnd);
    }

    [HttpGet]
    public async Task<IActionResult> GetReviews(
        [FromQuery] int? restaurantId,
        [FromQuery] string? search,
        [FromQuery] string? dataOrigin,
        [FromQuery] string? source,
        [FromQuery] string? analysisStatus,
        [FromQuery] string? reviewStatus,
        [FromQuery] string? aspectCode,
        [FromQuery] string? sentiment,
        [FromQuery] bool includeHidden = false,
        [FromQuery] bool onlyUnreplied = false,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (!_current.HasPermission(User, "reviews.view"))
            return Forbid();

        var allowedIds = await _current.GetAllowedRestaurantIdsAsync(User);
        var query = _db.Reviews
            .Include(r => r.Restaurant)
            .Include(r => r.OfficialAnalysis)
                .ThenInclude(a => a!.EffectiveLabels.Where(e => !e.IsRemoved))
                    .ThenInclude(e => e.Aspect)
            .AsQueryable();

        if (allowedIds != null)
            query = query.Where(r => allowedIds.Contains(r.RestaurantID));

        if (restaurantId.HasValue)
            query = query.Where(r => r.RestaurantID == restaurantId.Value);

        if (!includeHidden)
            query = query.Where(r => r.RecordStatus == "Active");

        if (onlyUnreplied)
            query = query.Where(r => !r.Replies.Any());

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(r => r.ReviewText.ToLower().Contains(s));
        }

        if (!string.IsNullOrWhiteSpace(dataOrigin))
            query = query.Where(r => r.DataOrigin == dataOrigin);

        if (!string.IsNullOrWhiteSpace(source))
            query = query.Where(r => r.Source == source);

        if (!string.IsNullOrWhiteSpace(analysisStatus))
            query = query.Where(r => r.AnalysisStatus == analysisStatus);

        if (!string.IsNullOrWhiteSpace(reviewStatus))
            query = query.Where(r => r.ReviewStatus == reviewStatus);

        if (fromDate.HasValue)
            query = query.Where(r => r.ReviewDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(r => r.ReviewDate <= toDate.Value.Date.AddDays(1).AddSeconds(-1));

        if (!string.IsNullOrWhiteSpace(aspectCode) && !string.IsNullOrWhiteSpace(sentiment))
        {
            var ac = aspectCode.Trim().ToUpperInvariant();
            query = query.Where(r => r.OfficialAnalysis != null &&
                r.OfficialAnalysis.EffectiveLabels.Any(e => !e.IsRemoved && e.Aspect.AspectCode == ac && e.SentimentCode == sentiment));
        }
        else if (!string.IsNullOrWhiteSpace(aspectCode))
        {
            var ac = aspectCode.Trim().ToUpperInvariant();
            query = query.Where(r => r.OfficialAnalysis != null &&
                r.OfficialAnalysis.EffectiveLabels.Any(e => !e.IsRemoved && e.Aspect.AspectCode == ac));
        }
        else if (!string.IsNullOrWhiteSpace(sentiment))
        {
            query = query.Where(r => r.OfficialAnalysis != null &&
                r.OfficialAnalysis.EffectiveLabels.Any(e => !e.IsRemoved && e.SentimentCode == sentiment));
        }

        var total = await query.CountAsync();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var items = await query
            .OrderByDescending(r => r.ReviewDate)
            .ThenByDescending(r => r.ReviewID)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new
            {
                r.ReviewID,
                r.RestaurantID,
                restaurantName = r.Restaurant.Name,
                restaurantCode = r.Restaurant.Code,
                r.ReviewText,
                r.ReviewDate,
                r.Rating,
                replyCount = r.Replies.Count,
                r.DataOrigin,
                r.Source,
                r.ExternalReviewKey,
                r.ContentVersion,
                r.RecordStatus,
                r.AnalysisStatus,
                r.ReviewStatus,
                r.OfficialAnalysisID,
                r.ContentEditedAt,
                officialMethod = r.OfficialAnalysis != null ? r.OfficialAnalysis.Method : null,
                officialOutdated = r.OfficialAnalysis != null && r.OfficialAnalysis.IsOutdated,
                effectiveLabels = r.OfficialAnalysis == null
                    ? new List<object>()
                    : r.OfficialAnalysis.EffectiveLabels
                        .Where(e => !e.IsRemoved)
                        .Select(e => (object)new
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

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetDetail(int id)
    {
        if (!_current.HasPermission(User, "reviews.view"))
            return Forbid();

        var review = await _db.Reviews
            .Include(r => r.Restaurant)
            .Include(r => r.Replies).ThenInclude(rp => rp.RepliedByUser)
            .Include(r => r.Analyses).ThenInclude(a => a.Items).ThenInclude(i => i.Aspect)
            .Include(r => r.Analyses).ThenInclude(a => a.EffectiveLabels).ThenInclude(e => e.Aspect)
            .Include(r => r.Analyses).ThenInclude(a => a.Corrections).ThenInclude(c => c.CorrectedByUser)
            .FirstOrDefaultAsync(r => r.ReviewID == id);

        if (review == null) return NotFound();
        if (!await _current.CanAccessRestaurantAsync(User, review.RestaurantID))
            return Forbid();

        return Ok(new
        {
            review.ReviewID,
            review.RestaurantID,
            restaurantName = review.Restaurant.Name,
            review.ReviewText,
            review.ReviewDate,
            review.Rating,
            review.DataOrigin,
            review.Source,
            review.ExternalReviewKey,
            review.ContentVersion,
            review.RecordStatus,
            review.AnalysisStatus,
            review.ReviewStatus,
            review.OfficialAnalysisID,
            review.CreatedAt,
            review.UpdatedAt,
            review.ContentEditedAt,
            replies = review.Replies.OrderByDescending(rp => rp.CreatedAt).Select(rp => new
            {
                rp.ReplyID,
                rp.ReplyText,
                repliedByName = rp.RepliedByUser.FullName,
                rp.CreatedAt
            }),
            analyses = review.Analyses.OrderByDescending(a => a.StartedAt).Select(a => new
            {
                a.AnalysisID,
                a.Method,
                a.ModelVersion,
                a.PromptVersion,
                a.ReviewContentVersion,
                a.Status,
                a.IsOfficial,
                a.IsOutdated,
                a.SentenceCount,
                a.SentencesJson,
                a.LatencyMs,
                a.EstimatedCost,
                a.ErrorMessage,
                a.StartedAt,
                a.CompletedAt,
                aiItems = a.Items.OrderBy(i => i.SentenceIndex).Select(i => new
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
                effectiveLabels = a.EffectiveLabels.Select(e => new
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
                corrections = a.Corrections.OrderByDescending(c => c.CorrectedAt).Select(c => new
                {
                    c.CorrectionID,
                    c.ActionType,
                    c.OriginalAspectID,
                    c.OriginalSentimentCode,
                    c.NewAspectID,
                    c.NewSentimentCode,
                    c.Note,
                    correctedByName = c.CorrectedByUser.FullName,
                    c.CorrectedAt
                })
            })
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateReviewRequest req)
    {
        if (!_current.HasPermission(User, "reviews.manage"))
            return Forbid();

        var resolvedRestaurantId = req.RestaurantID.HasValue && req.RestaurantID.Value > 0
            ? req.RestaurantID.Value
            : await _db.Restaurants.OrderBy(r => r.RestaurantID).Select(r => r.RestaurantID).FirstAsync();

        if (string.IsNullOrWhiteSpace(req.ReviewText))
            return BadRequest(new { message = "Nội dung đánh giá không được để trống." });

        var norm = TextHashHelper.NormalizeForHash(req.ReviewText);
        var hash = TextHashHelper.ComputeSha256(norm);
        var reviewDate = req.ReviewDate ?? DateTime.UtcNow;

        if (await IsDuplicateAsync(resolvedRestaurantId, hash, reviewDate, req.ExternalReviewKey))
            return Conflict(new { message = "Đánh giá bị trùng lặp (cùng ExternalReviewKey hoặc cùng nội dung + ngày đánh giá)." });

        var origin = req.DataOrigin == "ResearchDataset" ? "ResearchDataset" : "Operational";
        var entity = new Review
        {
            RestaurantID = resolvedRestaurantId,
            ReviewText = req.ReviewText.Trim(),
            NormalizedText = norm,
            ContentHash = hash,
            ReviewDate = reviewDate,
            DataOrigin = origin,
            Source = string.IsNullOrWhiteSpace(req.Source) ? "Manual" : req.Source.Trim(),
            ExternalReviewKey = string.IsNullOrWhiteSpace(req.ExternalReviewKey) ? null : req.ExternalReviewKey.Trim(),
            ContentVersion = 1,
            RecordStatus = "Active",
            AnalysisStatus = "NotAnalyzed",
            ReviewStatus = "NotApplicable",
            CreatedBy = _current.GetUserId(User)
        };

        _db.Reviews.Add(entity);
        await _db.SaveChangesAsync();
        await _current.LogActivityAsync(_current.GetUserId(User), "CREATE_REVIEW", "Review", entity.ReviewID.ToString());
        return Ok(new { entity.ReviewID, message = "Thêm đánh giá thành công." });
    }

    /// <summary>
    /// Module 3: Xử lý rõ ràng khi sửa nội dung đánh giá sau khi đã phân tích AI.
    /// Nếu nội dung thay đổi => tăng ContentVersion, đánh dấu AnalysisStatus = NeedsReanalysis và đánh dấu bản phân tích cũ IsOutdated = true.
    /// </summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateReviewRequest req)
    {
        if (!_current.HasPermission(User, "reviews.manage"))
            return Forbid();

        var review = await _db.Reviews.Include(r => r.Analyses).FirstOrDefaultAsync(r => r.ReviewID == id);
        if (review == null) return NotFound();
        if (!await _current.CanAccessRestaurantAsync(User, review.RestaurantID))
            return Forbid();

        if (string.IsNullOrWhiteSpace(req.ReviewText))
            return BadRequest(new { message = "Nội dung đánh giá không được để trống." });

        var newNorm = TextHashHelper.NormalizeForHash(req.ReviewText);
        var newHash = TextHashHelper.ComputeSha256(newNorm);
        var newDate = req.ReviewDate ?? review.ReviewDate;

        if (await IsDuplicateAsync(review.RestaurantID, newHash, newDate, review.ExternalReviewKey, excludeReviewId: id))
            return Conflict(new { message = "Nội dung sau khi sửa trùng với một đánh giá khác cùng ngày của nhà hàng." });

        bool contentChanged = !string.Equals(review.ContentHash, newHash, StringComparison.OrdinalIgnoreCase);

        review.ReviewText = req.ReviewText.Trim();
        review.NormalizedText = newNorm;
        review.ContentHash = newHash;
        review.ReviewDate = newDate;
        if (!string.IsNullOrWhiteSpace(req.Source))
            review.Source = req.Source.Trim();
        review.UpdatedAt = DateTime.UtcNow;

        if (contentChanged)
        {
            review.ContentVersion += 1;
            review.ContentEditedAt = DateTime.UtcNow;

            if (review.OfficialAnalysisID.HasValue || review.Analyses.Any())
            {
                review.AnalysisStatus = "NeedsReanalysis";
                foreach (var a in review.Analyses)
                    a.IsOutdated = true;
            }
        }

        await _db.SaveChangesAsync();
        await _current.LogActivityAsync(
            _current.GetUserId(User),
            "UPDATE_REVIEW",
            "Review",
            id.ToString(),
            contentChanged ? $"Sửa nội dung (v{review.ContentVersion}) -> đánh dấu NeedsReanalysis" : "Cập nhật metadata");

        return Ok(new
        {
            message = contentChanged && review.OfficialAnalysisID.HasValue
                ? "Đã cập nhật nội dung. Kết quả phân tích cũ được đánh dấu lỗi thời (NeedsReanalysis), vui lòng phân tích lại."
                : "Cập nhật đánh giá thành công.",
            contentChanged,
            review.ContentVersion,
            review.AnalysisStatus
        });
    }

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateRecordStatus(int id, [FromBody] RecordStatusRequest req)
    {
        if (!_current.HasPermission(User, "reviews.manage"))
            return Forbid();

        var review = await _db.Reviews.FindAsync(id);
        if (review == null) return NotFound();
        if (!await _current.CanAccessRestaurantAsync(User, review.RestaurantID))
            return Forbid();

        if (req.RecordStatus != "Active" && req.RecordStatus != "Hidden")
            return BadRequest(new { message = "RecordStatus chỉ chấp nhận 'Active' hoặc 'Hidden'." });

        review.RecordStatus = req.RecordStatus;
        review.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _current.LogActivityAsync(_current.GetUserId(User), "TOGGLE_REVIEW_STATUS", "Review", id.ToString(), req.RecordStatus);
        return Ok(new { message = req.RecordStatus == "Hidden" ? "Đã ẩn đánh giá." : "Đã khôi phục đánh giá." });
    }

    /// <summary>
    /// Manager/Admin gửi phản hồi chính thức từ nhà hàng cho một đánh giá của khách hàng.
    /// </summary>
    [HttpPost("{id:int}/reply")]
    public async Task<IActionResult> ReplyToReview(int id, [FromBody] ReplyReviewRequest req)
    {
        if (!_current.HasPermission(User, "reviews.manage") && !_current.HasPermission(User, "corrections.review"))
            return Forbid();

        if (string.IsNullOrWhiteSpace(req.ReplyText))
            return BadRequest(new { message = "Nội dung phản hồi không được để trống." });

        var review = await _db.Reviews.FindAsync(id);
        if (review == null) return NotFound();

        var actorId = _current.GetUserId(User);
        var reply = new ReviewReply
        {
            ReviewID = id,
            ReplyText = req.ReplyText.Trim(),
            RepliedBy = actorId,
            CreatedAt = DateTime.UtcNow
        };
        _db.ReviewReplies.Add(reply);
        await _db.SaveChangesAsync();

        await _current.LogActivityAsync(actorId, "REPLY_REVIEW", "Review", id.ToString(), $"Phản hồi đánh giá #{id}");
        return Ok(new { reply.ReplyID, message = "Đã gửi phản hồi chính thức từ nhà hàng." });
    }

    /// <summary>
    /// REV05: Kiểm tra trước (Preview/Validate) file CSV trước khi Manager xác nhận nhập dữ liệu.
    /// Trả về số dòng hợp lệ, không hợp lệ, trùng lặp và danh sách xem trước.
    /// </summary>
    [HttpPost("import/preview")]
    public async Task<IActionResult> PreviewImportCsv(
        [FromForm] IFormFile file,
        [FromForm] int? restaurantId = null,
        [FromForm] string defaultSource = "CSV")
    {
        if (!_current.HasPermission(User, "reviews.manage"))
            return Forbid();

        var resolvedRestaurantId = restaurantId.HasValue && restaurantId.Value > 0
            ? restaurantId.Value
            : await _db.Restaurants.OrderBy(r => r.RestaurantID).Select(r => r.RestaurantID).FirstAsync();

        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Vui lòng chọn file CSV hợp lệ." });

        using var reader = new StreamReader(file.OpenReadStream());
        var csvConfig = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            MissingFieldFound = null,
            HeaderValidated = null,
            BadDataFound = null
        };
        using var csv = new CsvReader(reader, csvConfig);

        if (!await csv.ReadAsync() || !csv.ReadHeader())
            return BadRequest(new { message = "File CSV rỗng hoặc thiếu dòng tiêu đề." });

        var headers = csv.HeaderRecord?.Select(h => h.Trim().ToLowerInvariant()).ToList() ?? new List<string>();
        var textCol = headers.FirstOrDefault(h => h is "review_text" or "reviewtext" or "text" or "content" or "comment");
        if (textCol == null)
            return BadRequest(new { message = "File CSV phải có cột nội dung ('review_text', 'text', hoặc 'content')." });

        var dateCol = headers.FirstOrDefault(h => h is "review_date" or "reviewdate" or "date");
        var srcCol = headers.FirstOrDefault(h => h == "source");
        var keyCol = headers.FirstOrDefault(h => h is "external_review_key" or "externalreviewkey" or "review_id" or "id");

        int total = 0, valid = 0, duplicate = 0, invalid = 0;
        var seenExtKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenHashDate = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var previewRows = new List<object>();

        while (await csv.ReadAsync())
        {
            total++;
            var rowNum = total + 1;
            var rawText = csv.GetField(textCol)?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(rawText))
            {
                invalid++;
                if (previewRows.Count < 50)
                    previewRows.Add(new { rowNumber = rowNum, reviewText = "", reviewDate = (string?)null, source = defaultSource, status = "Invalid", reason = "Nội dung đánh giá bị rỗng" });
                continue;
            }

            DateTime reviewDate = DateTime.UtcNow;
            bool dateInvalid = false;
            string? rawDateVal = null;
            if (dateCol != null)
            {
                rawDateVal = csv.GetField(dateCol)?.Trim();
                if (!string.IsNullOrWhiteSpace(rawDateVal))
                {
                    if (DateTime.TryParse(rawDateVal, out var parsedDate))
                        reviewDate = parsedDate;
                    else
                        dateInvalid = true;
                }
            }

            if (dateInvalid)
            {
                invalid++;
                if (previewRows.Count < 50)
                    previewRows.Add(new { rowNumber = rowNum, reviewText = rawText, reviewDate = rawDateVal, source = defaultSource, status = "Invalid", reason = "Sai định dạng ngày (review_date)" });
                continue;
            }

            var rowSource = srcCol != null ? csv.GetField(srcCol)?.Trim() : null;
            if (string.IsNullOrWhiteSpace(rowSource)) rowSource = defaultSource;

            var extKey = keyCol != null ? csv.GetField(keyCol)?.Trim() : null;
            if (string.IsNullOrWhiteSpace(extKey)) extKey = null;

            var norm = TextHashHelper.NormalizeForHash(rawText);
            var hash = TextHashHelper.ComputeSha256(norm);
            var hashDateKey = $"{hash}|{reviewDate:yyyy-MM-dd}";

            bool isDupInFile = (extKey != null && !seenExtKeys.Add(extKey)) || !seenHashDate.Add(hashDateKey);
            bool isDupInDb = !isDupInFile && await IsDuplicateAsync(resolvedRestaurantId, hash, reviewDate, extKey);

            if (isDupInFile || isDupInDb)
            {
                duplicate++;
                if (previewRows.Count < 50)
                    previewRows.Add(new
                    {
                        rowNumber = rowNum,
                        reviewText = rawText,
                        reviewDate = reviewDate.ToString("yyyy-MM-dd"),
                        source = rowSource,
                        status = "Duplicate",
                        reason = isDupInFile ? "Trùng lặp ngay trong file CSV" : "Đã tồn tại trong CSDL (BR01)"
                    });
                continue;
            }

            valid++;
            if (previewRows.Count < 50)
                previewRows.Add(new
                {
                    rowNumber = rowNum,
                    reviewText = rawText,
                    reviewDate = reviewDate.ToString("yyyy-MM-dd"),
                    source = rowSource,
                    status = "Valid",
                    reason = "Hợp lệ — sẵn sàng nhập"
                });
        }

        return Ok(new
        {
            fileName = file.FileName,
            totalRows = total,
            validRows = valid,
            duplicateRows = duplicate,
            invalidRows = invalid,
            previewRows
        });
    }

    /// <summary>
    /// Import đánh giá hàng loạt từ file CSV (cột hỗ trợ: review_text / text, review_date, source, external_review_key).
    /// Kiểm tra dòng rỗng, kiểm tra trùng theo quy tắc Module 3 và lưu thống kê ImportBatches.
    /// </summary>
    [HttpPost("import")]
    public async Task<IActionResult> ImportCsv(
        [FromForm] IFormFile file,
        [FromForm] int? restaurantId = null,
        [FromForm] string dataOrigin = "Operational",
        [FromForm] string defaultSource = "CSV")
    {
        if (!_current.HasPermission(User, "reviews.manage"))
            return Forbid();
        var resolvedRestaurantId = restaurantId.HasValue && restaurantId.Value > 0
            ? restaurantId.Value
            : await _db.Restaurants.OrderBy(r => r.RestaurantID).Select(r => r.RestaurantID).FirstAsync();
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Vui lòng chọn file CSV hợp lệ." });

        var origin = dataOrigin == "ResearchDataset" ? "ResearchDataset" : "Operational";
        var actorId = _current.GetUserId(User);

        var batch = new ImportBatch
        {
            FileName = file.FileName,
            DataOrigin = origin,
            ImportedBy = actorId
        };
        _db.ImportBatches.Add(batch);
        await _db.SaveChangesAsync();

        var errors = new List<string>();
        int total = 0, success = 0, duplicate = 0, failed = 0;

        using var reader = new StreamReader(file.OpenReadStream());
        var csvConfig = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            MissingFieldFound = null,
            HeaderValidated = null,
            BadDataFound = null
        };
        using var csv = new CsvReader(reader, csvConfig);

        if (!await csv.ReadAsync() || !csv.ReadHeader())
            return BadRequest(new { message = "File CSV rỗng hoặc thiếu dòng tiêu đề." });

        var headers = csv.HeaderRecord?.Select(h => h.Trim().ToLowerInvariant()).ToList() ?? new List<string>();
        var textCol = headers.FirstOrDefault(h => h is "review_text" or "reviewtext" or "text" or "content" or "comment");
        if (textCol == null)
            return BadRequest(new { message = "File CSV phải có cột nội dung ('review_text', 'text', hoặc 'content')." });

        var dateCol = headers.FirstOrDefault(h => h is "review_date" or "reviewdate" or "date");
        var srcCol = headers.FirstOrDefault(h => h == "source");
        var keyCol = headers.FirstOrDefault(h => h is "external_review_key" or "externalreviewkey" or "review_id" or "id");
        var seenExtKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenHashDate = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        while (await csv.ReadAsync())
        {
            total++;
            try
            {
                var rawText = csv.GetField(textCol)?.Trim();
                if (string.IsNullOrWhiteSpace(rawText))
                {
                    failed++;
                    errors.Add($"Dòng {total + 1}: Nội dung rỗng.");
                    continue;
                }

                DateTime reviewDate = DateTime.UtcNow;
                if (dateCol != null)
                {
                    var rawDate = csv.GetField(dateCol)?.Trim();
                    if (!string.IsNullOrWhiteSpace(rawDate))
                    {
                        if (DateTime.TryParse(rawDate, out var parsedDate))
                        {
                            reviewDate = parsedDate;
                        }
                        else
                        {
                            failed++;
                            errors.Add($"Dòng {total + 1}: Sai định dạng ngày ('{rawDate}').");
                            continue;
                        }
                    }
                }

                var rowSource = (srcCol != null ? csv.GetField(srcCol)?.Trim() : null);
                if (string.IsNullOrWhiteSpace(rowSource)) rowSource = defaultSource;

                var extKey = keyCol != null ? csv.GetField(keyCol)?.Trim() : null;
                if (string.IsNullOrWhiteSpace(extKey)) extKey = null;

                var norm = TextHashHelper.NormalizeForHash(rawText);
                var hash = TextHashHelper.ComputeSha256(norm);
                var hashDateKey = $"{hash}|{reviewDate:yyyy-MM-dd}";

                bool isDupInFile = (extKey != null && !seenExtKeys.Add(extKey)) || !seenHashDate.Add(hashDateKey);
                if (isDupInFile || await IsDuplicateAsync(resolvedRestaurantId, hash, reviewDate, extKey))
                {
                    duplicate++;
                    continue;
                }

                _db.Reviews.Add(new Review
                {
                    RestaurantID = resolvedRestaurantId,
                    ReviewText = rawText,
                    NormalizedText = norm,
                    ContentHash = hash,
                    ReviewDate = reviewDate,
                    DataOrigin = origin,
                    Source = rowSource,
                    ExternalReviewKey = extKey,
                    ImportBatchID = batch.ImportBatchID,
                    ContentVersion = 1,
                    RecordStatus = "Active",
                    AnalysisStatus = "NotAnalyzed",
                    ReviewStatus = "NotApplicable",
                    CreatedBy = actorId
                });
                await _db.SaveChangesAsync();
                success++;
            }
            catch (Exception ex)
            {
                failed++;
                errors.Add($"Dòng {total + 1}: {ex.Message}");
            }
        }

        batch.TotalRows = total;
        batch.SuccessRows = success;
        batch.DuplicateRows = duplicate;
        batch.FailedRows = failed;
        await _db.SaveChangesAsync();

        await _current.LogActivityAsync(actorId, "IMPORT_REVIEWS", "ImportBatch", batch.ImportBatchID.ToString(),
            $"File {file.FileName}: tổng {total}, thành công {success}, trùng {duplicate}, lỗi {failed}");

        return Ok(new
        {
            batch.ImportBatchID,
            totalRows = total,
            successRows = success,
            duplicateRows = duplicate,
            failedRows = failed,
            errors = errors.Take(20)
        });
    }
}
