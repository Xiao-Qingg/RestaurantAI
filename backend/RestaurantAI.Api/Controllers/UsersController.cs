using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantAI.Api.Data;
using RestaurantAI.Api.Models;
using RestaurantAI.Api.Services;

namespace RestaurantAI.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly CurrentUserService _current;

    public UsersController(AppDbContext db, CurrentUserService current)
    {
        _db = db;
        _current = current;
    }

    public record CreateUserRequest(string Username, string Password, string FullName, string Email, int RoleID);
    public record UpdateUserRequest(string FullName, string Email, int RoleID, string? NewPassword);
    public record UpdateStatusRequest(bool IsActive);

    [HttpGet("permissions-matrix")]
    public async Task<IActionResult> GetPermissionsMatrix()
    {
        if (!_current.HasPermission(User, "users.manage"))
            return Forbid();

        var roles = await _db.Roles
            .Include(r => r.RolePermissions)
            .OrderBy(r => r.RoleID)
            .Select(r => new
            {
                r.RoleID,
                r.RoleCode,
                r.RoleName,
                r.Description,
                permissionIds = r.RolePermissions.Select(rp => rp.PermissionID).ToList()
            })
            .ToListAsync();

        var permissions = await _db.Permissions
            .OrderBy(p => p.PermissionID)
            .Select(p => new
            {
                p.PermissionID,
                p.PermissionCode,
                p.PermissionName,
                p.ModuleName,
                p.Description
            })
            .ToListAsync();

        return Ok(new { roles, permissions });
    }

    [HttpGet]
    public async Task<IActionResult> GetUsers([FromQuery] string? search)
    {
        if (!_current.HasPermission(User, "users.manage"))
            return Forbid();

        var query = _db.Users
            .Include(u => u.Role)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(u => u.Username.ToLower().Contains(s) || u.FullName.ToLower().Contains(s) || u.Email.ToLower().Contains(s));
        }

        var items = await query.OrderBy(u => u.UserID).Select(u => new
        {
            u.UserID,
            u.Username,
            u.FullName,
            u.Email,
            u.RoleID,
            roleCode = u.Role.RoleCode,
            roleName = u.Role.RoleName,
            u.IsActive,
            u.CreatedAt
        }).ToListAsync();

        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest req)
    {
        if (!_current.HasPermission(User, "users.manage"))
            return Forbid();

        if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password) || req.Password.Length < 6)
            return BadRequest(new { message = "Tên đăng nhập không được trống và mật khẩu tối thiểu 6 ký tự." });
        if (string.IsNullOrWhiteSpace(req.FullName) || string.IsNullOrWhiteSpace(req.Email))
            return BadRequest(new { message = "Vui lòng nhập đầy đủ họ tên và email." });

        var uname = req.Username.Trim();
        var email = req.Email.Trim();
        if (await _db.Users.AnyAsync(u => u.Username == uname || u.Email == email))
            return Conflict(new { message = "Username hoặc Email đã tồn tại." });

        var role = await _db.Roles.FindAsync(req.RoleID);
        if (role == null) return BadRequest(new { message = "Vai trò không hợp lệ." });

        var actorId = _current.GetUserId(User);
        var user = new User
        {
            Username = req.Username.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            FullName = req.FullName.Trim(),
            Email = req.Email.Trim(),
            RoleID = req.RoleID,
            IsActive = true
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        await _current.LogActivityAsync(actorId, "CREATE_USER", "User", user.UserID.ToString(), $"Tạo tài khoản {user.Username} ({role.RoleCode})");
        return Ok(new { user.UserID, message = "Tạo tài khoản thành công." });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserRequest req)
    {
        if (!_current.HasPermission(User, "users.manage"))
            return Forbid();

        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();

        if (string.IsNullOrWhiteSpace(req.FullName) || string.IsNullOrWhiteSpace(req.Email))
            return BadRequest(new { message = "Vui lòng nhập đầy đủ họ tên và email." });

        var newEmail = req.Email.Trim();
        if (await _db.Users.AnyAsync(u => u.UserID != id && u.Email == newEmail))
            return Conflict(new { message = "Email này đã được sử dụng bởi một tài khoản khác." });

        if (!string.IsNullOrWhiteSpace(req.NewPassword) && req.NewPassword.Length < 6)
            return BadRequest(new { message = "Mật khẩu mới cần tối thiểu 6 ký tự." });

        var role = await _db.Roles.FindAsync(req.RoleID);
        if (role == null) return BadRequest(new { message = "Vai trò không hợp lệ." });

        user.FullName = req.FullName.Trim();
        user.Email = newEmail;
        user.RoleID = req.RoleID;
        user.UpdatedAt = DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(req.NewPassword))
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.NewPassword);

        await _db.SaveChangesAsync();
        await _current.LogActivityAsync(_current.GetUserId(User), "UPDATE_USER", "User", id.ToString(), $"Cập nhật tài khoản {user.Username}");
        return Ok(new { message = "Cập nhật tài khoản thành công." });
    }

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusRequest req)
    {
        if (!_current.HasPermission(User, "users.manage"))
            return Forbid();

        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();

        if (user.UserID == _current.GetUserId(User) && !req.IsActive)
            return BadRequest(new { message = "Không thể tự khóa tài khoản đang đăng nhập." });

        user.IsActive = req.IsActive;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _current.LogActivityAsync(_current.GetUserId(User), req.IsActive ? "UNLOCK_USER" : "LOCK_USER", "User", id.ToString());
        return Ok(new { message = req.IsActive ? "Đã mở khóa tài khoản." : "Đã khóa tài khoản." });
    }
}
