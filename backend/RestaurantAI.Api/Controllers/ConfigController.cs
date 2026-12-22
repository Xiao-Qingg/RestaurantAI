using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantAI.Api.Data;
using RestaurantAI.Api.Models;
using RestaurantAI.Api.Services;

namespace RestaurantAI.Api.Controllers;

/// <summary>
/// Module 8 (rút gọn theo nhận xét):
/// - Bỏ quản lý nhãn cảm xúc (cố định Negative / Neutral / Positive).
/// - Cấu hình API chỉ hiển thị trạng thái kết nối & biến môi trường từ AI Service (không nhập/lưu key trên UI).
/// - Quản lý Taxonomy khía cạnh, thiết lập phương pháp mặc định và Nhật ký hoạt động.
/// </summary>
[ApiController]
[Route("api/config")]
[Authorize]
public class ConfigController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly CurrentUserService _current;
    private readonly AiClientService _aiClient;

    public ConfigController(AppDbContext db, CurrentUserService current, AiClientService aiClient)
    {
        _db = db;
        _current = current;
        _aiClient = aiClient;
    }

    public record UpdateAspectRequest(string AspectName, string? Description, int DisplayOrder, bool IsActive);
    public record UpdateSettingRequest(string SettingValue);

    [HttpGet("aspects")]
    public async Task<IActionResult> GetAspects([FromQuery] bool onlyActive = false)
    {
        if (!_current.HasPermission(User, "config.view")
            && !_current.HasPermission(User, "config.manage")
            && !_current.HasPermission(User, "reviews.view")
            && !_current.HasPermission(User, "corrections.review")
            && !_current.HasPermission(User, "dashboard.view"))
            return Forbid();

        var query = _db.AspectCategories.AsQueryable();
        if (onlyActive) query = query.Where(a => a.IsActive);
        var list = await query.OrderBy(a => a.DisplayOrder).ThenBy(a => a.AspectID).ToListAsync();
        return Ok(list);
    }

    [HttpPut("aspects/{id:int}")]
    public async Task<IActionResult> UpdateAspect(int id, [FromBody] UpdateAspectRequest req)
    {
        if (!_current.HasPermission(User, "config.manage"))
            return Forbid();

        var aspect = await _db.AspectCategories.FindAsync(id);
        if (aspect == null) return NotFound();

        aspect.AspectName = req.AspectName.Trim();
        aspect.Description = req.Description?.Trim();
        aspect.DisplayOrder = req.DisplayOrder;
        aspect.IsActive = req.IsActive;
        await _db.SaveChangesAsync();

        await _current.LogActivityAsync(_current.GetUserId(User), "UPDATE_ASPECT", "AspectCategory", id.ToString(), $"{aspect.AspectCode} (Active={aspect.IsActive})");
        return Ok(new { message = "Đã cập nhật khía cạnh." });
    }

    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings()
    {
        if (!_current.HasPermission(User, "config.view") && !_current.HasPermission(User, "config.manage"))
            return Forbid();

        var list = await _db.SystemSettings.OrderBy(s => s.SettingKey).ToListAsync();
        return Ok(list);
    }

    [HttpPut("settings/{key}")]
    public async Task<IActionResult> UpdateSetting(string key, [FromBody] UpdateSettingRequest req)
    {
        if (!_current.HasPermission(User, "config.manage"))
            return Forbid();

        var setting = await _db.SystemSettings.FindAsync(key);
        if (setting == null) return NotFound();

        if (key == "DefaultAnalysisMethod" && req.SettingValue is not ("Baseline" or "LLM"))
            return BadRequest(new { message = "DefaultAnalysisMethod chỉ chấp nhận 'Baseline' hoặc 'LLM'." });

        setting.SettingValue = req.SettingValue.Trim();
        setting.UpdatedBy = _current.GetUserId(User);
        setting.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _current.LogActivityAsync(_current.GetUserId(User), "UPDATE_SETTING", "SystemSetting", key, setting.SettingValue);
        return Ok(new { message = "Đã lưu cấu hình." });
    }

    /// <summary>
    /// Module 8: Chỉ trả về trạng thái cấu hình AI/API (Read-only), không nhập hoặc trả về API Key.
    /// </summary>
    [HttpGet("ai-status")]
    public async Task<IActionResult> GetAiStatus()
    {
        if (!_current.HasPermission(User, "config.view") && !_current.HasPermission(User, "config.manage"))
            return Forbid();

        var status = await _aiClient.GetStatusAsync();
        return Ok(new
        {
            serviceReachable = status.ServiceReachable,
            baselineReady = status.BaselineReady,
            baselineVersion = status.BaselineVersion,
            llmProvider = status.LlmProvider,
            llmModel = status.LlmModel,
            llmApiKeyConfigured = status.LlmApiKeyConfigured,
            allowMockFallback = status.AllowMockFallback,
            promptVersion = status.PromptVersion,
            errorMessage = status.ErrorMessage
        });
    }

    [HttpGet("logs")]
    public async Task<IActionResult> GetLogs([FromQuery] int limit = 100)
    {
        if (!_current.HasPermission(User, "logs.view"))
            return Forbid();

        limit = Math.Clamp(limit, 1, 500);
        var logs = await _db.ActivityLogs
            .Include(l => l.User)
            .OrderByDescending(l => l.CreatedAt)
            .Take(limit)
            .Select(l => new
            {
                l.LogID,
                l.UserID,
                username = l.User != null ? l.User.Username : "system",
                fullName = l.User != null ? l.User.FullName : "Hệ thống",
                l.Action,
                l.EntityType,
                l.EntityID,
                l.Details,
                l.CreatedAt
            })
            .ToListAsync();

        return Ok(logs);
    }
}
