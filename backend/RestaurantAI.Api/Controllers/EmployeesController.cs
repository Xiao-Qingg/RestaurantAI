using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantAI.Api.Data;
using RestaurantAI.Api.Models;
using RestaurantAI.Api.Services;

namespace RestaurantAI.Api.Controllers;

/// <summary>
/// Quản lý hồ sơ nhân viên nội bộ của Nhà hàng Sen Việt (Admin &amp; Manager).
/// Không tạo thêm vai trò đăng nhập Staff; dữ liệu không hiển thị ở cổng khách hàng.
/// </summary>
[ApiController]
[Route("api/employees")]
[Authorize]
public class EmployeesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly CurrentUserService _current;

    private static readonly HashSet<string> ValidStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Active", "OnLeave", "Inactive"
    };

    public EmployeesController(AppDbContext db, CurrentUserService current)
    {
        _db = db;
        _current = current;
    }

    public record EmployeeRequest(
        string EmployeeCode,
        string FullName,
        string Position,
        string Department,
        string Shift,
        string? Phone,
        string? Email,
        DateTime? HireDate,
        string? EmploymentStatus,
        string? Notes);

    public record StatusRequest(string EmploymentStatus);

    private bool IsAuthorized()
    {
        return User.IsInRole("Admin") || User.IsInRole("Manager");
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? q,
        [FromQuery] string? department,
        [FromQuery] string? shift,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        if (!IsAuthorized()) return Forbid();

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var allQuery = _db.Employees.AsNoTracking();
        var summary = new
        {
            total = await allQuery.CountAsync(),
            active = await allQuery.CountAsync(e => e.EmploymentStatus == "Active"),
            onLeave = await allQuery.CountAsync(e => e.EmploymentStatus == "OnLeave"),
            inactive = await allQuery.CountAsync(e => e.EmploymentStatus == "Inactive")
        };

        var query = allQuery;

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(e =>
                e.FullName.ToLower().Contains(term) ||
                e.EmployeeCode.ToLower().Contains(term) ||
                e.Position.ToLower().Contains(term) ||
                (e.Phone != null && e.Phone.ToLower().Contains(term)) ||
                (e.Email != null && e.Email.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(department))
            query = query.Where(e => e.Department == department.Trim());

        if (!string.IsNullOrWhiteSpace(shift))
            query = query.Where(e => e.Shift == shift.Trim());

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(e => e.EmploymentStatus == status.Trim());

        var totalFiltered = await query.CountAsync();
        var items = await query
            .OrderBy(e => e.EmploymentStatus == "Active" ? 0 : e.EmploymentStatus == "OnLeave" ? 1 : 2)
            .ThenBy(e => e.EmployeeCode)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new
            {
                e.EmployeeID,
                e.RestaurantID,
                e.EmployeeCode,
                e.FullName,
                e.Position,
                e.Department,
                e.Shift,
                e.Phone,
                e.Email,
                e.HireDate,
                e.EmploymentStatus,
                e.Notes,
                e.CreatedAt,
                e.UpdatedAt
            })
            .ToListAsync();

        var departments = await _db.Employees
            .AsNoTracking()
            .Select(e => e.Department)
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync();

        return Ok(new { items, total = totalFiltered, page, pageSize, summary, departments });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        if (!IsAuthorized()) return Forbid();

        var e = await _db.Employees.AsNoTracking().FirstOrDefaultAsync(x => x.EmployeeID == id);
        if (e == null) return NotFound(new { message = "Không tìm thấy nhân viên." });

        return Ok(e);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] EmployeeRequest req)
    {
        if (!IsAuthorized()) return Forbid();

        var code = (req.EmployeeCode ?? string.Empty).Trim().ToUpperInvariant();
        var fullName = (req.FullName ?? string.Empty).Trim();
        var position = (req.Position ?? string.Empty).Trim();
        var department = (req.Department ?? string.Empty).Trim();
        var shift = string.IsNullOrWhiteSpace(req.Shift) ? "Toàn thời gian" : req.Shift.Trim();
        var status = string.IsNullOrWhiteSpace(req.EmploymentStatus) ? "Active" : req.EmploymentStatus.Trim();

        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(fullName) ||
            string.IsNullOrWhiteSpace(position) || string.IsNullOrWhiteSpace(department))
        {
            return BadRequest(new { message = "Mã nhân viên, họ tên, chức vụ và bộ phận không được để trống." });
        }

        if (!ValidStatuses.Contains(status))
            return BadRequest(new { message = "Trạng thái làm việc không hợp lệ." });

        if (await _db.Employees.AnyAsync(e => e.EmployeeCode == code))
            return Conflict(new { message = $"Mã nhân viên '{code}' đã tồn tại." });

        var restaurant = await _db.Restaurants.OrderBy(r => r.RestaurantID).FirstOrDefaultAsync();
        if (restaurant == null)
            return BadRequest(new { message = "Chưa có hồ sơ nhà hàng." });

        var employee = new Employee
        {
            RestaurantID = restaurant.RestaurantID,
            EmployeeCode = code,
            FullName = fullName,
            Position = position,
            Department = department,
            Shift = shift,
            Phone = string.IsNullOrWhiteSpace(req.Phone) ? null : req.Phone.Trim(),
            Email = string.IsNullOrWhiteSpace(req.Email) ? null : req.Email.Trim(),
            HireDate = req.HireDate,
            EmploymentStatus = NormalizeStatus(status),
            Notes = string.IsNullOrWhiteSpace(req.Notes) ? null : req.Notes.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.Employees.Add(employee);
        await _db.SaveChangesAsync();

        await _current.LogActivityAsync(
            _current.GetUserId(User),
            "CREATE_EMPLOYEE",
            "Employee",
            employee.EmployeeID.ToString(),
            $"{employee.EmployeeCode} - {employee.FullName} ({employee.Position})");

        return CreatedAtAction(nameof(GetById), new { id = employee.EmployeeID }, new { employee.EmployeeID, message = "Thêm nhân viên thành công." });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] EmployeeRequest req)
    {
        if (!IsAuthorized()) return Forbid();

        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.EmployeeID == id);
        if (employee == null) return NotFound(new { message = "Không tìm thấy nhân viên." });

        var code = (req.EmployeeCode ?? string.Empty).Trim().ToUpperInvariant();
        var fullName = (req.FullName ?? string.Empty).Trim();
        var position = (req.Position ?? string.Empty).Trim();
        var department = (req.Department ?? string.Empty).Trim();
        var shift = string.IsNullOrWhiteSpace(req.Shift) ? "Toàn thời gian" : req.Shift.Trim();
        var status = string.IsNullOrWhiteSpace(req.EmploymentStatus) ? employee.EmploymentStatus : req.EmploymentStatus.Trim();

        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(fullName) ||
            string.IsNullOrWhiteSpace(position) || string.IsNullOrWhiteSpace(department))
        {
            return BadRequest(new { message = "Mã nhân viên, họ tên, chức vụ và bộ phận không được để trống." });
        }

        if (!ValidStatuses.Contains(status))
            return BadRequest(new { message = "Trạng thái làm việc không hợp lệ." });

        if (await _db.Employees.AnyAsync(e => e.EmployeeCode == code && e.EmployeeID != id))
            return Conflict(new { message = $"Mã nhân viên '{code}' đã tồn tại." });

        employee.EmployeeCode = code;
        employee.FullName = fullName;
        employee.Position = position;
        employee.Department = department;
        employee.Shift = shift;
        employee.Phone = string.IsNullOrWhiteSpace(req.Phone) ? null : req.Phone.Trim();
        employee.Email = string.IsNullOrWhiteSpace(req.Email) ? null : req.Email.Trim();
        employee.HireDate = req.HireDate;
        employee.EmploymentStatus = NormalizeStatus(status);
        employee.Notes = string.IsNullOrWhiteSpace(req.Notes) ? null : req.Notes.Trim();
        employee.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        await _current.LogActivityAsync(
            _current.GetUserId(User),
            "UPDATE_EMPLOYEE",
            "Employee",
            employee.EmployeeID.ToString(),
            $"{employee.EmployeeCode} - {employee.FullName} ({employee.Position})");

        return Ok(new { message = "Cập nhật thông tin nhân viên thành công." });
    }

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] StatusRequest req)
    {
        if (!IsAuthorized()) return Forbid();

        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.EmployeeID == id);
        if (employee == null) return NotFound(new { message = "Không tìm thấy nhân viên." });

        var status = (req.EmploymentStatus ?? string.Empty).Trim();
        if (!ValidStatuses.Contains(status))
            return BadRequest(new { message = "Trạng thái làm việc không hợp lệ." });

        employee.EmploymentStatus = NormalizeStatus(status);
        employee.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _current.LogActivityAsync(
            _current.GetUserId(User),
            "UPDATE_EMPLOYEE_STATUS",
            "Employee",
            employee.EmployeeID.ToString(),
            $"{employee.EmployeeCode}: {employee.EmploymentStatus}");

        return Ok(new { message = "Đã cập nhật trạng thái nhân viên." });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!IsAuthorized()) return Forbid();

        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.EmployeeID == id);
        if (employee == null) return NotFound(new { message = "Không tìm thấy nhân viên." });

        var label = $"{employee.EmployeeCode} - {employee.FullName}";
        _db.Employees.Remove(employee);
        await _db.SaveChangesAsync();

        await _current.LogActivityAsync(
            _current.GetUserId(User),
            "DELETE_EMPLOYEE",
            "Employee",
            id.ToString(),
            label);

        return Ok(new { message = "Đã xóa hồ sơ nhân viên." });
    }

    private static string NormalizeStatus(string status)
    {
        if (status.Equals("OnLeave", StringComparison.OrdinalIgnoreCase)) return "OnLeave";
        if (status.Equals("Inactive", StringComparison.OrdinalIgnoreCase)) return "Inactive";
        return "Active";
    }
}
