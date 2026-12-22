using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantAI.Api.Data;
using RestaurantAI.Api.Services;

namespace RestaurantAI.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly CurrentUserService _current;
    private readonly IConfiguration _config;

    public AuthController(AppDbContext db, CurrentUserService current, IConfiguration config)
    {
        _db = db;
        _current = current;
        _config = config;
    }

    public record LoginRequest(string Username, string Password);
    public record RegisterRequest(string Username, string Password, string FullName, string Email);
    public record UpdateProfileRequest(string FullName, string Email);
    public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        var user = await _db.Users
            .Include(u => u.Role)
                .ThenInclude(r => r.RolePermissions)
                    .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Username == req.Username || u.Email == req.Username);

        if (user == null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            return Unauthorized(new { message = "Tên đăng nhập hoặc mật khẩu không đúng." });

        if (!user.IsActive)
            return Forbid();

        var permissions = user.Role.RolePermissions.Select(rp => rp.Permission.PermissionCode).Distinct().ToList();
        var token = _current.GenerateJwt(user, permissions, _config);
        await _current.LogActivityAsync(user.UserID, "LOGIN", "User", user.UserID.ToString(), $"Đăng nhập thành công ({user.Role.RoleCode})");

        return Ok(new
        {
            token,
            user = new
            {
                user.UserID,
                user.Username,
                user.FullName,
                user.Email,
                roleCode = user.Role.RoleCode,
                roleName = user.Role.RoleName,
                permissions
            }
        });
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password) || req.Password.Length < 6)
            return BadRequest(new { message = "Tên đăng nhập không được trống và mật khẩu tối thiểu 6 ký tự." });
        if (string.IsNullOrWhiteSpace(req.FullName) || string.IsNullOrWhiteSpace(req.Email))
            return BadRequest(new { message = "Vui lòng nhập đầy đủ họ tên và email." });

        var uname = req.Username.Trim();
        var email = req.Email.Trim();
        if (await _db.Users.AnyAsync(u => u.Username == uname || u.Email == email))
            return Conflict(new { message = "Tên đăng nhập hoặc email đã được sử dụng." });

        var customerRole = await _db.Roles
            .Include(r => r.RolePermissions).ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(r => r.RoleCode == "Customer");
        if (customerRole == null)
            return StatusCode(500, new { message = "Hệ thống chưa khởi tạo vai trò Customer." });

        var user = new Models.User
        {
            Username = uname,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            FullName = req.FullName.Trim(),
            Email = email,
            RoleID = customerRole.RoleID,
            IsActive = true
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        user.Role = customerRole;
        var permissions = customerRole.RolePermissions.Select(rp => rp.Permission.PermissionCode).Distinct().ToList();
        var token = _current.GenerateJwt(user, permissions, _config);
        await _current.LogActivityAsync(user.UserID, "REGISTER_CUSTOMER", "User", user.UserID.ToString(), $"Khách hàng đăng ký mới: {user.Username}");

        return Ok(new
        {
            token,
            user = new
            {
                user.UserID,
                user.Username,
                user.FullName,
                user.Email,
                roleCode = customerRole.RoleCode,
                roleName = customerRole.RoleName,
                permissions,
                assignedRestaurants = Array.Empty<object>()
            }
        });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var userId = _current.GetUserId(User);
        var user = await _db.Users
            .Include(u => u.Role)
                .ThenInclude(r => r.RolePermissions)
                    .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.UserID == userId);

        if (user == null) return Unauthorized();

        return Ok(new
        {
            user.UserID,
            user.Username,
            user.FullName,
            user.Email,
            roleCode = user.Role.RoleCode,
            roleName = user.Role.RoleName,
            permissions = user.Role.RolePermissions.Select(rp => rp.Permission.PermissionCode).Distinct()
        });
    }

    [HttpPut("profile")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.FullName) || string.IsNullOrWhiteSpace(req.Email))
            return BadRequest(new { message = "Vui lòng nhập đầy đủ họ tên và email." });

        var userId = _current.GetUserId(User);
        var user = await _db.Users.FindAsync(userId);
        if (user == null) return NotFound();

        var newEmail = req.Email.Trim();
        if (await _db.Users.AnyAsync(u => u.UserID != userId && u.Email == newEmail))
            return Conflict(new { message = "Email này đã được sử dụng bởi một tài khoản khác." });

        user.FullName = req.FullName.Trim();
        user.Email = newEmail;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await _current.LogActivityAsync(userId, "UPDATE_PROFILE", "User", userId.ToString());
        return Ok(new { message = "Cập nhật thông tin cá nhân thành công." });
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.NewPassword) || req.NewPassword.Length < 6)
            return BadRequest(new { message = "Mật khẩu mới cần tối thiểu 6 ký tự." });

        var userId = _current.GetUserId(User);
        var user = await _db.Users.FindAsync(userId);
        if (user == null) return NotFound();

        if (!BCrypt.Net.BCrypt.Verify(req.CurrentPassword, user.PasswordHash))
            return BadRequest(new { message = "Mật khẩu hiện tại không chính xác." });

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await _current.LogActivityAsync(userId, "CHANGE_PASSWORD", "User", userId.ToString());
        return Ok(new { message = "Đổi mật khẩu thành công." });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        var userId = _current.GetUserId(User);
        await _current.LogActivityAsync(userId, "LOGOUT", "User", userId.ToString());
        return Ok(new { message = "Đã đăng xuất." });
    }
}
