USE [RestaurantAIReviewDB];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.MenuItems', N'U') IS NULL
CREATE TABLE dbo.MenuItems (
    MenuItemID      INT IDENTITY(1,1) PRIMARY KEY,
    RestaurantID    INT NOT NULL,
    Code            NVARCHAR(40) NOT NULL UNIQUE,
    Name            NVARCHAR(200) NOT NULL,
    Category        NVARCHAR(100) NOT NULL,
    Price           DECIMAL(12, 0) NOT NULL,
    Description     NVARCHAR(600) NULL,
    ImageUrl        NVARCHAR(300) NULL,
    IsSignature     BIT NOT NULL DEFAULT 0,
    IsAvailable     BIT NOT NULL DEFAULT 1,
    DisplayOrder    INT NOT NULL DEFAULT 0,
    CreatedAt       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt       DATETIME2 NULL,
    CONSTRAINT FK_MenuItems_Restaurants FOREIGN KEY (RestaurantID) REFERENCES dbo.Restaurants(RestaurantID) ON DELETE CASCADE
);
GO

CREATE INDEX IX_MenuItems_Category ON dbo.MenuItems (Category, DisplayOrder);
GO

DECLARE @ResId INT = (SELECT TOP 1 RestaurantID FROM dbo.Restaurants ORDER BY RestaurantID ASC);

IF @ResId IS NOT NULL
BEGIN
    DECLARE @Items TABLE (
        Code NVARCHAR(40), Name NVARCHAR(200), Category NVARCHAR(100),
        Price DECIMAL(12,0), Descr NVARCHAR(600), Img NVARCHAR(300),
        Sig BIT, Ord INT
    );

    INSERT INTO @Items VALUES
    -- KHAI VỊ (4 món)
    (N'KV-01', N'Gỏi Cuốn Tôm Thịt Tươi',       N'Khai vị', 65000,  N'Tôm sú tươi luộc vừa chín cuốn bún, thịt ba chỉ, rau sống chấm tương đậu phộng đặc trưng.', N'/images/dish-goicuon.jpg', 1, 1),
    (N'KV-02', N'Chả Giò Hải Sản Giòn Rụm',      N'Khai vị', 95000,  N'Vỏ rế giòn rụm, nhân tôm cua nấm mèo đầy đặn ăn kèm rau thơm và nước mắm chua ngọt.', N'/images/dish-chagio.jpg', 1, 2),
    (N'KV-03', N'Gỏi Ngó Sen Tôm Thịt',          N'Khai vị', 115000, N'Ngó sen giòn sần sật trộn tôm tươi, thịt ba chỉ, đậu phộng rang và bánh phồng tôm.', N'/images/dish-goingosen.jpg', 1, 3),
    (N'KV-04', N'Nộm Hoa Chuối Tai Heo',         N'Khai vị', 85000,  N'Hoa chuối bào mảnh giòn mát trộn tai heo luộc, rau thơm và nước sốt chua ngọt thanh vị.', N'/images/dish-goingosen.jpg', 0, 4),

    -- MÓN CHÍNH & PHỞ (5 món)
    (N'MC-01', N'Phở Bò Đặc Biệt Sen Việt',      N'Món chính & Phở', 85000,  N'Nước dùng ninh xương ống 12 giờ, thịt bò tái nạm gầu mềm ngọt dùng kèm rau thơm tươi.', N'/images/dish-pho.jpg', 1, 5),
    (N'MC-02', N'Cơm Niêu Cá Kho Tộ',            N'Món chính & Phở', 145000, N'Cá lóc đồng kho tiêu đậm đà trong tộ đất dùng kèm cơm niêu cháy giòn thơm lừng.', N'/images/dish-comnieu.jpg', 1, 6),
    (N'MC-03', N'Bún Chả Hà Nội Than Hoa',       N'Món chính & Phở', 95000,  N'Thịt ba chỉ và chả viên nướng than hoa thơm nức, nước chấm đu đủ xanh chuẩn vị Bắc.', N'/images/dish-buncha.jpg', 1, 7),
    (N'MC-04', N'Bún Bò Huế Hoàng Cung',         N'Món chính & Phở', 90000,  N'Nước dùng sả ớt mắm ruốc Huế đậm đà với bắp bò, giò heo và chả cua thơm béo.', N'/images/dish-bunbohue.jpg', 1, 8),
    (N'MC-05', N'Gà Nướng Lá Chanh Mật Ong',     N'Món chính & Phở', 245000, N'Gà ta thả vườn ướp mật ong rừng và lá chanh nướng vàng ruộm, da giòn thịt mềm mọng.', N'/images/dish-ganuong.jpg', 1, 9),

    -- LẨU & HẢI SẢN (4 món)
    (N'LH-01', N'Lẩu Hải Sản Chua Cay',          N'Lẩu & Hải sản', 360000, N'Tôm sú, mực ống, nghêu tươi sống cùng nước lẩu chua cay thanh ngọt, khẩu phần 3–4 người.', N'/images/dish-lau.jpg', 1, 10),
    (N'LH-02', N'Tôm Sú Nướng Muối Ớt',          N'Lẩu & Hải sản', 220000, N'Tôm sú cỡ lớn ướp muối ớt xanh nướng trên bếp than hồng, chấm muối tiêu chanh ớt.', N'/images/dish-tomnuong.jpg', 1, 11),
    (N'LH-03', N'Lẩu Gà Lá É Phú Yên',           N'Lẩu & Hải sản', 320000, N'Gà ta nấu cùng lá é tươi thơm nồng, măng tươi giòn ngọt và ớt xiêm xanh ấm vị.', N'/images/dish-lau.jpg', 0, 12),
    (N'LH-04', N'Cá Chẽm Hấp Xì Dầu Hồng Kông',  N'Lẩu & Hải sản', 295000, N'Cá chẽm tươi hấp nguyên con với gừng sợi, hành lá và nước tương Hồng Kông thượng hạng.', N'/images/dish-comnieu.jpg', 0, 13),

    -- MÓN RAU & ĂN KÈM (2 món)
    (N'RA-01', N'Rau Muống Xào Tỏi Lý Sơn',      N'Món rau & Ăn kèm', 65000, N'Rau muống non xào lửa lớn giữ trọn độ xanh giòn cùng tỏi Lý Sơn phi thơm vàng.', N'/images/dish-goingosen.jpg', 0, 14),
    (N'RA-02', N'Đậu Hũ Non Sốt Nấm Đông Cô',    N'Món rau & Ăn kèm', 95000, N'Đậu hũ non mềm mịn phủ sốt nấm đông cô và cải thìa thanh đạm bổ dưỡng.', N'/images/dish-comnieu.jpg', 0, 15),

    -- TRÁNG MIỆNG & ĐỒ UỐNG (3 món)
    (N'TM-01', N'Chè Sen Nhãn Nhục',             N'Tráng miệng & Đồ uống', 45000, N'Hạt sen Huế bùi thơm hầm mềm cùng nhãn nhục thanh mát, vị ngọt dịu nhẹ.', N'/images/dish-chesen.jpg', 1, 16),
    (N'TM-02', N'Trà Sen Vàng Kem Phô Mai',      N'Tráng miệng & Đồ uống', 55000, N'Trà ô long ướp hương sen thanh tao kết hợp hạt sen bùi và lớp kem phô mai mịn béo.', N'/images/dish-trasen.jpg', 1, 17),
    (N'TM-03', N'Bánh Flan Caramen Sữa Dừa',     N'Tráng miệng & Đồ uống', 40000, N'Bánh flan trứng gà mềm tan hòa quyện nước cốt dừa thơm béo và cà phê rang xay.', N'/images/dish-chesen.jpg', 0, 18);

    INSERT INTO dbo.MenuItems (RestaurantID, Code, Name, Category, Price, Description, ImageUrl, IsSignature, IsAvailable, DisplayOrder)
    SELECT @ResId, i.Code, i.Name, i.Category, i.Price, i.Descr, i.Img, i.Sig, 1, i.Ord
    FROM @Items i
    WHERE NOT EXISTS (SELECT 1 FROM dbo.MenuItems existing WHERE existing.Code = i.Code);
END
GO

SELECT Category, COUNT(*) AS DishCount FROM dbo.MenuItems GROUP BY Category ORDER BY DishCount DESC;
SELECT COUNT(*) AS TotalMenuItems FROM dbo.MenuItems;
GO
