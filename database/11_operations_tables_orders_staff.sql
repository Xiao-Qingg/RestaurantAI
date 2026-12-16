USE [RestaurantAIReviewDB];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Thêm giờ hoạt động (OpeningHours) vào bảng Restaurants
IF COL_LENGTH(N'dbo.Restaurants', N'OpeningHours') IS NULL
    ALTER TABLE dbo.Restaurants ADD OpeningHours NVARCHAR(150) NULL;
GO

UPDATE dbo.Restaurants SET OpeningHours = N'09:00 – 22:30 (Thứ 2 – Chủ Nhật)' WHERE OpeningHours IS NULL;
GO

-- 2. Thêm vai trò Staff (Nhân viên) & các quyền cho Bàn ăn, Đơn hàng, Khách hàng
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleCode = N'Staff')
    INSERT INTO dbo.Roles (RoleCode, RoleName, Description)
    VALUES (N'Staff', N'Nhân viên nhà hàng', N'Xem sơ đồ bàn ăn, tạo và xử lý trạng thái đơn hàng theo quyền được cấp.');

DECLARE @NewPerms TABLE (Code NVARCHAR(100), Name NVARCHAR(150), ModName NVARCHAR(100), Descr NVARCHAR(500));
INSERT INTO @NewPerms VALUES
(N'tables.manage',   N'Quản lý sơ đồ bàn ăn',           N'Bàn ăn',     N'Xem, thêm/sửa bàn và cập nhật trạng thái bàn (Trống/Đang phục vụ/Đã đặt/Đang dọn)'),
(N'orders.manage',   N'Quản lý và xử lý đơn hàng',      N'Đơn hàng',   N'Tạo đơn hàng, thêm/bớt món, cập nhật trạng thái chế biến và hoàn thành đơn'),
(N'customers.view',  N'Xem danh sách & lịch sử khách',  N'Khách hàng', N'Xem hồ sơ khách hàng, lịch sử đơn hàng và đánh giá đã gửi');

INSERT INTO dbo.Permissions (PermissionCode, PermissionName, ModuleName, Description)
SELECT p.Code, p.Name, p.ModName, p.Descr
FROM @NewPerms p
WHERE NOT EXISTS (SELECT 1 FROM dbo.Permissions existing WHERE existing.PermissionCode = p.Code);

DECLARE @AdminRoleID INT = (SELECT RoleID FROM dbo.Roles WHERE RoleCode = N'Admin');
DECLARE @ManagerRoleID INT = (SELECT RoleID FROM dbo.Roles WHERE RoleCode = N'Manager');
DECLARE @StaffRoleID INT = (SELECT RoleID FROM dbo.Roles WHERE RoleCode = N'Staff');

-- Admin & Manager: đủ 3 quyền mới
INSERT INTO dbo.RolePermissions (RoleID, PermissionID)
SELECT r.RoleID, p.PermissionID
FROM dbo.Roles r
CROSS JOIN dbo.Permissions p
WHERE r.RoleID IN (@AdminRoleID, @ManagerRoleID)
  AND p.PermissionCode IN (N'tables.manage', N'orders.manage', N'customers.view')
  AND NOT EXISTS (SELECT 1 FROM dbo.RolePermissions rp WHERE rp.RoleID = r.RoleID AND rp.PermissionID = p.PermissionID);

-- Staff: quyền xem thông tin nhà hàng, xử lý bàn ăn & đơn hàng
INSERT INTO dbo.RolePermissions (RoleID, PermissionID)
SELECT @StaffRoleID, p.PermissionID
FROM dbo.Permissions p
WHERE p.PermissionCode IN (N'restaurants.view', N'tables.manage', N'orders.manage', N'customers.view')
  AND NOT EXISTS (SELECT 1 FROM dbo.RolePermissions rp WHERE rp.RoleID = @StaffRoleID AND rp.PermissionID = p.PermissionID);
GO

-- 3. Bảng DiningTables (Module 3: Quản lý bàn ăn)
IF OBJECT_ID(N'dbo.DiningTables', N'U') IS NULL
CREATE TABLE dbo.DiningTables (
    TableID       INT IDENTITY(1,1) PRIMARY KEY,
    RestaurantID  INT NOT NULL,
    TableCode     NVARCHAR(30) NOT NULL UNIQUE,
    TableName     NVARCHAR(100) NOT NULL,
    AreaName      NVARCHAR(100) NOT NULL, -- Tầng 1 | Tầng 2 | Phòng VIP | Sân vườn
    Capacity      INT NOT NULL DEFAULT 4,
    Status        NVARCHAR(30) NOT NULL DEFAULT N'Available', -- Available | Occupied | Reserved | Cleaning
    Note          NVARCHAR(300) NULL,
    IsActive      BIT NOT NULL DEFAULT 1,
    CreatedAt     DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt     DATETIME2 NULL,
    CONSTRAINT FK_DiningTables_Restaurants FOREIGN KEY (RestaurantID) REFERENCES dbo.Restaurants(RestaurantID) ON DELETE CASCADE,
    CONSTRAINT CK_DiningTables_Status CHECK (Status IN (N'Available', N'Occupied', N'Reserved', N'Cleaning'))
);
GO

-- 4. Bảng Orders & OrderItems (Module 4: Quản lý đơn hàng)
IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
CREATE TABLE dbo.Orders (
    OrderID         INT IDENTITY(1,1) PRIMARY KEY,
    OrderCode       NVARCHAR(40) NOT NULL UNIQUE,
    RestaurantID    INT NOT NULL,
    TableID         INT NULL, -- NULL nếu mang về
    CustomerID      INT NULL, -- FK Users (Customer)
    CustomerName    NVARCHAR(150) NULL,
    OrderType       NVARCHAR(20) NOT NULL DEFAULT N'DineIn', -- DineIn | Takeaway
    Status          NVARCHAR(30) NOT NULL DEFAULT N'Pending', -- Pending | Preparing | Served | Completed | Cancelled
    TotalAmount     DECIMAL(14, 0) NOT NULL DEFAULT 0,
    Note            NVARCHAR(500) NULL,
    CreatedBy       INT NULL,
    CreatedAt       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt       DATETIME2 NULL,
    CompletedAt     DATETIME2 NULL,
    CONSTRAINT FK_Orders_Restaurants FOREIGN KEY (RestaurantID) REFERENCES dbo.Restaurants(RestaurantID),
    CONSTRAINT FK_Orders_DiningTables FOREIGN KEY (TableID) REFERENCES dbo.DiningTables(TableID),
    CONSTRAINT FK_Orders_Customer FOREIGN KEY (CustomerID) REFERENCES dbo.Users(UserID),
    CONSTRAINT FK_Orders_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES dbo.Users(UserID),
    CONSTRAINT CK_Orders_Type CHECK (OrderType IN (N'DineIn', N'Takeaway')),
    CONSTRAINT CK_Orders_Status CHECK (Status IN (N'Pending', N'Preparing', N'Served', N'Completed', N'Cancelled'))
);
GO

CREATE INDEX IX_Orders_Status_Date ON dbo.Orders (Status, CreatedAt DESC);
GO

IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NULL
CREATE TABLE dbo.OrderItems (
    OrderItemID   INT IDENTITY(1,1) PRIMARY KEY,
    OrderID       INT NOT NULL,
    MenuItemID    INT NOT NULL,
    Quantity      INT NOT NULL DEFAULT 1,
    UnitPrice     DECIMAL(12, 0) NOT NULL,
    LineTotal     DECIMAL(14, 0) NOT NULL,
    Note          NVARCHAR(300) NULL,
    CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderID) REFERENCES dbo.Orders(OrderID) ON DELETE CASCADE,
    CONSTRAINT FK_OrderItems_MenuItems FOREIGN KEY (MenuItemID) REFERENCES dbo.MenuItems(MenuItemID)
);
GO

-- 5. Seed 12 bàn ăn mẫu
DECLARE @ResId INT = (SELECT TOP 1 RestaurantID FROM dbo.Restaurants ORDER BY RestaurantID ASC);
IF @ResId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.DiningTables)
BEGIN
    INSERT INTO dbo.DiningTables (RestaurantID, TableCode, TableName, AreaName, Capacity, Status, Note) VALUES
    (@ResId, N'T-01', N'Bàn 01', N'Tầng 1 - Sảnh chính', 4, N'Occupied',  N'Gần cửa sổ'),
    (@ResId, N'T-02', N'Bàn 02', N'Tầng 1 - Sảnh chính', 4, N'Available', NULL),
    (@ResId, N'T-03', N'Bàn 03', N'Tầng 1 - Sảnh chính', 2, N'Available', N'Bàn đôi'),
    (@ResId, N'T-04', N'Bàn 04', N'Tầng 1 - Sảnh chính', 6, N'Reserved',  N'Khách đặt 18:30'),
    (@ResId, N'T-05', N'Bàn 05', N'Tầng 2 - Không gian mở', 4, N'Available', NULL),
    (@ResId, N'T-06', N'Bàn 06', N'Tầng 2 - Không gian mở', 6, N'Occupied',  N'Gia đình 5 người'),
    (@ResId, N'T-07', N'Bàn 07', N'Tầng 2 - Không gian mở', 4, N'Cleaning',  N'Vừa thanh toán'),
    (@ResId, N'T-08', N'Bàn 08', N'Tầng 2 - Không gian mở', 8, N'Available', NULL),
    (@ResId, N'VIP-01', N'Phòng VIP Hoa Sen', N'Phòng VIP', 10, N'Reserved', N'Tiệc đối tác 19:00'),
    (@ResId, N'VIP-02', N'Phòng VIP Tre Việt', N'Phòng VIP', 8, N'Available', N'Có màn hình chiếu'),
    (@ResId, N'SV-01', N'Bàn Sân Vườn 01', N'Sân vườn', 4, N'Available', N'Ngoài trời thoáng mát'),
    (@ResId, N'SV-02', N'Bàn Sân Vườn 02', N'Sân vườn', 6, N'Available', N'Gần hồ sen');
END
GO

-- 6. Seed 5 đơn hàng mẫu (3 đơn đã hoàn thành + 2 đơn đang phục vụ) để Dashboard có doanh thu thực tế
DECLARE @ResId2 INT = (SELECT TOP 1 RestaurantID FROM dbo.Restaurants ORDER BY RestaurantID ASC);
DECLARE @CustId INT = (SELECT TOP 1 UserID FROM dbo.Users WHERE Username = N'customer1');
DECLARE @MgrId  INT = (SELECT TOP 1 UserID FROM dbo.Users WHERE Username = N'manager1');
DECLARE @T1 INT = (SELECT TableID FROM dbo.DiningTables WHERE TableCode = N'T-01');
DECLARE @T2 INT = (SELECT TableID FROM dbo.DiningTables WHERE TableCode = N'T-02');
DECLARE @T6 INT = (SELECT TableID FROM dbo.DiningTables WHERE TableCode = N'T-06');
DECLARE @M_Pho INT = (SELECT MenuItemID FROM dbo.MenuItems WHERE Code = N'MC-01');
DECLARE @M_Com INT = (SELECT MenuItemID FROM dbo.MenuItems WHERE Code = N'MC-02');
DECLARE @M_Lau INT = (SELECT MenuItemID FROM dbo.MenuItems WHERE Code = N'LH-01');
DECLARE @M_Goi INT = (SELECT MenuItemID FROM dbo.MenuItems WHERE Code = N'KV-01');
DECLARE @M_Tra INT = (SELECT MenuItemID FROM dbo.MenuItems WHERE Code = N'TM-02');

IF @ResId2 IS NOT NULL AND @M_Pho IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Orders)
BEGIN
    DECLARE @Now DATETIME2 = SYSUTCDATETIME();

    INSERT INTO dbo.Orders (OrderCode, RestaurantID, TableID, CustomerID, CustomerName, OrderType, Status, TotalAmount, CreatedBy, CreatedAt, CompletedAt)
    VALUES (N'ORD-20261208-001', @ResId2, @T2, @CustId, N'Lê Thảo Vy', N'DineIn', N'Completed', 595000, @MgrId, DATEADD(DAY, -2, @Now), DATEADD(DAY, -2, @Now));
    DECLARE @O1 INT = SCOPE_IDENTITY();
    INSERT INTO dbo.OrderItems (OrderID, MenuItemID, Quantity, UnitPrice, LineTotal) VALUES
    (@O1, @M_Lau, 1, 360000, 360000), (@O1, @M_Goi, 2, 65000, 130000), (@O1, @M_Tra, 2, 55000, 110000);
    UPDATE dbo.Orders SET TotalAmount = 600000 WHERE OrderID = @O1;

    INSERT INTO dbo.Orders (OrderCode, RestaurantID, TableID, CustomerID, CustomerName, OrderType, Status, TotalAmount, CreatedBy, CreatedAt, CompletedAt)
    VALUES (N'ORD-20261209-002', @ResId2, @T2, @CustId, N'Lê Thảo Vy', N'DineIn', N'Completed', 315000, @MgrId, DATEADD(DAY, -1, @Now), DATEADD(DAY, -1, @Now));
    DECLARE @O2 INT = SCOPE_IDENTITY();
    INSERT INTO dbo.OrderItems (OrderID, MenuItemID, Quantity, UnitPrice, LineTotal) VALUES
    (@O2, @M_Pho, 2, 85000, 170000), (@O2, @M_Com, 1, 145000, 145000);

    INSERT INTO dbo.Orders (OrderCode, RestaurantID, TableID, CustomerID, CustomerName, OrderType, Status, TotalAmount, CreatedBy, CreatedAt, CompletedAt)
    VALUES (N'ORD-20261210-003', @ResId2, NULL, NULL, N'Khách vãng lai (Mang về)', N'Takeaway', N'Completed', 225000, @MgrId, DATEADD(HOUR, -3, @Now), DATEADD(HOUR, -2, @Now));
    DECLARE @O3 INT = SCOPE_IDENTITY();
    INSERT INTO dbo.OrderItems (OrderID, MenuItemID, Quantity, UnitPrice, LineTotal) VALUES
    (@O3, @M_Pho, 2, 85000, 170000), (@O3, @M_Tra, 1, 55000, 55000);

    INSERT INTO dbo.Orders (OrderCode, RestaurantID, TableID, CustomerID, CustomerName, OrderType, Status, TotalAmount, CreatedBy, CreatedAt)
    VALUES (N'ORD-20261210-004', @ResId2, @T1, @CustId, N'Lê Thảo Vy', N'DineIn', N'Preparing', 445000, @MgrId, DATEADD(MINUTE, -35, @Now));
    DECLARE @O4 INT = SCOPE_IDENTITY();
    INSERT INTO dbo.OrderItems (OrderID, MenuItemID, Quantity, UnitPrice, LineTotal) VALUES
    (@O4, @M_Lau, 1, 360000, 360000), (@O4, @M_Pho, 1, 85000, 85000);

    INSERT INTO dbo.Orders (OrderCode, RestaurantID, TableID, CustomerID, CustomerName, OrderType, Status, TotalAmount, CreatedBy, CreatedAt)
    VALUES (N'ORD-20261210-005', @ResId2, @T6, NULL, N'Bàn gia đình T-06', N'DineIn', N'Served', 515000, @MgrId, DATEADD(MINUTE, -20, @Now));
    DECLARE @O5 INT = SCOPE_IDENTITY();
    INSERT INTO dbo.OrderItems (OrderID, MenuItemID, Quantity, UnitPrice, LineTotal) VALUES
    (@O5, @M_Com, 2, 145000, 290000), (@O5, @M_Goi, 2, 65000, 130000), (@O5, @M_Pho, 1, 85000, 85000);
    UPDATE dbo.Orders SET TotalAmount = 505000 WHERE OrderID = @O5;
END
GO

SELECT RoleCode, RoleName FROM dbo.Roles ORDER BY RoleID;
SELECT COUNT(*) AS TableCount FROM dbo.DiningTables;
SELECT COUNT(*) AS OrderCount, SUM(CASE WHEN Status = N'Completed' THEN TotalAmount ELSE 0 END) AS CompletedRevenue FROM dbo.Orders;
GO
