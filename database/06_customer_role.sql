USE [RestaurantAIReviewDB];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Thêm vai trò Customer (Khách hàng)
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleCode = N'Customer')
    INSERT INTO dbo.Roles (RoleCode, RoleName, Description)
    VALUES (N'Customer', N'Khách hàng', N'Khách hàng xem thông tin nhà hàng, gửi đánh giá dịch vụ và theo dõi đánh giá của bản thân.');

-- 2. Thêm quyền dành riêng cho Customer
IF NOT EXISTS (SELECT 1 FROM dbo.Permissions WHERE PermissionCode = N'customer.reviews.create')
    INSERT INTO dbo.Permissions (PermissionCode, PermissionName, ModuleName, Description)
    VALUES (N'customer.reviews.create', N'Gửi đánh giá chất lượng dịch vụ', N'Khách hàng', N'Khách hàng viết và gửi đánh giá trực tiếp trên cổng thông tin nhà hàng');

IF NOT EXISTS (SELECT 1 FROM dbo.Permissions WHERE PermissionCode = N'customer.reviews.view_own')
    INSERT INTO dbo.Permissions (PermissionCode, PermissionName, ModuleName, Description)
    VALUES (N'customer.reviews.view_own', N'Xem lịch sử đánh giá cá nhân', N'Khách hàng', N'Xem các đánh giá bản thân đã gửi và kết quả phân tích AI');

DECLARE @CustomerRoleID INT = (SELECT RoleID FROM dbo.Roles WHERE RoleCode = N'Customer');
DECLARE @AdminRoleID INT = (SELECT RoleID FROM dbo.Roles WHERE RoleCode = N'Admin');

INSERT INTO dbo.RolePermissions (RoleID, PermissionID)
SELECT @CustomerRoleID, p.PermissionID
FROM dbo.Permissions p
WHERE p.PermissionCode IN (N'customer.reviews.create', N'customer.reviews.view_own')
AND NOT EXISTS (
    SELECT 1 FROM dbo.RolePermissions rp WHERE rp.RoleID = @CustomerRoleID AND rp.PermissionID = p.PermissionID
);

-- Admin cũng có đủ quyền mới trong ma trận quyền
INSERT INTO dbo.RolePermissions (RoleID, PermissionID)
SELECT @AdminRoleID, p.PermissionID
FROM dbo.Permissions p
WHERE p.PermissionCode IN (N'customer.reviews.create', N'customer.reviews.view_own')
AND NOT EXISTS (
    SELECT 1 FROM dbo.RolePermissions rp WHERE rp.RoleID = @AdminRoleID AND rp.PermissionID = p.PermissionID
);
GO

SELECT RoleID, RoleCode, RoleName FROM dbo.Roles ORDER BY RoleID;
GO
