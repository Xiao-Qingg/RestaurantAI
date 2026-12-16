USE [RestaurantAIReviewDB];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Thêm cột chấm điểm sao (1..5) cho bảng Reviews
IF COL_LENGTH(N'dbo.Reviews', N'Rating') IS NULL
BEGIN
    ALTER TABLE dbo.Reviews ADD Rating INT NULL;
    ALTER TABLE dbo.Reviews ADD CONSTRAINT CK_Reviews_Rating CHECK (Rating IS NULL OR (Rating BETWEEN 1 AND 5));
END
GO

-- Gán điểm sao mẫu cho các đánh giá Operational chưa có sao
UPDATE dbo.Reviews
SET Rating = CASE
    WHEN ReviewText LIKE N'%rất ngon%' OR ReviewText LIKE N'%tuyệt vời%' OR ReviewText LIKE N'%hợp lý%' THEN 5
    WHEN ReviewText LIKE N'%tuy nhiên%' OR ReviewText LIKE N'%hơi chật%' THEN 4
    WHEN ReviewText LIKE N'%bình thường%' THEN 3
    WHEN ReviewText LIKE N'%thất vọng%' OR ReviewText LIKE N'%nguội%' THEN 2
    ELSE 4
END
WHERE Rating IS NULL AND DataOrigin = N'Operational';
GO

-- 2. Tạo bảng ReviewReplies lưu phản hồi chính thức từ nhà hàng (Manager/Admin)
IF OBJECT_ID(N'dbo.ReviewReplies', N'U') IS NULL
CREATE TABLE dbo.ReviewReplies (
    ReplyID     INT IDENTITY(1,1) PRIMARY KEY,
    ReviewID    INT NOT NULL,
    ReplyText   NVARCHAR(2000) NOT NULL,
    RepliedBy   INT NOT NULL,
    CreatedAt   DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt   DATETIME2 NULL,
    CONSTRAINT FK_ReviewReplies_Reviews FOREIGN KEY (ReviewID) REFERENCES dbo.Reviews(ReviewID) ON DELETE CASCADE,
    CONSTRAINT FK_ReviewReplies_Users FOREIGN KEY (RepliedBy) REFERENCES dbo.Users(UserID)
);
GO

CREATE INDEX IX_ReviewReplies_ReviewID ON dbo.ReviewReplies (ReviewID, CreatedAt DESC);
GO

-- Seed 2 phản hồi mẫu từ Quản lý nhà hàng nếu chưa có
DECLARE @MgrId INT = (SELECT TOP 1 UserID FROM dbo.Users WHERE Username = N'manager1');
DECLARE @Rev1 INT = (SELECT TOP 1 ReviewID FROM dbo.Reviews WHERE DataOrigin = N'Operational' AND RecordStatus = N'Active' ORDER BY ReviewID ASC);
DECLARE @RevLast INT = (SELECT TOP 1 ReviewID FROM dbo.Reviews WHERE Source = N'WebCustomer' AND RecordStatus = N'Active' ORDER BY ReviewID DESC);

IF @MgrId IS NOT NULL AND @Rev1 IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.ReviewReplies WHERE ReviewID = @Rev1)
    INSERT INTO dbo.ReviewReplies (ReviewID, ReplyText, RepliedBy)
    VALUES (@Rev1, N'Nhà hàng Sen Việt chân thành cảm ơn lời khen của quý khách! Rất mong được tiếp tục đón tiếp quý khách trong những lần tới.', @MgrId);

IF @MgrId IS NOT NULL AND @RevLast IS NOT NULL AND @RevLast <> @Rev1 AND NOT EXISTS (SELECT 1 FROM dbo.ReviewReplies WHERE ReviewID = @RevLast)
    INSERT INTO dbo.ReviewReplies (ReviewID, ReplyText, RepliedBy)
    VALUES (@RevLast, N'Cảm ơn quý khách đã góp ý về khu vực gửi xe. Nhà hàng đang mở rộng bãi đỗ xe liền kề để phục vụ quý khách thuận tiện hơn!', @MgrId);
GO

SELECT COUNT(*) AS TotalReplies FROM dbo.ReviewReplies;
GO
