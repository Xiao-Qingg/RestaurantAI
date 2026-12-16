USE [RestaurantAIReviewDB];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Gỡ bỏ bảng UserRestaurants thừa (chỉ dùng cho đa chi nhánh; Thiết kế hệ thống chốt 1 nhà hàng duy nhất)
IF OBJECT_ID(N'dbo.UserRestaurants', N'U') IS NOT NULL
    DROP TABLE dbo.UserRestaurants;
GO

SELECT COUNT(*) AS CleanTableCount FROM sys.tables;
GO
