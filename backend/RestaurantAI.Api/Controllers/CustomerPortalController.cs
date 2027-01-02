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
    public record CustomerChatRequest(string Message);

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
        [FromQuery] string? topic,
        [FromQuery] string? sort,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15)
    {
        var customerUserIds = _db.Users.Where(u => u.Role.RoleCode == "Customer").Select(u => u.UserID);
        var query = _db.Reviews
            .Include(r => r.Replies).ThenInclude(rp => rp.RepliedByUser)
            .Where(r => r.RecordStatus == "Active" && r.CreatedBy.HasValue && customerUserIds.Contains(r.CreatedBy.Value))
            .AsQueryable();

        if (rating.HasValue)
            query = query.Where(r => r.Rating == rating.Value);

        if (!string.IsNullOrWhiteSpace(topic))
        {
            var t = topic.Trim().ToLowerInvariant();
            query = t switch
            {
                "food" => query.Where(r =>
                    r.ReviewText.ToLower().Contains("món") ||
                    r.ReviewText.ToLower().Contains("phở") ||
                    r.ReviewText.ToLower().Contains("bún") ||
                    r.ReviewText.ToLower().Contains("cơm") ||
                    r.ReviewText.ToLower().Contains("lẩu") ||
                    r.ReviewText.ToLower().Contains("gỏi") ||
                    r.ReviewText.ToLower().Contains("chả") ||
                    r.ReviewText.ToLower().Contains("tôm") ||
                    r.ReviewText.ToLower().Contains("cá") ||
                    r.ReviewText.ToLower().Contains("bò") ||
                    r.ReviewText.ToLower().Contains("trà") ||
                    r.ReviewText.ToLower().Contains("cà phê") ||
                    r.ReviewText.ToLower().Contains("ngon") ||
                    r.ReviewText.ToLower().Contains("hương vị")),
                "service" => query.Where(r =>
                    r.ReviewText.ToLower().Contains("dịch vụ") ||
                    r.ReviewText.ToLower().Contains("phục vụ") ||
                    r.ReviewText.ToLower().Contains("nhân viên") ||
                    r.ReviewText.ToLower().Contains("thái độ") ||
                    r.ReviewText.ToLower().Contains("chờ") ||
                    r.ReviewText.ToLower().Contains("order") ||
                    r.ReviewText.ToLower().Contains("nhiệt tình") ||
                    r.ReviewText.ToLower().Contains("chu đáo")),
                "hygiene" => query.Where(r =>
                    r.ReviewText.ToLower().Contains("vệ sinh") ||
                    r.ReviewText.ToLower().Contains("sạch") ||
                    r.ReviewText.ToLower().Contains("bẩn") ||
                    r.ReviewText.ToLower().Contains("dơ") ||
                    r.ReviewText.ToLower().Contains("gọn gàng") ||
                    r.ReviewText.ToLower().Contains("chén") ||
                    r.ReviewText.ToLower().Contains("toilet")),
                "ambience" => query.Where(r =>
                    r.ReviewText.ToLower().Contains("không gian") ||
                    r.ReviewText.ToLower().Contains("ấm cúng") ||
                    r.ReviewText.ToLower().Contains("yên tĩnh") ||
                    r.ReviewText.ToLower().Contains("ồn") ||
                    r.ReviewText.ToLower().Contains("view") ||
                    r.ReviewText.ToLower().Contains("đỗ xe") ||
                    r.ReviewText.ToLower().Contains("thoáng") ||
                    r.ReviewText.ToLower().Contains("máy lạnh")),
                "price" => query.Where(r =>
                    r.ReviewText.ToLower().Contains("giá") ||
                    r.ReviewText.ToLower().Contains("đắt") ||
                    r.ReviewText.ToLower().Contains("rẻ") ||
                    r.ReviewText.ToLower().Contains("mắc") ||
                    r.ReviewText.ToLower().Contains("hợp lý") ||
                    r.ReviewText.ToLower().Contains("hóa đơn") ||
                    r.ReviewText.ToLower().Contains("bill")),
                _ => query
            };
        }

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

    [HttpPost("api/customer/chatbot")]
    [AllowAnonymous]
    public async Task<IActionResult> AskChatbot([FromBody] CustomerChatRequest req)
    {
        var raw = req?.Message?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(raw))
            return BadRequest(new { message = "Vui lòng nhập câu hỏi cần tra cứu." });
        if (raw.Length > 500)
            return BadRequest(new { message = "Câu hỏi quá dài (tối đa 500 ký tự)." });

        var q = RemoveDiacritics(raw).ToLowerInvariant();
        var restaurant = await _db.Restaurants.OrderBy(r => r.RestaurantID).FirstOrDefaultAsync();
        var restName = restaurant?.Name ?? "Nhà hàng Sen Việt";
        var openingHours = restaurant?.OpeningHours ?? "09:00 – 22:30 (Thứ 2 – Chủ Nhật)";

        var menu = await _db.MenuItems
            .Where(m => m.IsAvailable)
            .OrderBy(m => m.DisplayOrder)
            .ThenBy(m => m.MenuItemID)
            .ToListAsync();

        var customerUserIds = _db.Users.Where(u => u.Role.RoleCode == "Customer").Select(u => u.UserID);
        var activeReviews = await _db.Reviews
            .Where(r => r.RecordStatus == "Active" && r.CreatedBy.HasValue && customerUserIds.Contains(r.CreatedBy.Value))
            .Select(r => new { r.Rating, r.ReviewText })
            .ToListAsync();

        var rated = activeReviews.Where(r => r.Rating.HasValue).Select(r => r.Rating!.Value).ToList();
        var avgRating = rated.Count > 0 ? Math.Round(rated.Average(), 1) : (double?)null;

        var suggested = new List<object>();
        string reply;

        object ToDishCard(MenuItem m) => new
        {
            m.MenuItemID,
            m.Code,
            m.Name,
            m.Category,
            m.Price,
            m.Description,
            m.ImageUrl,
            m.IsSignature
        };

        // 1. Check budget query: "dưới 100k", "dưới 100.000", "dưới 80 nghìn"
        var budgetMatch = System.Text.RegularExpressions.Regex.Match(q, @"(?:duoi|tam|khoang|tu|<=|nho hon)\s*(\d+(?:[.,]\d+)?)\s*(k|nghin|ngan|d|vnd)?");
        if (budgetMatch.Success && (q.Contains("gia") || q.Contains("duoi") || q.Contains("tien") || q.Contains("mon") || q.Contains("an")))
        {
            var numStr = budgetMatch.Groups[1].Value.Replace(".", "").Replace(",", "");
            if (decimal.TryParse(numStr, out var amount))
            {
                var unit = budgetMatch.Groups[2].Value;
                if (unit is "k" or "nghin" or "ngan" || (string.IsNullOrEmpty(unit) && amount < 1000))
                    amount *= 1000;

                var affordable = menu.Where(m => m.Price <= amount).OrderByDescending(m => m.IsSignature).ThenBy(m => m.Price).Take(5).ToList();
                if (affordable.Count > 0)
                {
                    suggested.AddRange(affordable.Select(ToDishCard));
                    reply = $"Dưới {amount:N0}đ hiện {restName} có {menu.Count(m => m.Price <= amount)} món đang phục vụ. Một số gợi ý nổi bật: {string.Join(", ", affordable.Select(m => $"{m.Name} ({m.Price:N0}đ)"))}.";
                }
                else
                {
                    var cheapest = menu.OrderBy(m => m.Price).Take(3).ToList();
                    suggested.AddRange(cheapest.Select(ToDishCard));
                    reply = $"Hiện chưa có món nào dưới {amount:N0}đ. Các món có mức giá nhẹ nhất tại {restName} là: {string.Join(", ", cheapest.Select(m => $"{m.Name} ({m.Price:N0}đ)"))}.";
                }
                return Ok(new { reply, dishes = suggested });
            }
        }

        // 2. Greeting
        if (System.Text.RegularExpressions.Regex.IsMatch(q, @"^(xin chao|chao|hello|hi|alo|hey)\b") && q.Length < 25)
        {
            var sig = menu.Where(m => m.IsSignature).Take(3).ToList();
            suggested.AddRange(sig.Select(ToDishCard));
            reply = $"Xin chào! Mình là trợ lý của {restName}. Bạn có thể hỏi mình về món ăn, giá tham khảo, món đặc sắc, chất lượng đánh giá của thực khách, giờ mở cửa hoặc phòng VIP.";
            return Ok(new { reply, dishes = suggested });
        }

        // 3. Direct dish name matching
        var matchedDishes = menu
            .Select(m =>
            {
                var normName = RemoveDiacritics(m.Name).ToLowerInvariant();
                var normDesc = RemoveDiacritics(m.Description ?? "").ToLowerInvariant();
                int score = 0;
                if (q.Contains(normName)) score += 100;
                var qWords = System.Text.RegularExpressions.Regex.Split(q, @"[^a-z0-9]+")
                    .Where(w => w.Length >= 2 && w is not ("mon" or "an" or "co" or "gi" or "bao" or "nhieu" or "gia" or "cua" or "cho" or "tai" or "nay" or "khong" or "duoc" or "nha" or "hang" or "sen" or "viet" or "tu" or "van" or "gioi" or "thieu" or "voi" or "va" or "la" or "ban" or "minh" or "toi" or "muon" or "xem" or "tim"))
                    .Distinct()
                    .ToList();
                foreach (var w in qWords)
                {
                    if (normName.Contains(w)) score += 15;
                    else if (normDesc.Contains(w)) score += 5;
                }
                return new { Dish = m, Score = score };
            })
            .Where(x => x.Score >= 15)
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Dish.IsSignature)
            .Take(4)
            .Select(x => x.Dish)
            .ToList();

        // 4. Quality / Reviews / Hygiene / Service
        if (q.Contains("chat luong") || q.Contains("danh gia") || q.Contains("review") || q.Contains("sao") || q.Contains("ngon khong") || q.Contains("ve sinh") || q.Contains("an toan") || q.Contains("phuc vu") || q.Contains("tuoi"))
        {
            var ratingText = avgRating.HasValue
                ? $"điểm trung bình {avgRating.Value:0.0}/5 sao từ {rated.Count} lượt chấm điểm"
                : "nhiều nhận xét tích cực từ thực khách";
            var sampleGood = activeReviews
                .Where(r => r.Rating >= 4)
                .OrderByDescending(r => r.Rating)
                .Select(r => r.ReviewText)
                .FirstOrDefault();

            var topSig = menu.Where(m => m.IsSignature).Take(3).ToList();
            suggested.AddRange(topSig.Select(ToDishCard));

            reply = $"{restName} hiện có {activeReviews.Count} đánh giá công khai với {ratingText}. " +
                    "Cam kết chất lượng: nguyên liệu tươi sạch tuyển chọn mỗi sáng, chế biến giữ trọn vị truyền thống 3 miền, không lạm dụng phụ gia và đội ngũ phục vụ luôn lắng nghe góp ý của thực khách." +
                    (!string.IsNullOrWhiteSpace(sampleGood) ? $" Một nhận xét nổi bật: \"{sampleGood.Trim()}\"" : "");
            return Ok(new { reply, dishes = suggested });
        }

        // 5. Opening hours / Spaces / VIP / Parking / Capacity / Amenities
        if (q.Contains("gio mo cua") || q.Contains("mo cua") || q.Contains("dong cua") || q.Contains("khong gian") || q.Contains("vip") || q.Contains("phong rieng") || q.Contains("suc chua") || q.Contains("do xe") || q.Contains("wifi") || q.Contains("tien ich") || q.Contains("dat ban"))
        {
            reply = $"Thông tin đón tiếp tại {restName}:\n" +
                    $"• Giờ mở cửa: {openingHours}\n" +
                    "• Sức chứa: 120 khách (Sảnh chính 80 khách & 3 phòng VIP riêng tư 10–20 khách/phòng)\n" +
                    "• Tiện ích miễn phí: điều hòa trung tâm, wifi tốc độ cao, ghế trẻ em và khu vực đỗ xe rộng rãi\n" +
                    "• Mức giá tham khảo: 75.000đ – 380.000đ / món, phù hợp gia đình, tiếp khách và tiệc nhóm.";
            return Ok(new { reply, dishes = suggested });
        }

        // 6. Signature / Best seller / Recommendation
        if (q.Contains("dac sac") || q.Contains("signature") || q.Contains("ban chay") || q.Contains("noi bat") || q.Contains("goi y") || q.Contains("nen thu") || q.Contains("ngon nhat"))
        {
            var sigs = menu.Where(m => m.IsSignature).Take(4).ToList();
            suggested.AddRange(sigs.Select(ToDishCard));
            reply = $"Các món đặc sắc (Signature) được thực khách yêu thích nhất tại {restName}: {string.Join(", ", sigs.Select(m => $"{m.Name} ({m.Price:N0}đ)"))}. Bạn có thể bấm trực tiếp vào từng món bên dưới để xem hoặc gửi đánh giá.";
            return Ok(new { reply, dishes = suggested });
        }

        // 7. Matched specific dishes (prioritize exact dish over broad category)
        if (matchedDishes.Count > 0)
        {
            suggested.AddRange(matchedDishes.Select(ToDishCard));
            if (matchedDishes.Count == 1)
            {
                var d = matchedDishes[0];
                reply = $"Thông tin món {d.Name} ({d.Category}): giá {d.Price:N0}đ" +
                        (d.IsSignature ? " • Món đặc sắc của nhà hàng." : ".") +
                        (!string.IsNullOrWhiteSpace(d.Description) ? $" {d.Description}" : "");
            }
            else
            {
                reply = $"Mình tìm thấy {matchedDishes.Count} món phù hợp với câu hỏi của bạn: {string.Join(", ", matchedDishes.Select(m => $"{m.Name} ({m.Price:N0}đ)"))}.";
            }
            return Ok(new { reply, dishes = suggested });
        }

        // 8. Category browsing
        var matchedCat = menu
            .Select(m => m.Category)
            .Distinct()
            .FirstOrDefault(cat =>
            {
                var nc = RemoveDiacritics(cat).ToLowerInvariant();
                return nc.Split('&', ' ', ',').Any(tok => tok.Length >= 3 && q.Contains(tok));
            });

        if (matchedCat != null)
        {
            var catDishes = menu.Where(m => m.Category == matchedCat).Take(5).ToList();
            suggested.AddRange(catDishes.Select(ToDishCard));
            reply = $"Nhóm \"{matchedCat}\" hiện có {menu.Count(m => m.Category == matchedCat)} món đang phục vụ. Một số món tiêu biểu: {string.Join(", ", catDishes.Select(m => $"{m.Name} ({m.Price:N0}đ)"))}.";
            return Ok(new { reply, dishes = suggested });
        }

        // 9. How to review
        if (q.Contains("gui danh gia") || q.Contains("cach danh gia") || q.Contains("phan hoi"))
        {
            reply = "Để gửi đánh giá, bạn bấm mục \"Gửi đánh giá\" ở thanh menu trên cùng (hoặc chọn \"Đánh giá món này\" ngay dưới thẻ món ăn), chấm từ 1 đến 5 sao và nhập cảm nhận tối thiểu 10 ký tự. Nhà hàng sẽ đọc và phản hồi công khai sớm nhất!";
            return Ok(new { reply, dishes = suggested });
        }

        // 10. Menu overview fallback
        if (q.Contains("thuc don") || q.Contains("menu") || q.Contains("bao nhieu mon"))
        {
            var cats = menu.GroupBy(m => m.Category).Select(g => $"{g.Key} ({g.Count()})");
            var sigs = menu.Where(m => m.IsSignature).Take(3).ToList();
            suggested.AddRange(sigs.Select(ToDishCard));
            reply = $"{restName} hiện phục vụ {menu.Count} món thuộc các nhóm: {string.Join(", ", cats)}. Mức giá từ {menu.Min(m => m.Price):N0}đ đến {menu.Max(m => m.Price):N0}đ.";
            return Ok(new { reply, dishes = suggested });
        }

        // Default helpful response
        var fallbackDishes = menu.Where(m => m.IsSignature).Take(3).ToList();
        suggested.AddRange(fallbackDishes.Select(ToDishCard));
        reply = $"Mình chưa tìm thấy thông tin khớp chính xác với \"{raw}\". Bạn có thể hỏi mình về:\n• Tên món ăn & giá (vd: \"Phở bò giá bao nhiêu?\", \"Món dưới 100k\")\n• Món đặc sắc hoặc danh mục (khai vị, lẩu, hải sản, đồ uống, tráng miệng)\n• Chất lượng, vệ sinh & đánh giá thực khách\n• Giờ mở cửa, phòng VIP & tiện ích";
        return Ok(new { reply, dishes = suggested });
    }

    private static string RemoveDiacritics(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        var normalized = text.Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            var cat = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat != System.Globalization.UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        }
        return sb.ToString().Normalize(System.Text.NormalizationForm.FormC).Replace('đ', 'd').Replace('Đ', 'D');
    }
}
