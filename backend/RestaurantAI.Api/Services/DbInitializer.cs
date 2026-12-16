using Microsoft.EntityFrameworkCore;
using RestaurantAI.Api.Data;
using RestaurantAI.Api.Models;

namespace RestaurantAI.Api.Services;

/// <summary>
/// Khởi tạo tài khoản mặc định cho 03 vai trò (Admin, Manager, Customer) theo đúng Thiết kế hệ thống.
/// Không tạo chi nhánh phụ hay dữ liệu cũ lệch taxonomy VN-MSASar v3.
/// </summary>
public static class DbInitializer
{
    public static async Task SeedAsync(AppDbContext db)
    {
        var adminRole = await db.Roles.FirstOrDefaultAsync(r => r.RoleCode == "Admin");
        var managerRole = await db.Roles.FirstOrDefaultAsync(r => r.RoleCode == "Manager");
        var staffRole = await db.Roles.FirstOrDefaultAsync(r => r.RoleCode == "Staff");
        var customerRole = await db.Roles.FirstOrDefaultAsync(r => r.RoleCode == "Customer");
        if (adminRole == null || managerRole == null) return;

        if (!await db.Users.AnyAsync(u => u.Username == "admin"))
        {
            db.Users.Add(new User
            {
                Username = "admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                FullName = "Quản trị viên Hệ thống",
                Email = "admin@restaurant-ai.local",
                RoleID = adminRole.RoleID,
                IsActive = true
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Users.AnyAsync(u => u.Username == "manager1"))
        {
            db.Users.Add(new User
            {
                Username = "manager1",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Manager@123"),
                FullName = "Nguyễn Minh Anh (Quản lý nhà hàng)",
                Email = "manager1@restaurant-ai.local",
                RoleID = managerRole.RoleID,
                IsActive = true
            });
            await db.SaveChangesAsync();
        }

        if (staffRole != null && !await db.Users.AnyAsync(u => u.Username == "staff1"))
        {
            db.Users.Add(new User
            {
                Username = "staff1",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Staff@123"),
                FullName = "Phạm Quốc Bảo (Nhân viên phục vụ)",
                Email = "staff1@restaurant-ai.local",
                RoleID = staffRole.RoleID,
                IsActive = true
            });
            await db.SaveChangesAsync();
        }

        if (customerRole != null && !await db.Users.AnyAsync(u => u.Username == "customer1"))
        {
            db.Users.Add(new User
            {
                Username = "customer1",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Customer@123"),
                FullName = "Lê Thảo Vy",
                Email = "customer1@restaurant-ai.local",
                RoleID = customerRole.RoleID,
                IsActive = true
            });
            await db.SaveChangesAsync();
        }
    }
}
