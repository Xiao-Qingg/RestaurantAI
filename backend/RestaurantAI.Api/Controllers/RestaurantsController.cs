using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantAI.Api.Data;
using RestaurantAI.Api.Services;

namespace RestaurantAI.Api.Controllers;

/// <summary>
/// Module 2 (Mô hình 1 nhà hàng duy nhất — không mở rộng đa chi nhánh).
/// </summary>
[ApiController]
[Route("api/restaurants")]
[Authorize]
public class RestaurantsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly CurrentUserService _current;

    public RestaurantsController(AppDbContext db, CurrentUserService current)
    {
        _db = db;
        _current = current;
    }

    public record UpdateProfileRequest(string Code, string Name, string? Address, string? Phone, string? Category, string? OpeningHours, string? Description);

    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
    {
        if (!_current.HasPermission(User, "restaurants.view") && !_current.HasPermission(User, "restaurants.manage"))
            return Forbid();

        var r = await _db.Restaurants.OrderBy(x => x.RestaurantID).FirstOrDefaultAsync();
        if (r == null) return NotFound(new { message = "Chưa khởi tạo hồ sơ nhà hàng." });

        var totalReviews = await _db.Reviews.CountAsync(rv => rv.RestaurantID == r.RestaurantID && rv.RecordStatus == "Active");
        var analyzedReviews = await _db.Reviews.CountAsync(rv => rv.RestaurantID == r.RestaurantID && rv.RecordStatus == "Active" && rv.OfficialAnalysisID != null);
        var pendingReviews = await _db.Reviews.CountAsync(rv => rv.RestaurantID == r.RestaurantID && rv.RecordStatus == "Active" && rv.ReviewStatus == "PendingReview");

        var recentReviews = await _db.Reviews
            .Where(rv => rv.RestaurantID == r.RestaurantID && rv.RecordStatus == "Active")
            .OrderByDescending(rv => rv.ReviewDate)
            .Take(10)
            .Select(rv => new
            {
                rv.ReviewID,
                rv.ReviewText,
                rv.ReviewDate,
                rv.Source,
                rv.DataOrigin,
                rv.AnalysisStatus,
                rv.ReviewStatus
            })
            .ToListAsync();

        return Ok(new
        {
            r.RestaurantID,
            r.Code,
            r.Name,
            r.Address,
            r.Phone,
            r.Category,
            r.OpeningHours,
            r.Description,
            r.IsActive,
            r.CreatedAt,
            r.UpdatedAt,
            stats = new { totalReviews, analyzedReviews, pendingReviews },
            recentReviews
        });
    }

    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest req)
    {
        if (!_current.HasPermission(User, "restaurants.manage"))
            return Forbid();

        if (string.IsNullOrWhiteSpace(req.Code) || string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { message = "Mã nhà hàng và tên nhà hàng không được để trống." });

        var entity = await _db.Restaurants.OrderBy(x => x.RestaurantID).FirstOrDefaultAsync();
        if (entity == null) return NotFound();

        entity.Code = req.Code.Trim().ToUpperInvariant();
        entity.Name = req.Name.Trim();
        if (req.Address != null) entity.Address = req.Address.Trim();
        if (req.Phone != null) entity.Phone = req.Phone.Trim();
        entity.Category = req.Category?.Trim();
        entity.OpeningHours = req.OpeningHours?.Trim();
        entity.Description = req.Description?.Trim();
        entity.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _current.LogActivityAsync(_current.GetUserId(User), "UPDATE_RESTAURANT_PROFILE", "Restaurant", entity.RestaurantID.ToString(), entity.Name);
        return Ok(new { message = "Cập nhật thông tin nhà hàng thành công." });
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (!_current.HasPermission(User, "restaurants.view") && !_current.HasPermission(User, "reviews.view"))
            return Forbid();

        var list = await _db.Restaurants
            .OrderBy(r => r.RestaurantID)
            .Take(1)
            .Select(r => new
            {
                r.RestaurantID,
                r.Code,
                r.Name,
                r.Address,
                r.Phone,
                r.Category,
                r.Description,
                r.IsActive,
                reviewCount = r.Reviews.Count(rv => rv.RecordStatus == "Active")
            })
            .ToListAsync();

        return Ok(list);
    }
}
