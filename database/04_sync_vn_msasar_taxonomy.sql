USE [RestaurantAIReviewDB];
GO

-- ============================================================================
-- ĐỒNG BỘ TAXONOMY 9 KHÍA CẠNH GỐC TỪ VN-MSASAR V3 (restaurant + vi)
-- FOOD, SERVICE, PRICE, OVERALL, AMBIANCE, LOCATION, CLEANLINESS, AMENITIES, ROOM
-- ============================================================================

DECLARE @VnAspects TABLE (Code NVARCHAR(80), Name NVARCHAR(150), Descr NVARCHAR(500), Ord INT);
INSERT INTO @VnAspects VALUES
(N'FOOD',        N'Đồ ăn & thức uống',       N'Hương vị, chất lượng món ăn, khẩu phần, thực đơn, đồ uống', 1),
(N'SERVICE',     N'Chất lượng phục vụ',      N'Thái độ nhân viên, tốc độ phục vụ, sự chuyên nghiệp và nhiệt tình', 2),
(N'PRICE',       N'Giá cả & giá trị',        N'Mức giá hợp lý, tương xứng chất lượng, khuyến mãi', 3),
(N'OVERALL',     N'Đánh giá tổng quan',      N'Cảm nhận chung về nhà hàng, ý định quay lại hoặc giới thiệu', 4),
(N'AMBIANCE',    N'Không gian & trang trí',  N'Không gian quán, ánh sáng, âm nhạc, sự thoải mái, bài trí', 5),
(N'LOCATION',    N'Vị trí & di chuyển',      N'Vị trí dễ tìm, chỗ gửi xe, thuận tiện đi lại', 6),
(N'CLEANLINESS', N'Vệ sinh & sạch sẽ',       N'Độ sạch sẽ bàn ghế, chén bát, khu vực ăn uống và vệ sinh', 7),
(N'AMENITIES',   N'Tiện ích đi kèm',         N'Wifi, máy lạnh, chỗ đậu xe, tiện nghi hỗ trợ khách hàng', 8),
(N'ROOM',        N'Phòng riêng / Khu ngồi',  N'Phòng VIP, phòng riêng gia đình, khu vực bàn ngồi riêng', 9);

-- Thêm mới các mã chưa có
INSERT INTO dbo.AspectCategories (AspectCode, AspectName, Description, DisplayOrder, IsActive)
SELECT v.Code, v.Name, v.Descr, v.Ord, 1
FROM @VnAspects v
WHERE NOT EXISTS (SELECT 1 FROM dbo.AspectCategories a WHERE a.AspectCode = v.Code);

-- Cập nhật thông tin chuẩn cho 9 mã gốc
UPDATE a
SET a.AspectName = v.Name,
    a.Description = v.Descr,
    a.DisplayOrder = v.Ord,
    a.IsActive = 1
FROM dbo.AspectCategories a
JOIN @VnAspects v ON a.AspectCode = v.Code;

-- Chuyển dữ liệu seed cũ (nếu có) từ mã tạm sang mã chuẩn VN-MSASar v3
DECLARE @FoodId INT = (SELECT AspectID FROM dbo.AspectCategories WHERE AspectCode = N'FOOD');
DECLARE @AmbId  INT = (SELECT AspectID FROM dbo.AspectCategories WHERE AspectCode = N'AMBIANCE');
DECLARE @OvrId  INT = (SELECT AspectID FROM dbo.AspectCategories WHERE AspectCode = N'OVERALL');

UPDATE dbo.AIAnalysisItems SET AspectID = @FoodId WHERE AspectID IN (SELECT AspectID FROM dbo.AspectCategories WHERE AspectCode IN (N'FOOD_QUALITY', N'FOOD_PORTION'));
UPDATE dbo.AIAnalysisItems SET AspectID = @AmbId  WHERE AspectID IN (SELECT AspectID FROM dbo.AspectCategories WHERE AspectCode = N'AMBIENCE');
UPDATE dbo.AIAnalysisItems SET AspectID = @OvrId  WHERE AspectID IN (SELECT AspectID FROM dbo.AspectCategories WHERE AspectCode = N'GENERAL');

UPDATE dbo.EffectiveAnalysisLabels SET AspectID = @FoodId WHERE AspectID IN (SELECT AspectID FROM dbo.AspectCategories WHERE AspectCode IN (N'FOOD_QUALITY', N'FOOD_PORTION'));
UPDATE dbo.EffectiveAnalysisLabels SET AspectID = @AmbId  WHERE AspectID IN (SELECT AspectID FROM dbo.AspectCategories WHERE AspectCode = N'AMBIENCE');
UPDATE dbo.EffectiveAnalysisLabels SET AspectID = @OvrId  WHERE AspectID IN (SELECT AspectID FROM dbo.AspectCategories WHERE AspectCode = N'GENERAL');

UPDATE dbo.ReviewCorrections SET OriginalAspectID = @FoodId WHERE OriginalAspectID IN (SELECT AspectID FROM dbo.AspectCategories WHERE AspectCode IN (N'FOOD_QUALITY', N'FOOD_PORTION'));
UPDATE dbo.ReviewCorrections SET OriginalAspectID = @AmbId  WHERE OriginalAspectID IN (SELECT AspectID FROM dbo.AspectCategories WHERE AspectCode = N'AMBIENCE');
UPDATE dbo.ReviewCorrections SET OriginalAspectID = @OvrId  WHERE OriginalAspectID IN (SELECT AspectID FROM dbo.AspectCategories WHERE AspectCode = N'GENERAL');
UPDATE dbo.ReviewCorrections SET NewAspectID = @FoodId WHERE NewAspectID IN (SELECT AspectID FROM dbo.AspectCategories WHERE AspectCode IN (N'FOOD_QUALITY', N'FOOD_PORTION'));
UPDATE dbo.ReviewCorrections SET NewAspectID = @AmbId  WHERE NewAspectID IN (SELECT AspectID FROM dbo.AspectCategories WHERE AspectCode = N'AMBIENCE');
UPDATE dbo.ReviewCorrections SET NewAspectID = @OvrId  WHERE NewAspectID IN (SELECT AspectID FROM dbo.AspectCategories WHERE AspectCode = N'GENERAL');

-- Xóa 4 mã tạm cũ sau khi đã di chuyển sạch khóa ngoại
DELETE FROM dbo.AspectCategories WHERE AspectCode IN (N'FOOD_QUALITY', N'FOOD_PORTION', N'AMBIENCE', N'GENERAL');
GO

SELECT AspectID, AspectCode, AspectName, DisplayOrder, IsActive FROM dbo.AspectCategories ORDER BY DisplayOrder;
GO
