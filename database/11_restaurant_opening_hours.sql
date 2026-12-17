SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
USE RestaurantAIReviewDB;
GO

-- 1. Giữ cột OpeningHours cho hồ sơ Nhà hàng Sen Việt
IF COL_LENGTH('dbo.Restaurants', 'OpeningHours') IS NULL
BEGIN
    ALTER TABLE dbo.Restaurants ADD OpeningHours NVARCHAR(120) NULL;
END
GO

UPDATE dbo.Restaurants
SET OpeningHours = ISNULL(OpeningHours, N'09:00 - 22:30 hằng ngày')
WHERE Code = N'RES-001';
GO

-- 2. Gỡ bỏ hoàn toàn vai trò Staff, tài khoản staff1 và các quyền vận hành bàn/đơn hàng
DELETE FROM dbo.RolePermissions
WHERE RoleID IN (SELECT RoleID FROM dbo.Roles WHERE RoleCode = N'Staff')
   OR PermissionID IN (SELECT PermissionID FROM dbo.Permissions WHERE PermissionCode IN (N'tables.manage', N'orders.manage', N'customers.view'));

DELETE FROM dbo.ActivityLogs
WHERE UserID IN (SELECT UserID FROM dbo.Users WHERE Username = N'staff1');

IF OBJECT_ID('dbo.Orders', 'U') IS NOT NULL
BEGIN
    UPDATE dbo.Orders SET CreatedBy = NULL WHERE CreatedBy IN (SELECT UserID FROM dbo.Users WHERE Username = N'staff1');
END

DELETE FROM dbo.Users WHERE Username = N'staff1';
DELETE FROM dbo.Roles WHERE RoleCode = N'Staff';
DELETE FROM dbo.Permissions WHERE PermissionCode IN (N'tables.manage', N'orders.manage', N'customers.view');
GO

-- 3. Xóa bảng vận hành dư thừa (OrderItems, Orders, DiningTables) nếu tồn tại
IF OBJECT_ID('dbo.OrderItems', 'U') IS NOT NULL DROP TABLE dbo.OrderItems;
IF OBJECT_ID('dbo.Orders', 'U') IS NOT NULL DROP TABLE dbo.Orders;
IF OBJECT_ID('dbo.DiningTables', 'U') IS NOT NULL DROP TABLE dbo.DiningTables;
GO
