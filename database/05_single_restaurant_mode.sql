USE [RestaurantAIReviewDB];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- ============================================================================
-- CHUYỂN HỆ THỐNG SANG MÔ HÌNH QUẢN LÝ 1 NHÀ HÀNG DUY NHẤT (SINGLE RESTAURANT)
-- ============================================================================

DECLARE @MainResId INT = (SELECT TOP 1 RestaurantID FROM dbo.Restaurants ORDER BY RestaurantID ASC);

IF @MainResId IS NOT NULL
BEGIN
    -- Đảm bảo nhà hàng chính luôn hoạt động và đặt tên gọn
    UPDATE dbo.Restaurants
    SET Name = N'Nhà hàng Sen Việt',
        Address = N'123 Lê Lợi, Quận 1, TP.HCM',
        Category = N'Ẩm thực Việt Nam',
        IsActive = 1
    WHERE RestaurantID = @MainResId;

    -- Gom toàn bộ đánh giá về nhà hàng duy nhất (bỏ qua nếu có ExternalReviewKey trùng hiếm gặp)
    UPDATE r
    SET r.RestaurantID = @MainResId
    FROM dbo.Reviews r
    WHERE r.RestaurantID <> @MainResId;

    -- Xóa phân quyền đa chi nhánh cũ & các nhà hàng phụ
    DELETE FROM dbo.UserRestaurants;
    DELETE FROM dbo.Restaurants WHERE RestaurantID <> @MainResId;
END

-- Cập nhật mô tả phân quyền cho khớp mô hình 1 nhà hàng
UPDATE dbo.Roles
SET Description = N'Quản lý đánh giá, phân tích AI, duyệt/hiệu chỉnh và xem thống kê chất lượng dịch vụ của nhà hàng.'
WHERE RoleCode = N'Manager';

UPDATE dbo.Permissions
SET PermissionName = N'Quản lý tài khoản & phân quyền',
    Description = N'Xem, thêm, sửa, khóa/mở khóa tài khoản Admin và Manager'
WHERE PermissionCode = N'users.manage';

UPDATE dbo.Permissions
SET PermissionName = N'Xem thông tin nhà hàng',
    Description = N'Xem hồ sơ thông tin nhà hàng'
WHERE PermissionCode = N'restaurants.view';

UPDATE dbo.Permissions
SET PermissionName = N'Cập nhật thông tin nhà hàng',
    Description = N'Chỉnh sửa thông tin hồ sơ nhà hàng'
WHERE PermissionCode = N'restaurants.manage';

-- Gọn tên Manager mặc định (không gắn tên chi nhánh)
UPDATE dbo.Users
SET FullName = N'Nguyễn Minh Anh (Quản lý nhà hàng)'
WHERE Username = N'manager1';

-- Ẩn/khóa hoặc xóa manager2 nếu chưa có bản ghi tham chiếu để tránh thừa
IF EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'manager2')
BEGIN
    UPDATE dbo.Users SET IsActive = 0, FullName = N'Trần Hoàng Nam (Ngừng sử dụng)' WHERE Username = N'manager2';
END
GO

SELECT RestaurantID, Code, Name, IsActive FROM dbo.Restaurants;
SELECT COUNT(*) AS TotalReviewsInSingleRestaurant FROM dbo.Reviews;
GO
