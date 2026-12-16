USE [RestaurantAIReviewDB];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Tách riêng danh mục Tráng miệng và Đồ uống & Trà cho thực đơn phong phú hơn
UPDATE dbo.MenuItems SET Category = N'Tráng miệng' WHERE Code IN (N'TM-01', N'TM-03');
UPDATE dbo.MenuItems SET Category = N'Đồ uống & Trà' WHERE Code = N'TM-02';

DECLARE @ResId INT = (SELECT TOP 1 RestaurantID FROM dbo.Restaurants ORDER BY RestaurantID ASC);

IF @ResId IS NOT NULL
BEGIN
    DECLARE @MoreItems TABLE (
        Code NVARCHAR(40), Name NVARCHAR(200), Category NVARCHAR(100),
        Price DECIMAL(12,0), Descr NVARCHAR(600), Img NVARCHAR(300),
        Sig BIT, Ord INT
    );

    INSERT INTO @MoreItems VALUES
    -- KHAI VỊ (+3 => tổng 7)
    (N'KV-05', N'Bánh Xèo Tôm Thịt Miền Tây',    N'Khai vị', 105000, N'Vỏ bánh tráng nghệ giòn rụm, nhân tôm đất, thịt ba chỉ, giá đỗ cuốn rau rừng chấm mắm chua ngọt.', N'/images/dish-banhxeo.jpg', 1, 19),
    (N'KV-06', N'Nem Nướng Nha Trang Cuốn Rau',  N'Khai vị', 120000, N'Nem nướng thơm lừng ăn kèm bánh tráng giòn, dưa chua, rau sống và nước chấm tương thịt béo ngậy.', N'/images/dish-chagio.jpg', 1, 20),
    (N'KV-07', N'Bò Bóp Thấu Khế Chua',          N'Khai vị', 135000, N'Thịt thăn bò mềm tái chanh trộn khế chua, chuối chát, hành tây và mè rang thơm bùi.', N'/images/dish-goingosen.jpg', 0, 21),

    -- MÓN CHÍNH & PHỞ (+5 => tổng 10)
    (N'MC-06', N'Bò Lúc Lắc Khoai Tây Chiên',    N'Món chính & Phở', 185000, N'Thăn nội bò cắt vuông áp chảo lửa lớn cùng ớt chuông, hành tây và sốt tiêu đen dùng kèm khoai tây.', N'/images/dish-boluclac.jpg', 1, 22),
    (N'MC-07', N'Cơm Tấm Sườn Bì Chả Trứng',     N'Món chính & Phở', 95000,  N'Sườn cốt lết nướng mật ong than hoa, bì thính, chả trứng hấp và nước mắm kẹo chuẩn vị Sài Gòn.', N'/images/dish-comtam.jpg', 1, 23),
    (N'MC-08', N'Mì Quảng Tôm Thịt Trứng Cút',   N'Món chính & Phở', 88000,  N'Sợi mì Quảng nghệ mềm dai, nước nhưn tôm thịt đậm đà dùng kèm bánh tráng nướng và rau sống.', N'/images/dish-bunbohue.jpg', 0, 24),
    (N'MC-09', N'Cao Lầu Hội An Đặc Biệt',       N'Món chính & Phở', 92000,  N'Sợi cao lầu giòn dẻo đặc trưng ăn cùng thịt xá xíu mềm thơm, tóp mỡ giòn và rau Trà Quế.', N'/images/dish-buncha.jpg', 0, 25),
    (N'MC-10', N'Sườn Non Rim Mặn Ngọt',         N'Món chính & Phở', 155000, N'Sườn non heo chọn lọc rim nước dừa tươi vàng óng, đậm đà đưa cơm cho bữa ăn gia đình.', N'/images/dish-ganuong.jpg', 0, 26),

    -- LẨU & HẢI SẢN (+5 => tổng 9)
    (N'LH-05', N'Lẩu Riêu Cua Bắp Bò Sườn Sụn',  N'Lẩu & Hải sản', 380000, N'Nước dùng riêu cua đồng thơm béo thanh ngọt, ăn kèm bắp bò hoa, sườn sụn và đậu phụ rán.', N'/images/dish-lau.jpg', 1, 27),
    (N'LH-06', N'Lẩu Thái Tomyum Hải Sản',       N'Lẩu & Hải sản', 365000, N'Vị chua cay nồng nàn lá chanh sả riềng cùng tôm sú, mực tươi, ngao và nấm kim châm.', N'/images/dish-lau.jpg', 0, 28),
    (N'LH-07', N'Mực Trứng Hấp Hành Gừng',       N'Lẩu & Hải sản', 210000, N'Mực trứng Phú Quốc tươi rói hấp gừng hành giữ nguyên vị ngọt tự nhiên, chấm mắm gừng cay.', N'/images/dish-tomnuong.jpg', 1, 29),
    (N'LH-08', N'Nghêu Hấp Sả Ớt Thơm Nồng',     N'Lẩu & Hải sản', 98000,  N'Nghêu trắng tươi sống hấp sả đập dập và ớt hiểm, nước dùng ngọt thanh nóng hổi.', N'/images/dish-tomnuong.jpg', 0, 30),
    (N'LH-09', N'Cá Lóc Nướng Trui Cuốn Bánh',   N'Lẩu & Hải sản', 240000, N'Cá lóc đồng nướng nguyên con thơm lừng phủ mỡ hành đậu phộng, cuốn bánh tráng rau sống mắm nêm.', N'/images/dish-comnieu.jpg', 1, 31),

    -- MÓN RAU & ĂN KÈM (+3 => tổng 5)
    (N'RA-03', N'Canh Chua Cá Lóc Nam Bộ',       N'Món rau & Ăn kèm', 145000, N'Nước canh me chua thanh với cá lóc tươi, bạc hà, đậu bắp, giá đỗ và rau om ngò gai thơm lừng.', N'/images/dish-lau.jpg', 1, 32),
    (N'RA-04', N'Cải Thìa Xào Nấm Đông Cô',      N'Món rau & Ăn kèm', 78000,  N'Cải thìa xanh mướt xào dầu hào nhẹ cùng nấm đông cô tươi giòn ngọt tự nhiên.', N'/images/dish-goingosen.jpg', 0, 33),
    (N'RA-05', N'Khổ Qua Rừng Xào Trứng',        N'Món rau & Ăn kèm', 72000,  N'Khổ qua thái mỏng xào trứng gà ta béo bùi, thanh mát cân bằng vị cho bữa cơm.', N'/images/dish-goingosen.jpg', 0, 34),

    -- TRÁNG MIỆNG (+2 => tổng 4)
    (N'TM-04', N'Chè Khúc Bạch Hạnh Nhân',       N'Tráng miệng', 55000, N'Khúc bạch phô mai mềm béo, vải tươi giòn ngọt, hạnh nhân lát rang thơm và nước đường phèn mát lạnh.', N'/images/dish-chesen.jpg', 1, 35),
    (N'TM-05', N'Xôi Xoài Nước Cốt Dừa',         N'Tráng miệng', 65000, N'Xôi nếp dẻo thơm nấu lá dứa dùng kèm xoài cát chín ngọt, nước cốt dừa sánh béo và mè rang.', N'/images/dish-chesen.jpg', 0, 36),

    -- ĐỒ UỐNG & TRÀ (+4 => tổng 5)
    (N'DU-01', N'Trà Đào Cam Sả Thanh Mát',      N'Đồ uống & Trà', 48000, N'Trà đen ủ lạnh hòa quyện đào miếng giòn, cam vàng tươi và sả thơm giải nhiệt.', N'/images/dish-trasen.jpg', 1, 37),
    (N'DU-02', N'Cà Phê Sữa Đá Phin Truyền Thống', N'Đồ uống & Trà', 42000, N'Cà phê rang mộc pha phin đậm đà kết hợp sữa đặc thơm béo, chuẩn gu Việt Nam.', N'/images/dish-caphe.jpg', 1, 38),
    (N'DU-03', N'Nước Ép Ổi Hồng Nguyên Chất',   N'Đồ uống & Trà', 45000, N'Ép lạnh 100% từ ổi hồng tươi chín cây, giàu vitamin, không đường tinh luyện.', N'/images/dish-trasen.jpg', 0, 39),
    (N'DU-04', N'Sinh Tố Bơ Sáp Đắk Lắk',        N'Đồ uống & Trà', 58000, N'Bơ sáp dẻo béo xay mịn cùng sữa tươi và chút dừa sấy giòn thơm ngậy.', N'/images/dish-trasen.jpg', 0, 40);

    INSERT INTO dbo.MenuItems (RestaurantID, Code, Name, Category, Price, Description, ImageUrl, IsSignature, IsAvailable, DisplayOrder)
    SELECT @ResId, i.Code, i.Name, i.Category, i.Price, i.Descr, i.Img, i.Sig, 1, i.Ord
    FROM @MoreItems i
    WHERE NOT EXISTS (SELECT 1 FROM dbo.MenuItems existing WHERE existing.Code = i.Code);
END
GO

SELECT Category, COUNT(*) AS DishCount FROM dbo.MenuItems GROUP BY Category ORDER BY DishCount DESC;
SELECT COUNT(*) AS TotalMenuItems FROM dbo.MenuItems;
GO
