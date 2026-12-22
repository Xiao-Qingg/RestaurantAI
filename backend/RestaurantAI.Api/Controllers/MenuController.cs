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

    public MenuController(AppDbContext db, CurrentUserService current)
    {
        _db = db;
        _current = current;
    }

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

        var items = await query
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
