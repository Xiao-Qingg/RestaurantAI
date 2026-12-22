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

        if (customerRole != null && !await db.Users.AnyAsync(u => u.RoleID == customerRole.RoleID))
        {
            db.Users.Add(new User
            {
                Username = "lethaovy",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Customer@123"),
                FullName = "Lê Thảo Vy",
                Email = "lethaovy@gmail.com",
                RoleID = customerRole.RoleID,
                IsActive = true
            });
            await db.SaveChangesAsync();
        }

        await EnsureEmployeesTableAndSeedAsync(db);
    }

    private static async Task EnsureEmployeesTableAndSeedAsync(AppDbContext db)
    {
        var provider = db.Database.ProviderName ?? string.Empty;
        if (provider.Contains("Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            await db.Database.ExecuteSqlRawAsync(@"
                CREATE TABLE IF NOT EXISTS Employees (
                    EmployeeID INTEGER PRIMARY KEY AUTOINCREMENT,
                    RestaurantID INTEGER NOT NULL,
                    EmployeeCode TEXT NOT NULL UNIQUE,
                    FullName TEXT NOT NULL,
                    Position TEXT NOT NULL,
                    Department TEXT NOT NULL,
                    Shift TEXT NOT NULL,
                    Phone TEXT,
                    Email TEXT,
                    HireDate TEXT,
                    EmploymentStatus TEXT NOT NULL DEFAULT 'Active',
                    Notes TEXT,
                    CreatedAt TEXT NOT NULL,
                    UpdatedAt TEXT,
                    FOREIGN KEY (RestaurantID) REFERENCES Restaurants(RestaurantID)
                );");
        }
        else
        {
            await db.Database.ExecuteSqlRawAsync(@"
                IF OBJECT_ID('dbo.Employees', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.Employees (
                        EmployeeID INT IDENTITY(1,1) PRIMARY KEY,
                        RestaurantID INT NOT NULL,
                        EmployeeCode NVARCHAR(30) NOT NULL UNIQUE,
                        FullName NVARCHAR(150) NOT NULL,
                        Position NVARCHAR(100) NOT NULL,
                        Department NVARCHAR(100) NOT NULL,
                        Shift NVARCHAR(100) NOT NULL,
                        Phone NVARCHAR(30) NULL,
                        Email NVARCHAR(150) NULL,
                        HireDate DATETIME2 NULL,
                        EmploymentStatus NVARCHAR(30) NOT NULL DEFAULT 'Active',
                        Notes NVARCHAR(500) NULL,
                        CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
                        UpdatedAt DATETIME2 NULL,
                        CONSTRAINT FK_Employees_Restaurants FOREIGN KEY (RestaurantID) REFERENCES dbo.Restaurants(RestaurantID)
                    );
                END");
        }

        if (await db.Employees.AnyAsync()) return;

        var restaurant = await db.Restaurants.OrderBy(r => r.RestaurantID).FirstOrDefaultAsync();
        if (restaurant == null) return;

        var seed = new List<Employee>
        {
            new() { RestaurantID = restaurant.RestaurantID, EmployeeCode = "NV-001", FullName = "Nguyễn Hoàng Nam", Position = "Bếp trưởng", Department = "Bếp", Shift = "Toàn thời gian", Phone = "0903124561", Email = "hoangnam@senviet.vn", HireDate = new DateTime(2021, 3, 15), EmploymentStatus = "Active", Notes = "Phụ trách bếp nóng và thiết kế thực đơn theo mùa." },
            new() { RestaurantID = restaurant.RestaurantID, EmployeeCode = "NV-002", FullName = "Trần Thị Kim Lan", Position = "Đầu bếp chính", Department = "Bếp", Shift = "Ca sáng (08:00 – 15:00)", Phone = "0908456123", Email = "kimlan@senviet.vn", HireDate = new DateTime(2022, 1, 10), EmploymentStatus = "Active", Notes = "Chuyên các món phở, bún và nước dùng truyền thống." },
            new() { RestaurantID = restaurant.RestaurantID, EmployeeCode = "NV-003", FullName = "Phạm Văn Dũng", Position = "Phụ bếp", Department = "Bếp", Shift = "Ca chiều (15:00 – 22:30)", Phone = "0912345678", HireDate = new DateTime(2023, 6, 1), EmploymentStatus = "Active", Notes = "Chuẩn bị nguyên liệu và sơ chế." },
            new() { RestaurantID = restaurant.RestaurantID, EmployeeCode = "NV-004", FullName = "Lê Ngọc Bích", Position = "Quản lý ca", Department = "Quản lý", Shift = "Ca sáng (08:00 – 15:00)", Phone = "0934567891", Email = "ngocbich@senviet.vn", HireDate = new DateTime(2021, 11, 20), EmploymentStatus = "Active", Notes = "Điều phối nhân sự sảnh và xử lý phản hồi khách tại bàn." },
            new() { RestaurantID = restaurant.RestaurantID, EmployeeCode = "NV-005", FullName = "Vũ Minh Khôi", Position = "Quản lý ca", Department = "Quản lý", Shift = "Ca chiều (15:00 – 22:30)", Phone = "0976543210", Email = "minhkhoi@senviet.vn", HireDate = new DateTime(2022, 8, 5), EmploymentStatus = "Active", Notes = "Chịu trách nhiệm ca tối và bàn giao doanh thu." },
            new() { RestaurantID = restaurant.RestaurantID, EmployeeCode = "NV-006", FullName = "Đặng Thu Hà", Position = "Thu ngân", Department = "Thu ngân & Lễ tân", Shift = "Ca sáng (08:00 – 15:00)", Phone = "0981234567", Email = "thuha@senviet.vn", HireDate = new DateTime(2023, 2, 14), EmploymentStatus = "Active" },
            new() { RestaurantID = restaurant.RestaurantID, EmployeeCode = "NV-007", FullName = "Bùi Khánh Linh", Position = "Lễ tân", Department = "Thu ngân & Lễ tân", Shift = "Ca chiều (15:00 – 22:30)", Phone = "0963258741", Email = "khanhlinh@senviet.vn", HireDate = new DateTime(2024, 1, 8), EmploymentStatus = "OnLeave", Notes = "Nghỉ phép gia đình từ 20/12 đến 25/12." },
            new() { RestaurantID = restaurant.RestaurantID, EmployeeCode = "NV-008", FullName = "Ngô Gia Bảo", Position = "Phục vụ", Department = "Phục vụ", Shift = "Ca sáng (08:00 – 15:00)", Phone = "0945123789", HireDate = new DateTime(2023, 9, 12), EmploymentStatus = "Active" },
            new() { RestaurantID = restaurant.RestaurantID, EmployeeCode = "NV-009", FullName = "Hoàng Mai Phương", Position = "Phục vụ", Department = "Phục vụ", Shift = "Ca chiều (15:00 – 22:30)", Phone = "0918765432", HireDate = new DateTime(2024, 3, 20), EmploymentStatus = "Active" },
            new() { RestaurantID = restaurant.RestaurantID, EmployeeCode = "NV-010", FullName = "Đỗ Thành Long", Position = "Phục vụ", Department = "Phục vụ", Shift = "Ca chiều (15:00 – 22:30)", Phone = "0909988776", HireDate = new DateTime(2022, 5, 18), EmploymentStatus = "Inactive", Notes = "Đã nghỉ việc từ tháng 10/2026." }
        };

        db.Employees.AddRange(seed);
        await db.SaveChangesAsync();
    }
}
