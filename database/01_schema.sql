-- ============================================================================
-- HỆ THỐNG QUẢN LÝ NHÀ HÀNG TÍCH HỢP AI HỖ TRỢ PHÂN TÍCH ĐÁNH GIÁ CHẤT LƯỢNG DỊCH VỤ
-- Database Schema (SQL Server 2019/2022)
-- ============================================================================

IF DB_ID(N'RestaurantAIReviewDB') IS NULL
BEGIN
    CREATE DATABASE [RestaurantAIReviewDB];
END
GO

USE [RestaurantAIReviewDB];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- ============================================================================
-- MODULE 1: TÀI KHOẢN & PHÂN QUYỀN (RBAC + GÁN NHÀ HÀNG CHO MANAGER)
-- ============================================================================

IF OBJECT_ID(N'dbo.Roles', N'U') IS NULL
CREATE TABLE dbo.Roles (
    RoleID          INT IDENTITY(1,1) PRIMARY KEY,
    RoleCode        NVARCHAR(50) NOT NULL UNIQUE, -- 'Admin', 'Manager'
    RoleName        NVARCHAR(100) NOT NULL,
    Description     NVARCHAR(500) NULL
);
GO

IF OBJECT_ID(N'dbo.Permissions', N'U') IS NULL
CREATE TABLE dbo.Permissions (
    PermissionID    INT IDENTITY(1,1) PRIMARY KEY,
    PermissionCode  NVARCHAR(100) NOT NULL UNIQUE,
    PermissionName  NVARCHAR(150) NOT NULL,
    ModuleName      NVARCHAR(100) NOT NULL,
    Description     NVARCHAR(500) NULL
);
GO

IF OBJECT_ID(N'dbo.RolePermissions', N'U') IS NULL
CREATE TABLE dbo.RolePermissions (
    RoleID          INT NOT NULL,
    PermissionID    INT NOT NULL,
    CONSTRAINT PK_RolePermissions PRIMARY KEY (RoleID, PermissionID),
    CONSTRAINT FK_RolePermissions_Roles FOREIGN KEY (RoleID) REFERENCES dbo.Roles(RoleID) ON DELETE CASCADE,
    CONSTRAINT FK_RolePermissions_Permissions FOREIGN KEY (PermissionID) REFERENCES dbo.Permissions(PermissionID) ON DELETE CASCADE
);
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
CREATE TABLE dbo.Users (
    UserID          INT IDENTITY(1,1) PRIMARY KEY,
    Username        NVARCHAR(100) NOT NULL UNIQUE,
    PasswordHash    NVARCHAR(255) NOT NULL,
    FullName        NVARCHAR(150) NOT NULL,
    Email           NVARCHAR(150) NOT NULL UNIQUE,
    RoleID          INT NOT NULL,
    IsActive        BIT NOT NULL DEFAULT 1,
    CreatedAt       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt       DATETIME2 NULL,
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleID) REFERENCES dbo.Roles(RoleID)
);
GO

-- ============================================================================
-- MODULE 2: QUẢN LÝ THÔNG TIN NHÀ HÀNG (ĐA NHÀ HÀNG)
-- ============================================================================

IF OBJECT_ID(N'dbo.Restaurants', N'U') IS NULL
CREATE TABLE dbo.Restaurants (
    RestaurantID    INT IDENTITY(1,1) PRIMARY KEY,
    Code            NVARCHAR(50) NOT NULL UNIQUE,
    Name            NVARCHAR(200) NOT NULL,
    Address         NVARCHAR(300) NULL,
    Phone           NVARCHAR(30) NULL,
    Category        NVARCHAR(100) NULL,
    Description     NVARCHAR(1000) NULL,
    IsActive        BIT NOT NULL DEFAULT 1,
    CreatedAt       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt       DATETIME2 NULL
);
GO

IF OBJECT_ID(N'dbo.UserRestaurants', N'U') IS NULL
CREATE TABLE dbo.UserRestaurants (
    UserID          INT NOT NULL,
    RestaurantID    INT NOT NULL,
    AssignedAt      DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    AssignedBy      INT NULL,
    CONSTRAINT PK_UserRestaurants PRIMARY KEY (UserID, RestaurantID),
    CONSTRAINT FK_UserRestaurants_Users FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID) ON DELETE CASCADE,
    CONSTRAINT FK_UserRestaurants_Restaurants FOREIGN KEY (RestaurantID) REFERENCES dbo.Restaurants(RestaurantID) ON DELETE CASCADE,
    CONSTRAINT FK_UserRestaurants_AssignedBy FOREIGN KEY (AssignedBy) REFERENCES dbo.Users(UserID)
);
GO

-- ============================================================================
-- MODULE 8 (CỐT LÕI TAXONOMY): KHÍA CẠNH DỊCH VỤ & CẤU HÌNH HỆ THỐNG
-- (Nhãn cảm xúc cố định ở tầng nghiệp vụ: Negative, Neutral, Positive)
-- ============================================================================

IF OBJECT_ID(N'dbo.AspectCategories', N'U') IS NULL
CREATE TABLE dbo.AspectCategories (
    AspectID        INT IDENTITY(1,1) PRIMARY KEY,
    AspectCode      NVARCHAR(80) NOT NULL UNIQUE,
    AspectName      NVARCHAR(150) NOT NULL,
    Description     NVARCHAR(500) NULL,
    DisplayOrder    INT NOT NULL DEFAULT 0,
    IsActive        BIT NOT NULL DEFAULT 1
);
GO

IF OBJECT_ID(N'dbo.SystemSettings', N'U') IS NULL
CREATE TABLE dbo.SystemSettings (
    SettingKey      NVARCHAR(100) PRIMARY KEY,
    SettingValue    NVARCHAR(500) NOT NULL,
    Description     NVARCHAR(500) NULL,
    UpdatedBy       INT NULL,
    UpdatedAt       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_SystemSettings_Users FOREIGN KEY (UpdatedBy) REFERENCES dbo.Users(UserID)
);
GO

-- ============================================================================
-- MODULE 3: QUẢN LÝ ĐÁNH GIÁ KHÁCH HÀNG
-- ============================================================================

IF OBJECT_ID(N'dbo.ImportBatches', N'U') IS NULL
CREATE TABLE dbo.ImportBatches (
    ImportBatchID   INT IDENTITY(1,1) PRIMARY KEY,
    FileName        NVARCHAR(255) NOT NULL,
    DataOrigin      NVARCHAR(30) NOT NULL DEFAULT N'Operational', -- 'Operational' | 'ResearchDataset'
    TotalRows       INT NOT NULL DEFAULT 0,
    SuccessRows     INT NOT NULL DEFAULT 0,
    DuplicateRows   INT NOT NULL DEFAULT 0,
    FailedRows      INT NOT NULL DEFAULT 0,
    ImportedBy      INT NOT NULL,
    ImportedAt      DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_ImportBatches_Users FOREIGN KEY (ImportedBy) REFERENCES dbo.Users(UserID),
    CONSTRAINT CK_ImportBatches_DataOrigin CHECK (DataOrigin IN (N'Operational', N'ResearchDataset'))
);
GO

IF OBJECT_ID(N'dbo.Reviews', N'U') IS NULL
CREATE TABLE dbo.Reviews (
    ReviewID              INT IDENTITY(1,1) PRIMARY KEY,
    RestaurantID          INT NOT NULL,
    ReviewText            NVARCHAR(MAX) NOT NULL,
    NormalizedText        NVARCHAR(MAX) NOT NULL,
    ContentHash           CHAR(64) NOT NULL, -- SHA-256 hex of NormalizedText
    ReviewDate            DATETIME2 NOT NULL,
    DataOrigin            NVARCHAR(30) NOT NULL DEFAULT N'Operational', -- 'Operational' | 'ResearchDataset'
    Source                NVARCHAR(80) NOT NULL DEFAULT N'Manual',
    ExternalReviewKey     NVARCHAR(150) NULL,
    ImportBatchID         INT NULL,
    ContentVersion        INT NOT NULL DEFAULT 1,
    RecordStatus          NVARCHAR(20) NOT NULL DEFAULT N'Active', -- 'Active' | 'Hidden'
    AnalysisStatus        NVARCHAR(30) NOT NULL DEFAULT N'NotAnalyzed', -- 'NotAnalyzed' | 'Analyzing' | 'Analyzed' | 'AnalyzedEmpty' | 'NeedsReanalysis' | 'Failed'
    ReviewStatus          NVARCHAR(30) NOT NULL DEFAULT N'NotApplicable', -- 'NotApplicable' | 'PendingReview' | 'Confirmed' | 'Corrected'
    OfficialAnalysisID    INT NULL,
    CreatedBy             INT NULL,
    CreatedAt             DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt             DATETIME2 NULL,
    ContentEditedAt       DATETIME2 NULL,
    CONSTRAINT FK_Reviews_Restaurants FOREIGN KEY (RestaurantID) REFERENCES dbo.Restaurants(RestaurantID),
    CONSTRAINT FK_Reviews_ImportBatches FOREIGN KEY (ImportBatchID) REFERENCES dbo.ImportBatches(ImportBatchID),
    CONSTRAINT FK_Reviews_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES dbo.Users(UserID),
    CONSTRAINT CK_Reviews_DataOrigin CHECK (DataOrigin IN (N'Operational', N'ResearchDataset')),
    CONSTRAINT CK_Reviews_RecordStatus CHECK (RecordStatus IN (N'Active', N'Hidden')),
    CONSTRAINT CK_Reviews_AnalysisStatus CHECK (AnalysisStatus IN (N'NotAnalyzed', N'Analyzing', N'Analyzed', N'AnalyzedEmpty', N'NeedsReanalysis', N'Failed')),
    CONSTRAINT CK_Reviews_ReviewStatus CHECK (ReviewStatus IN (N'NotApplicable', N'PendingReview', N'Confirmed', N'Corrected'))
);
GO

CREATE INDEX IX_Reviews_Restaurant_Date ON dbo.Reviews (RestaurantID, ReviewDate DESC);
CREATE INDEX IX_Reviews_Dedup_Hash ON dbo.Reviews (RestaurantID, ContentHash, ReviewDate) WHERE RecordStatus = N'Active';
CREATE UNIQUE INDEX UX_Reviews_ExternalKey ON dbo.Reviews (RestaurantID, ExternalReviewKey)
    WHERE ExternalReviewKey IS NOT NULL AND RecordStatus = N'Active';
GO

-- ============================================================================
-- MODULE 4: PHÂN TÍCH ĐÁNH GIÁ BẰNG AI (TÁCH CÂU, KẾT QUẢ RỖNG, KẾT QUẢ CHÍNH THỨC)
-- ============================================================================

IF OBJECT_ID(N'dbo.AIAnalyses', N'U') IS NULL
CREATE TABLE dbo.AIAnalyses (
    AnalysisID            INT IDENTITY(1,1) PRIMARY KEY,
    ReviewID              INT NOT NULL,
    Method                NVARCHAR(20) NOT NULL, -- 'Baseline' | 'LLM'
    ModelVersion          NVARCHAR(100) NOT NULL,
    PromptVersion         NVARCHAR(100) NULL,
    ReviewContentVersion  INT NOT NULL DEFAULT 1,
    Status                NVARCHAR(30) NOT NULL, -- 'Pending' | 'Completed' | 'CompletedEmpty' | 'Failed'
    IsOfficial            BIT NOT NULL DEFAULT 0,
    IsOutdated            BIT NOT NULL DEFAULT 0,
    SentenceCount         INT NOT NULL DEFAULT 0,
    SentencesJson         NVARCHAR(MAX) NULL,
    LatencyMs             INT NULL,
    EstimatedCost         DECIMAL(12, 6) NULL,
    RawResponse           NVARCHAR(MAX) NULL,
    ErrorMessage          NVARCHAR(1000) NULL,
    CreatedBy             INT NULL,
    StartedAt             DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CompletedAt           DATETIME2 NULL,
    CONSTRAINT FK_AIAnalyses_Reviews FOREIGN KEY (ReviewID) REFERENCES dbo.Reviews(ReviewID) ON DELETE CASCADE,
    CONSTRAINT FK_AIAnalyses_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES dbo.Users(UserID),
    CONSTRAINT CK_AIAnalyses_Method CHECK (Method IN (N'Baseline', N'LLM')),
    CONSTRAINT CK_AIAnalyses_Status CHECK (Status IN (N'Pending', N'Completed', N'CompletedEmpty', N'Failed'))
);
GO

CREATE INDEX IX_AIAnalyses_ReviewID ON dbo.AIAnalyses (ReviewID, StartedAt DESC);
CREATE UNIQUE INDEX UX_AIAnalyses_OneOfficialPerReview ON dbo.AIAnalyses (ReviewID) WHERE IsOfficial = 1;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Reviews_OfficialAnalysis')
BEGIN
    ALTER TABLE dbo.Reviews
    ADD CONSTRAINT FK_Reviews_OfficialAnalysis
    FOREIGN KEY (OfficialAnalysisID) REFERENCES dbo.AIAnalyses(AnalysisID);
END
GO

-- Dự đoán gốc của AI (IMMUTABLE - không bao giờ bị ghi đè khi Manager hiệu chỉnh)
IF OBJECT_ID(N'dbo.AIAnalysisItems', N'U') IS NULL
CREATE TABLE dbo.AIAnalysisItems (
    AnalysisItemID  INT IDENTITY(1,1) PRIMARY KEY,
    AnalysisID      INT NOT NULL,
    SentenceIndex   INT NOT NULL DEFAULT 0,
    SentenceText    NVARCHAR(1000) NULL,
    AspectID        INT NOT NULL,
    SentimentCode   NVARCHAR(20) NOT NULL, -- 'Negative' | 'Neutral' | 'Positive'
    Confidence      DECIMAL(5, 4) NULL,
    EvidenceText    NVARCHAR(500) NULL,
    CONSTRAINT FK_AIAnalysisItems_Analyses FOREIGN KEY (AnalysisID) REFERENCES dbo.AIAnalyses(AnalysisID) ON DELETE CASCADE,
    CONSTRAINT FK_AIAnalysisItems_Aspects FOREIGN KEY (AspectID) REFERENCES dbo.AspectCategories(AspectID),
    CONSTRAINT CK_AIAnalysisItems_Sentiment CHECK (SentimentCode IN (N'Negative', N'Neutral', N'Positive'))
);
GO

CREATE INDEX IX_AIAnalysisItems_AnalysisID ON dbo.AIAnalysisItems (AnalysisID);
GO

-- ============================================================================
-- MODULE 5: KIỂM TRA & HIỆU CHỈNH KẾT QUẢ AI (NHÃN HIỆU LỰC + LỊCH SỬ HIỆU CHỈNH)
-- ============================================================================

-- Nhãn hiệu lực (Effective Labels) tách biệt hoàn toàn khỏi dự đoán gốc AIAnalysisItems
IF OBJECT_ID(N'dbo.EffectiveAnalysisLabels', N'U') IS NULL
CREATE TABLE dbo.EffectiveAnalysisLabels (
    EffectiveLabelID      INT IDENTITY(1,1) PRIMARY KEY,
    AnalysisID            INT NOT NULL,
    SourceAnalysisItemID  INT NULL, -- NULL nếu do Manager thêm mới
    AspectID              INT NOT NULL,
    SentimentCode         NVARCHAR(20) NOT NULL, -- 'Negative' | 'Neutral' | 'Positive'
    OriginType            NVARCHAR(30) NOT NULL DEFAULT N'AIOriginal', -- 'AIOriginal' | 'ManagerAdded' | 'ManagerModified'
    IsRemoved             BIT NOT NULL DEFAULT 0, -- 1 nếu Manager gỡ bỏ nhãn AI dự đoán thừa
    EvidenceText          NVARCHAR(500) NULL,
    LastUpdatedBy         INT NULL,
    LastUpdatedAt         DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_EffectiveLabels_Analyses FOREIGN KEY (AnalysisID) REFERENCES dbo.AIAnalyses(AnalysisID) ON DELETE CASCADE,
    CONSTRAINT FK_EffectiveLabels_SourceItem FOREIGN KEY (SourceAnalysisItemID) REFERENCES dbo.AIAnalysisItems(AnalysisItemID),
    CONSTRAINT FK_EffectiveLabels_Aspects FOREIGN KEY (AspectID) REFERENCES dbo.AspectCategories(AspectID),
    CONSTRAINT FK_EffectiveLabels_Users FOREIGN KEY (LastUpdatedBy) REFERENCES dbo.Users(UserID),
    CONSTRAINT CK_EffectiveLabels_Sentiment CHECK (SentimentCode IN (N'Negative', N'Neutral', N'Positive')),
    CONSTRAINT CK_EffectiveLabels_Origin CHECK (OriginType IN (N'AIOriginal', N'ManagerAdded', N'ManagerModified'))
);
GO

CREATE INDEX IX_EffectiveLabels_Analysis_Active ON dbo.EffectiveAnalysisLabels (AnalysisID, IsRemoved);
GO

-- Lịch sử mọi thao tác duyệt / hiệu chỉnh (Audit Trail)
IF OBJECT_ID(N'dbo.ReviewCorrections', N'U') IS NULL
CREATE TABLE dbo.ReviewCorrections (
    CorrectionID          INT IDENTITY(1,1) PRIMARY KEY,
    AnalysisID            INT NOT NULL,
    EffectiveLabelID      INT NULL,
    ActionType            NVARCHAR(30) NOT NULL, -- 'Confirm' | 'BulkConfirm' | 'AddLabel' | 'ModifyLabel' | 'RemoveLabel'
    OriginalAspectID      INT NULL,
    OriginalSentimentCode NVARCHAR(20) NULL,
    NewAspectID           INT NULL,
    NewSentimentCode      NVARCHAR(20) NULL,
    Note                  NVARCHAR(500) NULL,
    CorrectedBy           INT NOT NULL,
    CorrectedAt           DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_ReviewCorrections_Analyses FOREIGN KEY (AnalysisID) REFERENCES dbo.AIAnalyses(AnalysisID) ON DELETE CASCADE,
    CONSTRAINT FK_ReviewCorrections_EffectiveLabel FOREIGN KEY (EffectiveLabelID) REFERENCES dbo.EffectiveAnalysisLabels(EffectiveLabelID),
    CONSTRAINT FK_ReviewCorrections_OrigAspect FOREIGN KEY (OriginalAspectID) REFERENCES dbo.AspectCategories(AspectID),
    CONSTRAINT FK_ReviewCorrections_NewAspect FOREIGN KEY (NewAspectID) REFERENCES dbo.AspectCategories(AspectID),
    CONSTRAINT FK_ReviewCorrections_Users FOREIGN KEY (CorrectedBy) REFERENCES dbo.Users(UserID),
    CONSTRAINT CK_ReviewCorrections_Action CHECK (ActionType IN (N'Confirm', N'BulkConfirm', N'AddLabel', N'ModifyLabel', N'RemoveLabel'))
);
GO

CREATE INDEX IX_ReviewCorrections_AnalysisID ON dbo.ReviewCorrections (AnalysisID, CorrectedAt DESC);
GO

-- ============================================================================
-- MODULE 7: QUẢN LÝ MÔ HÌNH & THỬ NGHIỆM (CHỈ LƯU KẾT QUẢ & DỰ ĐOÁN TỪ CLI)
-- ============================================================================

IF OBJECT_ID(N'dbo.ModelExperiments', N'U') IS NULL
CREATE TABLE dbo.ModelExperiments (
    ExperimentID    INT IDENTITY(1,1) PRIMARY KEY,
    Name            NVARCHAR(200) NOT NULL,
    Method          NVARCHAR(20) NOT NULL, -- 'Baseline' | 'LLM'
    ModelVersion    NVARCHAR(100) NOT NULL,
    PromptVersion   NVARCHAR(100) NULL,
    DatasetVersion  NVARCHAR(100) NOT NULL,
    SplitName       NVARCHAR(50) NOT NULL DEFAULT N'test', -- 'validation' | 'test'
    SampleCount     INT NOT NULL DEFAULT 0,
    ParametersJson  NVARCHAR(MAX) NULL,
    MetricsJson     NVARCHAR(MAX) NOT NULL, -- Aspect Micro/Macro F1, Exact Match, Sentiment Acc/F1, Confusion Matrix
    AvgLatencyMs    DECIMAL(10, 2) NULL,
    ErrorRate       DECIMAL(6, 4) NULL,
    TotalApiCost    DECIMAL(12, 6) NULL,
    Notes           NVARCHAR(1000) NULL,
    CreatedAt       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT CK_ModelExperiments_Method CHECK (Method IN (N'Baseline', N'LLM'))
);
GO

-- Lưu dự đoán chi tiết từng mẫu thử nghiệm để đối chiếu & phân tích lỗi
IF OBJECT_ID(N'dbo.ExperimentPredictions', N'U') IS NULL
CREATE TABLE dbo.ExperimentPredictions (
    PredictionID          INT IDENTITY(1,1) PRIMARY KEY,
    ExperimentID          INT NOT NULL,
    SampleKey             NVARCHAR(100) NOT NULL,
    ReviewText            NVARCHAR(MAX) NOT NULL,
    TrueLabelsJson        NVARCHAR(MAX) NOT NULL,      -- [{"aspect": "FOOD", "sentiment": "Positive"}]
    PredictedLabelsJson   NVARCHAR(MAX) NOT NULL,      -- [{"aspect": "FOOD", "sentiment": "Positive"}]
    IsAspectExactMatch    BIT NOT NULL DEFAULT 0,
    IsFullExactMatch      BIT NOT NULL DEFAULT 0,
    LatencyMs             INT NULL,
    ErrorMessage          NVARCHAR(500) NULL,
    CONSTRAINT FK_ExperimentPredictions_Experiments FOREIGN KEY (ExperimentID) REFERENCES dbo.ModelExperiments(ExperimentID) ON DELETE CASCADE
);
GO

CREATE INDEX IX_ExperimentPredictions_ExperimentID ON dbo.ExperimentPredictions (ExperimentID);
GO

-- ============================================================================
-- MODULE 8: NHẬT KÝ HOẠT ĐỘNG
-- ============================================================================

IF OBJECT_ID(N'dbo.ActivityLogs', N'U') IS NULL
CREATE TABLE dbo.ActivityLogs (
    LogID           INT IDENTITY(1,1) PRIMARY KEY,
    UserID          INT NULL,
    Action          NVARCHAR(100) NOT NULL,
    EntityType      NVARCHAR(80) NOT NULL,
    EntityID        NVARCHAR(80) NULL,
    Details         NVARCHAR(MAX) NULL,
    CreatedAt       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_ActivityLogs_Users FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID)
);
GO

CREATE INDEX IX_ActivityLogs_CreatedAt ON dbo.ActivityLogs (CreatedAt DESC);
GO
