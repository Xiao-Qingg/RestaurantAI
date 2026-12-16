USE [RestaurantAIReviewDB];
GO

-- 1. Cập nhật lại Roles đúng UTF-8
UPDATE dbo.Roles SET
    RoleName = N'Quản trị hệ thống',
    Description = N'Toàn quyền quản trị người dùng, nhà hàng, cấu hình, mô hình và dữ liệu toàn hệ thống.'
WHERE RoleCode = N'Admin';

UPDATE dbo.Roles SET
    RoleName = N'Quản lý nhà hàng',
    Description = N'Quản lý đánh giá, phân tích AI, duyệt/hiệu chỉnh và xem thống kê cho các nhà hàng được phân công.'
WHERE RoleCode = N'Manager';

-- 2. Cập nhật lại Permissions đúng UTF-8
UPDATE dbo.Permissions SET PermissionName = N'Quản lý tài khoản & phân quyền', ModuleName = N'Tài khoản', Description = N'Xem, thêm, sửa, khóa/mở khóa tài khoản và gán nhà hàng cho Manager' WHERE PermissionCode = N'users.manage';
UPDATE dbo.Permissions SET PermissionName = N'Xem danh sách nhà hàng', ModuleName = N'Nhà hàng', Description = N'Xem thông tin nhà hàng (Manager chỉ xem nhà hàng được gán)' WHERE PermissionCode = N'restaurants.view';
UPDATE dbo.Permissions SET PermissionName = N'Thêm/sửa/ngừng hoạt động nhà hàng', ModuleName = N'Nhà hàng', Description = N'Tạo mới, cập nhật và thay đổi trạng thái hoạt động của nhà hàng' WHERE PermissionCode = N'restaurants.manage';
UPDATE dbo.Permissions SET PermissionName = N'Xem và tìm kiếm đánh giá', ModuleName = N'Đánh giá', Description = N'Xem danh sách và chi tiết đánh giá thuộc phạm vi quản lý' WHERE PermissionCode = N'reviews.view';
UPDATE dbo.Permissions SET PermissionName = N'Thêm/sửa/ẩn/import đánh giá', ModuleName = N'Đánh giá', Description = N'Thêm tay, import CSV/Excel, cập nhật hoặc ẩn đánh giá' WHERE PermissionCode = N'reviews.manage';
UPDATE dbo.Permissions SET PermissionName = N'Kích hoạt phân tích AI', ModuleName = N'Phân tích AI', Description = N'Chạy phân tích đơn lẻ, hàng loạt và đặt kết quả chính thức' WHERE PermissionCode = N'ai.analyze';
UPDATE dbo.Permissions SET PermissionName = N'Duyệt và hiệu chỉnh kết quả AI', ModuleName = N'Hiệu chỉnh', Description = N'Xác nhận, xác nhận hàng loạt, thêm/sửa/gỡ nhãn hiệu lực' WHERE PermissionCode = N'corrections.review';
UPDATE dbo.Permissions SET PermissionName = N'Xem dashboard & xuất báo cáo', ModuleName = N'Thống kê', Description = N'Xem thống kê tổng quan, khía cạnh, cảm xúc, xu hướng và xuất CSV' WHERE PermissionCode = N'dashboard.view';
UPDATE dbo.Permissions SET PermissionName = N'Xem kết quả thử nghiệm mô hình', ModuleName = N'Mô hình', Description = N'Xem danh sách thử nghiệm, so sánh Baseline vs LLM và dự đoán mẫu' WHERE PermissionCode = N'experiments.view';
UPDATE dbo.Permissions SET PermissionName = N'Import/xóa kết quả thử nghiệm', ModuleName = N'Mô hình', Description = N'Ghi nhận kết quả thử nghiệm và dự đoán từ script CLI' WHERE PermissionCode = N'experiments.manage';
UPDATE dbo.Permissions SET PermissionName = N'Xem cấu hình & trạng thái AI', ModuleName = N'Cấu hình', Description = N'Xem taxonomy khía cạnh và trạng thái kết nối AI/API' WHERE PermissionCode = N'config.view';
UPDATE dbo.Permissions SET PermissionName = N'Cập nhật taxonomy & cấu hình', ModuleName = N'Cấu hình', Description = N'Bật/tắt khía cạnh, sửa mô tả và phương pháp phân tích mặc định' WHERE PermissionCode = N'config.manage';
UPDATE dbo.Permissions SET PermissionName = N'Xem nhật ký hoạt động', ModuleName = N'Cấu hình', Description = N'Xem lịch sử thao tác hệ thống' WHERE PermissionCode = N'logs.view';

-- 3. Cập nhật lại AspectCategories đúng UTF-8
UPDATE dbo.AspectCategories SET AspectName = N'Chất lượng món ăn', Description = N'Hương vị, độ tươi ngon, cách chế biến, trình bày món ăn' WHERE AspectCode = N'FOOD_QUALITY';
UPDATE dbo.AspectCategories SET AspectName = N'Khẩu phần & đa dạng món', Description = N'Lượng thức ăn, thực đơn đa dạng, lựa chọn món' WHERE AspectCode = N'FOOD_PORTION';
UPDATE dbo.AspectCategories SET AspectName = N'Chất lượng phục vụ', Description = N'Thái độ nhân viên, tốc độ phục vụ, sự nhiệt tình và chuyên nghiệp' WHERE AspectCode = N'SERVICE';
UPDATE dbo.AspectCategories SET AspectName = N'Giá cả & giá trị', Description = N'Mức giá hợp lý, tương xứng chất lượng, khuyến mãi' WHERE AspectCode = N'PRICE';
UPDATE dbo.AspectCategories SET AspectName = N'Không gian & trang trí', Description = N'Không gian quán, ánh sáng, âm nhạc, sự thoải mái, chỗ ngồi' WHERE AspectCode = N'AMBIENCE';
UPDATE dbo.AspectCategories SET AspectName = N'Vệ sinh & an toàn', Description = N'Độ sạch sẽ bàn ghế, chén bát, khu vực vệ sinh, an toàn thực phẩm' WHERE AspectCode = N'CLEANLINESS';
UPDATE dbo.AspectCategories SET AspectName = N'Vị trí & gửi xe', Description = N'Vị trí dễ tìm, chỗ để xe, thuận tiện di chuyển' WHERE AspectCode = N'LOCATION';
UPDATE dbo.AspectCategories SET AspectName = N'Đánh giá tổng quan', Description = N'Cảm nhận chung về nhà hàng, ý định quay lại hoặc giới thiệu' WHERE AspectCode = N'GENERAL';

-- 4. Cập nhật lại SystemSettings đúng UTF-8
UPDATE dbo.SystemSettings SET Description = N'Phương pháp phân tích AI mặc định (Baseline hoặc LLM)' WHERE SettingKey = N'DefaultAnalysisMethod';
UPDATE dbo.SystemSettings SET Description = N'Số lượng đánh giá tối đa trong một lần phân tích hàng loạt' WHERE SettingKey = N'MaxBatchSize';

-- 5. Cập nhật lại Restaurants đúng UTF-8
UPDATE dbo.Restaurants SET
    Name = N'Nhà hàng Sen Việt - Quận 1',
    Address = N'123 Lê Lợi, Quận 1, TP.HCM',
    Category = N'Ẩm thực Việt Nam',
    Description = N'Nhà hàng ẩm thực truyền thống Việt Nam phục vụ gia đình và khách du lịch.'
WHERE Code = N'RES-001';

UPDATE dbo.Restaurants SET
    Name = N'Lẩu Nướng Phố Đêm - Cầu Giấy',
    Address = N'45 Trần Thái Tông, Cầu Giấy, Hà Nội',
    Category = N'Lẩu & Nướng',
    Description = N'Không gian trẻ trung chuyên buffet lẩu nướng than hoa.'
WHERE Code = N'RES-002';

UPDATE dbo.Restaurants SET
    Name = N'Bistro Biển Xanh - Sơn Trà',
    Address = N'88 Võ Nguyên Giáp, Sơn Trà, Đà Nẵng',
    Category = N'Hải sản & Âu',
    Description = N'Nhà hàng hải sản tươi sống và món Âu view biển.'
WHERE Code = N'RES-003';
GO
