USE [RestaurantAIReviewDB];
GO

-- ============================================================================
-- 1. ROLES & PERMISSIONS MATRIX
-- ============================================================================
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleCode = N'Admin')
    INSERT INTO dbo.Roles (RoleCode, RoleName, Description)
    VALUES (N'Admin', N'Quản trị hệ thống', N'Toàn quyền quản trị người dùng, nhà hàng, cấu hình, mô hình và dữ liệu toàn hệ thống.');

IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleCode = N'Manager')
    INSERT INTO dbo.Roles (RoleCode, RoleName, Description)
    VALUES (N'Manager', N'Quản lý nhà hàng', N'Quản lý đánh giá, phân tích AI, duyệt/hiệu chỉnh và xem thống kê cho các nhà hàng được phân công.');
GO

DECLARE @Perms TABLE (Code NVARCHAR(100), Name NVARCHAR(150), ModName NVARCHAR(100), Descr NVARCHAR(500));
INSERT INTO @Perms VALUES
(N'users.manage',        N'Quản lý tài khoản & phân quyền',   N'Tài khoản',      N'Xem, thêm, sửa, khóa/mở khóa tài khoản và gán nhà hàng cho Manager'),
(N'restaurants.view',    N'Xem danh sách nhà hàng',           N'Nhà hàng',       N'Xem thông tin nhà hàng (Manager chỉ xem nhà hàng được gán)'),
(N'restaurants.manage',  N'Thêm/sửa/ngừng hoạt động nhà hàng',N'Nhà hàng',       N'Tạo mới, cập nhật và thay đổi trạng thái hoạt động của nhà hàng'),
(N'reviews.view',        N'Xem và tìm kiếm đánh giá',         N'Đánh giá',       N'Xem danh sách và chi tiết đánh giá thuộc phạm vi quản lý'),
(N'reviews.manage',      N'Thêm/sửa/ẩn/import đánh giá',      N'Đánh giá',       N'Thêm tay, import CSV/Excel, cập nhật hoặc ẩn đánh giá'),
(N'ai.analyze',          N'Kích hoạt phân tích AI',           N'Phân tích AI',   N'Chạy phân tích đơn lẻ, hàng loạt và đặt kết quả chính thức'),
(N'corrections.review',  N'Duyệt và hiệu chỉnh kết quả AI',   N'Hiệu chỉnh',     N'Xác nhận, xác nhận hàng loạt, thêm/sửa/gỡ nhãn hiệu lực'),
(N'dashboard.view',      N'Xem dashboard & xuất báo cáo',     N'Thống kê',       N'Xem thống kê tổng quan, khía cạnh, cảm xúc, xu hướng và xuất CSV'),
(N'experiments.view',    N'Xem kết quả thử nghiệm mô hình',   N'Mô hình',        N'Xem danh sách thử nghiệm, so sánh Baseline vs LLM và dự đoán mẫu'),
(N'experiments.manage',  N'Import/xóa kết quả thử nghiệm',    N'Mô hình',        N'Ghi nhận kết quả thử nghiệm và dự đoán từ script CLI'),
(N'config.view',         N'Xem cấu hình & trạng thái AI',     N'Cấu hình',       N'Xem taxonomy khía cạnh và trạng thái kết nối AI/API'),
(N'config.manage',       N'Cập nhật taxonomy & cấu hình',     N'Cấu hình',       N'Bật/tắt khía cạnh, sửa mô tả và phương pháp phân tích mặc định'),
(N'logs.view',           N'Xem nhật ký hoạt động',            N'Cấu hình',       N'Xem lịch sử thao tác hệ thống');

INSERT INTO dbo.Permissions (PermissionCode, PermissionName, ModuleName, Description)
SELECT p.Code, p.Name, p.ModName, p.Descr
FROM @Perms p
WHERE NOT EXISTS (SELECT 1 FROM dbo.Permissions existing WHERE existing.PermissionCode = p.Code);
GO

-- Admin: tất cả quyền
DECLARE @AdminRoleID INT = (SELECT RoleID FROM dbo.Roles WHERE RoleCode = N'Admin');
DECLARE @ManagerRoleID INT = (SELECT RoleID FROM dbo.Roles WHERE RoleCode = N'Manager');

INSERT INTO dbo.RolePermissions (RoleID, PermissionID)
SELECT @AdminRoleID, p.PermissionID
FROM dbo.Permissions p
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.RolePermissions rp WHERE rp.RoleID = @AdminRoleID AND rp.PermissionID = p.PermissionID
);

-- Manager: các quyền nghiệp vụ trên phạm vi nhà hàng được gán
INSERT INTO dbo.RolePermissions (RoleID, PermissionID)
SELECT @ManagerRoleID, p.PermissionID
FROM dbo.Permissions p
WHERE p.PermissionCode IN (
    N'restaurants.view',
    N'reviews.view',
    N'reviews.manage',
    N'ai.analyze',
    N'corrections.review',
    N'dashboard.view',
    N'experiments.view',
    N'config.view'
)
AND NOT EXISTS (
    SELECT 1 FROM dbo.RolePermissions rp WHERE rp.RoleID = @ManagerRoleID AND rp.PermissionID = p.PermissionID
);
GO

-- ============================================================================
-- 2. ASPECT TAXONOMY (Dựa trên nhóm khía cạnh nhà hàng VN-MSASar / ABSA chuẩn)
-- ============================================================================
DECLARE @Aspects TABLE (Code NVARCHAR(80), Name NVARCHAR(150), Descr NVARCHAR(500), Ord INT);
INSERT INTO @Aspects VALUES
(N'FOOD_QUALITY',   N'Chất lượng món ăn',       N'Hương vị, độ tươi ngon, cách chế biến, trình bày món ăn', 1),
(N'FOOD_PORTION',   N'Khẩu phần & đa dạng món', N'Lượng thức ăn, thực đơn đa dạng, lựa chọn món', 2),
(N'SERVICE',        N'Chất lượng phục vụ',      N'Thái độ nhân viên, tốc độ phục vụ, sự nhiệt tình và chuyên nghiệp', 3),
(N'PRICE',          N'Giá cả & giá trị',        N'Mức giá hợp lý, tương xứng chất lượng, khuyến mãi', 4),
(N'AMBIENCE',       N'Không gian & trang trí',  N'Không gian quán, ánh sáng, âm nhạc, sự thoải mái, chỗ ngồi', 5),
(N'CLEANLINESS',    N'Vệ sinh & an toàn',       N'Độ sạch sẽ bàn ghế, chén bát, khu vực vệ sinh, an toàn thực phẩm', 6),
(N'LOCATION',       N'Vị trí & gửi xe',         N'Vị trí dễ tìm, chỗ để xe, thuận tiện di chuyển', 7),
(N'GENERAL',        N'Đánh giá tổng quan',      N'Cảm nhận chung về nhà hàng, ý định quay lại hoặc giới thiệu', 8);

INSERT INTO dbo.AspectCategories (AspectCode, AspectName, Description, DisplayOrder, IsActive)
SELECT a.Code, a.Name, a.Descr, a.Ord, 1
FROM @Aspects a
WHERE NOT EXISTS (SELECT 1 FROM dbo.AspectCategories existing WHERE existing.AspectCode = a.Code);
GO

-- ============================================================================
-- 3. SYSTEM SETTINGS TỐI GIẢN (Module 8)
-- ============================================================================
IF NOT EXISTS (SELECT 1 FROM dbo.SystemSettings WHERE SettingKey = N'DefaultAnalysisMethod')
    INSERT INTO dbo.SystemSettings (SettingKey, SettingValue, Description)
    VALUES (N'DefaultAnalysisMethod', N'Baseline', N'Phương pháp phân tích AI mặc định (Baseline hoặc LLM)');

IF NOT EXISTS (SELECT 1 FROM dbo.SystemSettings WHERE SettingKey = N'MaxBatchSize')
    INSERT INTO dbo.SystemSettings (SettingKey, SettingValue, Description)
    VALUES (N'MaxBatchSize', N'100', N'Số lượng đánh giá tối đa trong một lần phân tích hàng loạt');
GO

-- ============================================================================
-- 4. SAMPLE RESTAURANTS (Đa nhà hàng)
-- ============================================================================
IF NOT EXISTS (SELECT 1 FROM dbo.Restaurants WHERE Code = N'RES-001')
    INSERT INTO dbo.Restaurants (Code, Name, Address, Phone, Category, Description, IsActive)
    VALUES (N'RES-001', N'Nhà hàng Sen Việt - Quận 1', N'123 Lê Lợi, Quận 1, TP.HCM', N'028-3822-1101', N'Ẩm thực Việt Nam', N'Nhà hàng ẩm thực truyền thống Việt Nam phục vụ gia đình và khách du lịch.', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Restaurants WHERE Code = N'RES-002')
    INSERT INTO dbo.Restaurants (Code, Name, Address, Phone, Category, Description, IsActive)
    VALUES (N'RES-002', N'Lẩu Nướng Phố Đêm - Cầu Giấy', N'45 Trần Thái Tông, Cầu Giấy, Hà Nội', N'024-3795-2202', N'Lẩu & Nướng', N'Không gian trẻ trung chuyên buffet lẩu nướng than hoa.', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Restaurants WHERE Code = N'RES-003')
    INSERT INTO dbo.Restaurants (Code, Name, Address, Phone, Category, Description, IsActive)
    VALUES (N'RES-003', N'Bistro Biển Xanh - Sơn Trà', N'88 Võ Nguyên Giáp, Sơn Trà, Đà Nẵng', N'0236-399-3303', N'Hải sản & Âu', N'Nhà hàng hải sản tươi sống và món Âu view biển.', 1);
GO
