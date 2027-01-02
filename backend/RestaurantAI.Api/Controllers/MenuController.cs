using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantAI.Api.Data;
using RestaurantAI.Api.Models;
using RestaurantAI.Api.Services;

namespace RestaurantAI.Api.Controllers;

[ApiController]
public class MenuController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly CurrentUserService _current;
    private readonly IWebHostEnvironment _env;
    private static readonly Regex SafeImageFileRegex = new(@"^dish-[a-f0-9]{32}\.(jpg|jpeg|png|webp)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Dictionary<string, string> ImageContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp"
    };

    public MenuController(AppDbContext db, CurrentUserService current, IWebHostEnvironment env)
    {
        _db = db;
        _current = current;
        _env = env;
    }

    private string MenuUploadsDir => Path.Combine(_env.ContentRootPath, "uploads", "menu");

    public record SaveMenuItemRequest(
        string Code,
        string Name,
        string Category,
        decimal Price,
        string? Description,
        string? ImageUrl,
        bool IsSignature,
        bool IsAvailable,
        int DisplayOrder);

    public record AvailabilityRequest(bool IsAvailable);

    [HttpGet("api/public/menu")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPublicMenu([FromQuery] string? category, [FromQuery] string? search)
    {
        var query = _db.MenuItems.Where(m => m.IsAvailable).AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(m => m.Category == category);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(s) || (m.Description != null && m.Description.ToLower().Contains(s)));
        }

        var rawItems = await query
            .OrderBy(m => m.DisplayOrder)
            .ThenBy(m => m.MenuItemID)
            .Select(m => new
            {
                m.MenuItemID,
                m.Code,
                m.Name,
                m.Category,
                m.Price,
                m.Description,
                m.ImageUrl,
                m.IsSignature,
                m.IsAvailable,
                m.DisplayOrder
            })
            .ToListAsync();

        var ratedReviews = await _db.Reviews
            .Where(r => r.RecordStatus == "Active" && r.DataOrigin == "Operational" && r.Source == "WebCustomer" && r.Rating.HasValue)
            .Select(r => new { r.ReviewText, Rating = r.Rating!.Value })
            .ToListAsync();

        var items = rawItems.Select(m =>
        {
            var matched = ratedReviews
                .Where(r => r.ReviewText.Contains(m.Name, StringComparison.OrdinalIgnoreCase))
                .ToList();
            double? avgRating = matched.Count > 0 ? Math.Round(matched.Average(r => r.Rating), 1) : null;
            int positiveCount = matched.Count(r => r.Rating >= 4);
            return new
            {
                m.MenuItemID,
                m.Code,
                m.Name,
                m.Category,
                m.Price,
                m.Description,
                m.ImageUrl,
                m.IsSignature,
                m.IsAvailable,
                m.DisplayOrder,
                avgRating,
                reviewCount = matched.Count,
                positiveCount
            };
        }).ToList();

        var categories = await _db.MenuItems
            .Where(m => m.IsAvailable)
            .GroupBy(m => m.Category)
            .Select(g => new { name = g.Key, count = g.Count() })
            .OrderByDescending(g => g.count)
            .ToListAsync();

        return Ok(new { total = items.Count, categories, items });
    }

    [HttpGet("api/menu")]
    [Authorize]
    public async Task<IActionResult> GetAll([FromQuery] string? category, [FromQuery] string? search)
    {
        if (!_current.HasPermission(User, "restaurants.view") && !_current.HasPermission(User, "restaurants.manage"))
            return Forbid();

        var query = _db.MenuItems.AsQueryable();
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(m => m.Category == category);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(s) || m.Code.ToLower().Contains(s));
        }

        var items = await query
            .OrderBy(m => m.DisplayOrder)
            .ThenBy(m => m.MenuItemID)
            .ToListAsync();

        return Ok(items);
    }

    [HttpPost("api/menu")]
    [Authorize]
    public async Task<IActionResult> Create([FromBody] SaveMenuItemRequest req)
    {
        if (!_current.HasPermission(User, "restaurants.manage") && !_current.HasPermission(User, "reviews.manage"))
            return Forbid();

        if (string.IsNullOrWhiteSpace(req.Code) || string.IsNullOrWhiteSpace(req.Name) || string.IsNullOrWhiteSpace(req.Category))
            return BadRequest(new { message = "Vui lòng nhập đầy đủ mã món, tên món và danh mục." });
        if (req.Price <= 0)
            return BadRequest(new { message = "Giá bán món ăn phải lớn hơn 0đ." });

        var code = req.Code.Trim().ToUpperInvariant();
        if (await _db.MenuItems.AnyAsync(m => m.Code == code))
            return Conflict(new { message = $"Mã món ăn '{code}' đã tồn tại." });

        var resId = await _db.Restaurants.OrderBy(r => r.RestaurantID).Select(r => r.RestaurantID).FirstAsync();
        var item = new MenuItem
        {
            RestaurantID = resId,
            Code = code,
            Name = req.Name.Trim(),
            Category = req.Category.Trim(),
            Price = req.Price,
            Description = req.Description?.Trim(),
            ImageUrl = string.IsNullOrWhiteSpace(req.ImageUrl) ? "/images/dish-pho.jpg" : req.ImageUrl.Trim(),
            IsSignature = req.IsSignature,
            IsAvailable = req.IsAvailable,
            DisplayOrder = req.DisplayOrder
        };
        _db.MenuItems.Add(item);
        await _db.SaveChangesAsync();

        await _current.LogActivityAsync(_current.GetUserId(User), "CREATE_MENU_ITEM", "MenuItem", item.MenuItemID.ToString(), $"{item.Code} - {item.Name}");
        return Ok(new { item.MenuItemID, message = "Đã thêm món ăn mới vào thực đơn." });
    }

    [HttpPut("api/menu/{id:int}")]
    [Authorize]
    public async Task<IActionResult> Update(int id, [FromBody] SaveMenuItemRequest req)
    {
        if (!_current.HasPermission(User, "restaurants.manage") && !_current.HasPermission(User, "reviews.manage"))
            return Forbid();

        if (string.IsNullOrWhiteSpace(req.Code) || string.IsNullOrWhiteSpace(req.Name) || string.IsNullOrWhiteSpace(req.Category))
            return BadRequest(new { message = "Vui lòng nhập đầy đủ mã món, tên món và danh mục." });
        if (req.Price <= 0)
            return BadRequest(new { message = "Giá bán món ăn phải lớn hơn 0đ." });

        var item = await _db.MenuItems.FindAsync(id);
        if (item == null) return NotFound();

        var code = req.Code.Trim().ToUpperInvariant();
        if (await _db.MenuItems.AnyAsync(m => m.MenuItemID != id && m.Code == code))
            return Conflict(new { message = $"Mã món ăn '{code}' đã được sử dụng cho món khác." });

        item.Code = code;
        item.Name = req.Name.Trim();
        item.Category = req.Category.Trim();
        item.Price = req.Price;
        item.Description = req.Description?.Trim();
        item.ImageUrl = string.IsNullOrWhiteSpace(req.ImageUrl) ? item.ImageUrl : req.ImageUrl.Trim();
        item.IsSignature = req.IsSignature;
        item.IsAvailable = req.IsAvailable;
        item.DisplayOrder = req.DisplayOrder;
        item.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _current.LogActivityAsync(_current.GetUserId(User), "UPDATE_MENU_ITEM", "MenuItem", id.ToString(), item.Name);
        return Ok(new { message = "Đã cập nhật món ăn." });
    }

    [HttpPatch("api/menu/{id:int}/availability")]
    [Authorize]
    public async Task<IActionResult> ToggleAvailability(int id, [FromBody] AvailabilityRequest req)
    {
        if (!_current.HasPermission(User, "restaurants.manage") && !_current.HasPermission(User, "reviews.manage"))
            return Forbid();

        var item = await _db.MenuItems.FindAsync(id);
        if (item == null) return NotFound();

        item.IsAvailable = req.IsAvailable;
        item.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _current.LogActivityAsync(_current.GetUserId(User), "TOGGLE_MENU_ITEM", "MenuItem", id.ToString(), $"{item.Name} -> Available={req.IsAvailable}");
        return Ok(new { message = req.IsAvailable ? "Đã mở bán lại món ăn." : "Đã đánh dấu tạm hết món." });
    }

    [HttpPost("api/menu/upload-image")]
    [Authorize]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> UploadImage(IFormFile? file)
    {
        if (!_current.HasPermission(User, "restaurants.manage") && !_current.HasPermission(User, "reviews.manage"))
            return Forbid();

        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Vui lòng chọn file ảnh để tải lên." });

        const long maxBytes = 5 * 1024 * 1024;
        if (file.Length > maxBytes)
            return BadRequest(new { message = "Dung lượng ảnh tối đa là 5 MB." });

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!ImageContentTypes.ContainsKey(ext))
            return BadRequest(new { message = "Chỉ hỗ trợ định dạng ảnh JPG, JPEG, PNG hoặc WEBP." });

        Directory.CreateDirectory(MenuUploadsDir);
        var safeName = $"dish-{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(MenuUploadsDir, safeName);

        await using (var stream = new FileStream(fullPath, FileMode.CreateNew))
        {
            await file.CopyToAsync(stream);
        }

        await _current.LogActivityAsync(_current.GetUserId(User), "UPLOAD_MENU_IMAGE", "MenuItem", safeName, $"Tải ảnh món ăn ({file.Length} bytes)");
        return Ok(new { imageUrl = $"/api/menu/images/{safeName}", fileName = safeName, message = "Đã tải ảnh món ăn lên thành công." });
    }

    [HttpGet("api/menu/images/{fileName}")]
    [AllowAnonymous]
    public IActionResult GetUploadedImage(string fileName)
    {
        var clean = Path.GetFileName(fileName);
        if (string.IsNullOrEmpty(clean) || !SafeImageFileRegex.IsMatch(clean))
            return NotFound();

        var fullPath = Path.Combine(MenuUploadsDir, clean);
        if (!System.IO.File.Exists(fullPath))
            return NotFound();

        var ext = Path.GetExtension(clean);
        var contentType = ImageContentTypes.GetValueOrDefault(ext, "application/octet-stream");
        return PhysicalFile(fullPath, contentType);
    }

    [HttpDelete("api/menu/{id:int}")]
    [Authorize]
    public async Task<IActionResult> Delete(int id)
    {
        if (!_current.HasPermission(User, "restaurants.manage") && !_current.HasPermission(User, "reviews.manage"))
            return Forbid();

        var item = await _db.MenuItems.FindAsync(id);
        if (item == null) return NotFound();

        _db.MenuItems.Remove(item);
        await _db.SaveChangesAsync();

        await _current.LogActivityAsync(_current.GetUserId(User), "DELETE_MENU_ITEM", "MenuItem", id.ToString(), item.Name);
        return Ok(new { message = "Đã xóa món ăn khỏi thực đơn." });
    }
}
