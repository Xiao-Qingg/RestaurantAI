using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RestaurantAI.Api.Data;
using RestaurantAI.Api.Models;

namespace RestaurantAI.Api.Services;

public static class TextHashHelper
{
    public static string NormalizeForHash(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var collapsed = Regex.Replace(text.Trim(), @"\s+", " ");
        return collapsed.ToLowerInvariant();
    }

    public static string ComputeSha256(string normalizedText)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalizedText));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}

public class CurrentUserService
{
    private readonly AppDbContext _db;

    public CurrentUserService(AppDbContext db)
    {
        _db = db;
    }

    public int GetUserId(ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return int.TryParse(raw, out var id) ? id : 0;
    }

    public string GetRoleCode(ClaimsPrincipal user)
        => user.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

    public bool IsAdmin(ClaimsPrincipal user)
        => string.Equals(GetRoleCode(user), "Admin", StringComparison.OrdinalIgnoreCase);

    public bool HasPermission(ClaimsPrincipal user, string permissionCode)
    {
        if (IsAdmin(user)) return true;
        return user.Claims.Any(c => c.Type == "permission" && c.Value == permissionCode);
    }

    /// <summary>
    /// Mô hình 1 nhà hàng duy nhất: cả Admin và Manager đều thao tác trên cùng nhà hàng duy nhất của hệ thống.
    /// </summary>
    public Task<List<int>?> GetAllowedRestaurantIdsAsync(ClaimsPrincipal user)
        => Task.FromResult<List<int>?>(null);

    public Task<bool> CanAccessRestaurantAsync(ClaimsPrincipal user, int restaurantId)
        => Task.FromResult(true);

    public async Task LogActivityAsync(int? userId, string action, string entityType, string? entityId, string? details = null)
    {
        _db.ActivityLogs.Add(new ActivityLog
        {
            UserID = userId,
            Action = action,
            EntityType = entityType,
            EntityID = entityId,
            Details = details,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
    }

    public string GenerateJwt(User user, IEnumerable<string> permissions, IConfiguration config)
    {
        var key = config["Jwt:Key"] ?? throw new InvalidOperationException("Missing Jwt:Key");
        var issuer = config["Jwt:Issuer"] ?? "RestaurantAI.Api";
        var audience = config["Jwt:Audience"] ?? "RestaurantAI.Web";
        var expireMinutes = int.TryParse(config["Jwt:ExpireMinutes"], out var m) ? m : 720;

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.UserID.ToString()),
            new(ClaimTypes.NameIdentifier, user.UserID.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role.RoleCode),
            new("fullName", user.FullName)
        };

        foreach (var perm in permissions)
        {
            claims.Add(new Claim("permission", perm));
        }

        var creds = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expireMinutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
