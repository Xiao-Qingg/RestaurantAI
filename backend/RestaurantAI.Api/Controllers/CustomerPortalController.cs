using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantAI.Api.Data;
using RestaurantAI.Api.Models;
using RestaurantAI.Api.Services;

namespace RestaurantAI.Api.Controllers;

/// <summary>
/// Module Khách hàng (Customer Portal):
/// 1. Trang chủ: thông tin nhà hàng, dịch vụ, món ăn tiêu biểu, tổng quan điểm sao & cảm xúc AI.
/// 2. Gửi đánh giá: chấm điểm 1-5 sao + nội dung -> AI phân tích Aspect & Sentiment ngay lập tức.
/// 3. Danh sách đánh giá: xem đánh giá công khai & đánh giá đã gửi.
/// 4. Chi tiết đánh giá: xem nội dung, điểm sao, nhãn AI và phản hồi chính thức từ nhà hàng.
/// </summary>
[ApiController]
public class CustomerPortalController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly CurrentUserService _current;
    private readonly AiClientService _aiClient;

    public CustomerPortalController(AppDbContext db, CurrentUserService current, AiClientService aiClient)
    {
        _db = db;
        _current = current;
        _aiClient = aiClient;
    }

    public record SubmitCustomerReviewRequest(string ReviewText, int Rating = 5);

    [HttpGet("api/public/restaurant")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPublicRestaurant()
    {
        var r = await _db.Restaurants.OrderBy(x => x.RestaurantID).FirstOrDefaultAsync();
        if (r == null) return NotFound(new { message = "Chưa có thông tin nhà hàng." });

        var activeReviews = await _db.Reviews
            .Where(rv => rv.RestaurantID == r.RestaurantID && rv.RecordStatus == "Active")
            .ToListAsync();

        var rated = activeReviews.Where(rv => rv.Rating.HasValue).Select(rv => rv.Rating!.Value).ToList();
        double avgRating = rated.Count > 0 ? Math.Round(rated.Average(), 1) : 4.5;

        var services = new[]
        {
            new { title = "Phục vụ tại bàn & Gia đình", icon = "01", description = "Không gian ấm cúng, nhân viên phục vụ chu đáo cho bữa ăn gia đình và tiếp khách." },
            new { title = "Phòng riêng & Tiệc nhóm", icon = "02", description = "Có khu vực phòng riêng yên tĩnh phù hợp họp mặt, sinh nhật và đối tác." },
            new { title = "Nguyên liệu tươi mỗi ngày", icon = "03", description = "Tuyển chọn nguyên liệu sạch, chế biến trong ngày đảm bảo hương vị truyền thống." },
            new { title = "Lắng nghe & Phục vụ tận tâm", icon = "04", description = "Mọi chia sẻ của thực khách đều được đội ngũ quản lý nhà hàng trân trọng tiếp nhận và phản hồi." }
        };

        var quickFacts = new[]
        {
            new { icon = "—", label = "Giờ mở cửa", value = string.IsNullOrWhiteSpace(r.OpeningHours) ? "09:00 – 22:30 (Hằng ngày)" : r.OpeningHours },
            new { icon = "—", label = "Phong cách", value = string.IsNullOrWhiteSpace(r.Category) ? "Ẩm thực Việt Nam 3 miền" : r.Category },
            new { icon = "—", label = "Sức chứa", value = "120 khách • 3 phòng riêng" },
            new { icon = "—", label = "Mức giá tham khảo", value = "75.000đ – 380.000đ / món" },
            new { icon = "—", label = "Phù hợp cho", value = "Gia đình, tiếp khách & tiệc nhóm" }
        };

        var spaces = new[]
        {
            new { title = "Sảnh chính ấm cúng", capacity = "80 khách", description = "Thiết kế gỗ tự nhiên, ánh sáng dịu nhẹ lấy cảm hứng từ hoa sen truyền thống Việt Nam." },
            new { title = "Phòng VIP riêng tư", capacity = "10 – 20 khách / phòng", description = "Không gian tách biệt yên tĩnh, thích hợp tiếp đối tác, kỷ niệm gia đình và tiệc sinh nhật." },
            new { title = "Tiện ích đồng bộ", capacity = "Miễn phí", description = "Điều hòa trung tâm, wifi tốc độ cao, ghế trẻ em và khu vực đỗ xe rộng rãi, thuận tiện." }
        };

        var commitments = new[]
        {
            "Nguồn nguyên liệu tươi sạch được tuyển chọn mỗi sáng sớm.",
            "Chế biến giữ trọn hương vị truyền thống 3 miền, không lạm dụng phụ gia.",
            "Đội ngũ phục vụ chuyên nghiệp, chu đáo và luôn lắng nghe góp ý của thực khách."
        };

        var menuFromDb = await _db.MenuItems
            .Where(m => m.RestaurantID == r.RestaurantID && m.IsAvailable)
            .OrderBy(m => m.DisplayOrder)
            .ThenBy(m => m.MenuItemID)
            .ToListAsync();

        var featuredDishes = menuFromDb.Select(m => new
        {
            menuItemID = m.MenuItemID,
            code = m.Code,
            name = m.Name,
            category = m.Category,
            priceValue = m.Price,
            price = $"{m.Price:N0}đ".Replace(",", "."),
            desc = m.Description ?? string.Empty,
            imageUrl = string.IsNullOrWhiteSpace(m.ImageUrl) ? "/images/dish-pho.jpg" : m.ImageUrl,
            isSignature = m.IsSignature
        }).ToList();

        var menuCategories = menuFromDb
            .GroupBy(m => m.Category)
            .Select(g => new { name = g.Key, count = g.Count() })
            .ToList();

        return Ok(new
        {
            r.RestaurantID,
            r.Code,
            r.Name,
            r.Category,
            r.OpeningHours,
            r.Description,
            story = "Khởi nguồn từ tình yêu với mâm cơm Việt truyền thống, Nhà hàng Sen Việt được thành lập với mong muốn lưu giữ và lan tỏa hương vị tinh tế của cả 3 miền Bắc – Trung – Nam. Từ nồi nước dùng phở hầm xương suốt nhiều giờ đến niêu cá kho tộ đậm đà, mỗi món ăn đều được chăm chút như bữa cơm sum họp tại nhà.",
            establishedYear = 2016,
            summary = new
            {
                totalReviews = activeReviews.Count,
                ratedCount = rated.Count,
                avgRating
            },
            quickFacts,
            spaces,
            commitments,
            services,
            menuCategories,
            featuredDishes
        });
    }

    [HttpGet("api/public/reviews")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPublicReviews(
        [FromQuery] int? rating,
        [FromQuery] string? search,
        [FromQuery] string? sort,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15)
    {
        var query = _db.Reviews
            .Include(r => r.Replies).ThenInclude(rp => rp.RepliedByUser)
            .Where(r => r.RecordStatus == "Active")
            .AsQueryable();

        if (rating.HasValue)
            query = query.Where(r => r.Rating == rating.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim().ToLower();
            query = query.Where(r => r.ReviewText.ToLower().Contains(kw));
        }

        var total = await query.CountAsync();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        query = sort?.ToLowerInvariant() switch
        {
            "oldest" => query.OrderBy(r => r.ReviewDate).ThenBy(r => r.ReviewID),
            "lowest" => query.OrderBy(r => r.Rating ?? 6).ThenByDescending(r => r.ReviewDate),
            "highest" => query.OrderByDescending(r => r.Rating ?? 0).ThenByDescending(r => r.ReviewDate),
            _ => query.OrderByDescending(r => r.ReviewDate).ThenByDescending(r => r.ReviewID)
        };

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new
            {
                r.ReviewID,
                r.ReviewText,
                r.ReviewDate,
                r.Rating,
                replyCount = r.Replies.Count,
                latestReply = r.Replies.OrderByDescending(rp => rp.CreatedAt).Select(rp => new
                {
                    rp.ReplyID,
                    rp.ReplyText,
                    repliedByName = rp.RepliedByUser.FullName,
                    rp.CreatedAt
                }).FirstOrDefault(),
                authorName = r.CreatedBy != null
                    ? _db.Users.Where(u => u.UserID == r.CreatedBy).Select(u => u.FullName).FirstOrDefault() ?? "Khách hàng"
                    : "Khách hàng"
            })
            .ToListAsync();

        return Ok(new { total, page, pageSize, items });
    }

    [HttpGet("api/public/reviews/{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPublicReviewDetail(int id)
    {
        var r = await _db.Reviews
            .Include(x => x.Restaurant)
            .Include(x => x.Replies).ThenInclude(rp => rp.RepliedByUser)
            .FirstOrDefaultAsync(x => x.ReviewID == id && x.RecordStatus == "Active");

        if (r == null) return NotFound(new { message = "Không tìm thấy đánh giá." });

        var authorName = r.CreatedBy != null
            ? await _db.Users.Where(u => u.UserID == r.CreatedBy).Select(u => u.FullName).FirstOrDefaultAsync() ?? "Khách hàng"
            : "Khách hàng";

        return Ok(new
        {
            r.ReviewID,
            restaurantName = r.Restaurant.Name,
            r.ReviewText,
            r.ReviewDate,
            r.Rating,
            authorName,
            replies = r.Replies.OrderBy(rp => rp.CreatedAt).Select(rp => new
            {
                rp.ReplyID,
                rp.ReplyText,
                repliedByName = rp.RepliedByUser.FullName,
                rp.CreatedAt
            })
        });
    }

    [HttpGet("api/customer/my-reviews")]
    [Authorize]
    public async Task<IActionResult> GetMyReviews()
    {
        var userId = _current.GetUserId(User);
        var items = await _db.Reviews
            .Include(r => r.Replies).ThenInclude(rp => rp.RepliedByUser)
            .Where(r => r.CreatedBy == userId && r.Source == "WebCustomer" && r.RecordStatus == "Active")
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                r.ReviewID,
                r.ReviewText,
                r.ReviewDate,
                r.Rating,
                r.CreatedAt,
                replyCount = r.Replies.Count,
                latestReply = r.Replies.OrderByDescending(rp => rp.CreatedAt).Select(rp => new
                {
                    rp.ReplyID,
                    rp.ReplyText,
                    repliedByName = rp.RepliedByUser.FullName,
                    rp.CreatedAt
                }).FirstOrDefault()
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpPost("api/customer/reviews")]
    [Authorize]
    public async Task<IActionResult> SubmitCustomerReview([FromBody] SubmitCustomerReviewRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.ReviewText) || req.ReviewText.Trim().Length < 5)
            return BadRequest(new { message = "Vui lòng nhập nội dung đánh giá tối thiểu 5 ký tự." });

        if (req.Rating < 1 || req.Rating > 5)
            return BadRequest(new { message = "Điểm đánh giá phải từ 1 đến 5 sao." });

        int rating = req.Rating;

        var restaurantId = await _db.Restaurants.OrderBy(r => r.RestaurantID).Select(r => r.RestaurantID).FirstOrDefaultAsync();
        if (restaurantId == 0)
            return StatusCode(500, new { message = "Chưa có thông tin nhà hàng." });

        var text = req.ReviewText.Trim();
        var norm = TextHashHelper.NormalizeForHash(text);
        var hash = TextHashHelper.ComputeSha256(norm);
        var now = DateTime.UtcNow;
        var todayStart = now.Date;
        var todayEnd = todayStart.AddDays(1);

        bool dup = await _db.Reviews.AnyAsync(r =>
            r.RestaurantID == restaurantId &&
            r.RecordStatus == "Active" &&
            r.ContentHash == hash &&
            r.ReviewDate >= todayStart &&
            r.ReviewDate < todayEnd);

        if (dup)
            return Conflict(new { message = "Bạn đã gửi đánh giá với nội dung tương tự trong hôm nay." });

        var userId = _current.GetUserId(User);
        var review = new Review
        {
            RestaurantID = restaurantId,
            ReviewText = text,
            NormalizedText = norm,
            ContentHash = hash,
            ReviewDate = now,
            Rating = rating,
            DataOrigin = "Operational",
            Source = "WebCustomer",
            ContentVersion = 1,
            RecordStatus = "Active",
            AnalysisStatus = "NotAnalyzed",
            ReviewStatus = "NotApplicable",
            CreatedBy = userId
        };
        _db.Reviews.Add(review);
        await _db.SaveChangesAsync();

        var defaultSetting = await _db.SystemSettings.FindAsync("DefaultAnalysisMethod");
        var method = defaultSetting?.SettingValue == "LLM" ? "LLM" : "Baseline";
        var activeAspects = await _db.AspectCategories.Where(a => a.IsActive).OrderBy(a => a.DisplayOrder).ToListAsync();
        var aspectLookup = activeAspects.ToDictionary(a => a.AspectCode, a => a, StringComparer.OrdinalIgnoreCase);

        var aiRes = await _aiClient.AnalyzeAsync(new AiAnalyzeRequestDto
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
        });

        var detectedLabels = new List<object>();
        if (aiRes.Status is "Completed" or "CompletedEmpty")
        {
            var analysis = new AIAnalysis
            {
                ReviewID = review.ReviewID,
                Method = method,
                ModelVersion = string.IsNullOrWhiteSpace(aiRes.ModelVersion) ? "unknown" : aiRes.ModelVersion,
                PromptVersion = aiRes.PromptVersion,
                ReviewContentVersion = 1,
                Status = aiRes.Status,
                IsOfficial = true,
                IsOutdated = false,
                SentenceCount = aiRes.SentenceCount,
                SentencesJson = JsonSerializer.Serialize(aiRes.Sentences),
                LatencyMs = aiRes.LatencyMs,
                EstimatedCost = aiRes.EstimatedCost,
                RawResponse = aiRes.RawResponse,
                CreatedBy = userId,
                StartedAt = now,
                CompletedAt = DateTime.UtcNow
            };
            _db.AIAnalyses.Add(analysis);
            await _db.SaveChangesAsync();

            var seenEffective = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var it in aiRes.Items)
            {
                if (!aspectLookup.TryGetValue(it.AspectCode, out var asp)) continue;
                if (it.Sentiment is not ("Negative" or "Neutral" or "Positive")) continue;

                var aiItem = new AIAnalysisItem
                {
                    AnalysisID = analysis.AnalysisID,
                    SentenceIndex = it.SentenceIndex,
                    SentenceText = it.SentenceText,
                    AspectID = asp.AspectID,
                    SentimentCode = it.Sentiment,
                    Confidence = it.Confidence,
                    EvidenceText = it.EvidenceText
                };
                _db.AIAnalysisItems.Add(aiItem);
                await _db.SaveChangesAsync();

                if (seenEffective.Add($"{asp.AspectID}|{it.Sentiment}"))
                {
                    _db.EffectiveAnalysisLabels.Add(new EffectiveAnalysisLabel
                    {
                        AnalysisID = analysis.AnalysisID,
                        SourceAnalysisItemID = aiItem.AnalysisItemID,
                        AspectID = asp.AspectID,
                        SentimentCode = it.Sentiment,
                        OriginType = "AIOriginal",
                        IsRemoved = false,
                        EvidenceText = it.EvidenceText,
                        LastUpdatedBy = userId
                    });

                    detectedLabels.Add(new
                    {
                        aspectCode = asp.AspectCode,
                        aspectName = asp.AspectName,
                        sentimentCode = it.Sentiment,
                        confidence = it.Confidence
                    });
                }
            }

            review.OfficialAnalysisID = analysis.AnalysisID;
            review.AnalysisStatus = aiRes.Status == "CompletedEmpty" ? "AnalyzedEmpty" : "Analyzed";
            review.ReviewStatus = "PendingReview";
            await _db.SaveChangesAsync();
        }

        await _current.LogActivityAsync(userId, "CUSTOMER_SUBMIT_REVIEW", "Review", review.ReviewID.ToString(), $"Khách hàng gửi đánh giá {rating}★ (AI {method}: {detectedLabels.Count} khía cạnh)");

        return Ok(new
        {
            review.ReviewID,
            review.Rating,
            message = "Cảm ơn bạn đã gửi đánh giá! Nhà hàng Sen Việt đã tiếp nhận ý kiến của bạn."
        });
    }
}
