using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RestaurantAI.Api.Models;

public class Role
{
    [Key]
    public int RoleID { get; set; }
    [Required, MaxLength(50)]
    public string RoleCode { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string RoleName { get; set; } = string.Empty;
    [MaxLength(500)]
    public string? Description { get; set; }

    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
    public ICollection<User> Users { get; set; } = new List<User>();
}

public class Permission
{
    [Key]
    public int PermissionID { get; set; }
    [Required, MaxLength(100)]
    public string PermissionCode { get; set; } = string.Empty;
    [Required, MaxLength(150)]
    public string PermissionName { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string ModuleName { get; set; } = string.Empty;
    [MaxLength(500)]
    public string? Description { get; set; }

    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}

public class RolePermission
{
    public int RoleID { get; set; }
    public Role Role { get; set; } = null!;
    public int PermissionID { get; set; }
    public Permission Permission { get; set; } = null!;
}

public class User
{
    [Key]
    public int UserID { get; set; }
    [Required, MaxLength(100)]
    public string Username { get; set; } = string.Empty;
    [Required, MaxLength(255)]
    public string PasswordHash { get; set; } = string.Empty;
    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;
    [Required, MaxLength(150)]
    public string Email { get; set; } = string.Empty;
    public int RoleID { get; set; }
    public Role Role { get; set; } = null!;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public class Restaurant
{
    [Key]
    public int RestaurantID { get; set; }
    [Required, MaxLength(50)]
    public string Code { get; set; } = string.Empty;
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;
    [MaxLength(300)]
    public string? Address { get; set; }
    [MaxLength(30)]
    public string? Phone { get; set; }
    [MaxLength(100)]
    public string? Category { get; set; }
    [MaxLength(150)]
    public string? OpeningHours { get; set; }
    [MaxLength(1000)]
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();
}

public class MenuItem
{
    [Key]
    public int MenuItemID { get; set; }
    public int RestaurantID { get; set; }
    public Restaurant Restaurant { get; set; } = null!;
    [Required, MaxLength(40)]
    public string Code { get; set; } = string.Empty;
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string Category { get; set; } = string.Empty;
    [Column(TypeName = "decimal(12,0)")]
    public decimal Price { get; set; }
    [MaxLength(600)]
    public string? Description { get; set; }
    [MaxLength(300)]
    public string? ImageUrl { get; set; }
    public bool IsSignature { get; set; }
    public bool IsAvailable { get; set; } = true;
    public int DisplayOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public class DiningTable
{
    [Key]
    public int TableID { get; set; }
    public int RestaurantID { get; set; }
    public Restaurant Restaurant { get; set; } = null!;
    [Required, MaxLength(30)]
    public string TableCode { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string TableName { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string AreaName { get; set; } = string.Empty;
    public int Capacity { get; set; } = 4;
    [Required, MaxLength(30)]
    public string Status { get; set; } = "Available";
    [MaxLength(300)]
    public string? Note { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public class Order
{
    [Key]
    public int OrderID { get; set; }
    [Required, MaxLength(40)]
    public string OrderCode { get; set; } = string.Empty;
    public int RestaurantID { get; set; }
    public Restaurant Restaurant { get; set; } = null!;
    public int? TableID { get; set; }
    public DiningTable? Table { get; set; }
    public int? CustomerID { get; set; }
    public User? Customer { get; set; }
    [MaxLength(150)]
    public string? CustomerName { get; set; }
    [Required, MaxLength(20)]
    public string OrderType { get; set; } = "DineIn";
    [Required, MaxLength(30)]
    public string Status { get; set; } = "Pending";
    [Column(TypeName = "decimal(14,0)")]
    public decimal TotalAmount { get; set; }
    [MaxLength(500)]
    public string? Note { get; set; }
    public int? CreatedBy { get; set; }
    public User? CreatedByUser { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}

public class OrderItem
{
    [Key]
    public int OrderItemID { get; set; }
    public int OrderID { get; set; }
    public Order Order { get; set; } = null!;
    public int MenuItemID { get; set; }
    public MenuItem MenuItem { get; set; } = null!;
    public int Quantity { get; set; } = 1;
    [Column(TypeName = "decimal(12,0)")]
    public decimal UnitPrice { get; set; }
    [Column(TypeName = "decimal(14,0)")]
    public decimal LineTotal { get; set; }
    [MaxLength(300)]
    public string? Note { get; set; }
}

public class AspectCategory
{
    [Key]
    public int AspectID { get; set; }
    [Required, MaxLength(80)]
    public string AspectCode { get; set; } = string.Empty;
    [Required, MaxLength(150)]
    public string AspectName { get; set; } = string.Empty;
    [MaxLength(500)]
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class SystemSetting
{
    [Key, MaxLength(100)]
    public string SettingKey { get; set; } = string.Empty;
    [Required, MaxLength(500)]
    public string SettingValue { get; set; } = string.Empty;
    [MaxLength(500)]
    public string? Description { get; set; }
    public int? UpdatedBy { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class ImportBatch
{
    [Key]
    public int ImportBatchID { get; set; }
    [Required, MaxLength(255)]
    public string FileName { get; set; } = string.Empty;
    [Required, MaxLength(30)]
    public string DataOrigin { get; set; } = "Operational";
    public int TotalRows { get; set; }
    public int SuccessRows { get; set; }
    public int DuplicateRows { get; set; }
    public int FailedRows { get; set; }
    public int ImportedBy { get; set; }
    public DateTime ImportedAt { get; set; } = DateTime.UtcNow;
}

public class Review
{
    [Key]
    public int ReviewID { get; set; }
    public int RestaurantID { get; set; }
    public Restaurant Restaurant { get; set; } = null!;
    [Required]
    public string ReviewText { get; set; } = string.Empty;
    [Required]
    public string NormalizedText { get; set; } = string.Empty;
    [Required, MaxLength(64)]
    public string ContentHash { get; set; } = string.Empty;
    public DateTime ReviewDate { get; set; } = DateTime.UtcNow;
    [Required, MaxLength(30)]
    public string DataOrigin { get; set; } = "Operational";
    [Required, MaxLength(80)]
    public string Source { get; set; } = "Manual";
    [MaxLength(150)]
    public string? ExternalReviewKey { get; set; }
    public int? ImportBatchID { get; set; }
    public int? Rating { get; set; }
    public int ContentVersion { get; set; } = 1;
    [Required, MaxLength(20)]
    public string RecordStatus { get; set; } = "Active";
    [Required, MaxLength(30)]
    public string AnalysisStatus { get; set; } = "NotAnalyzed";
    [Required, MaxLength(30)]
    public string ReviewStatus { get; set; } = "NotApplicable";
    public int? OfficialAnalysisID { get; set; }
    public AIAnalysis? OfficialAnalysis { get; set; }
    public int? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? ContentEditedAt { get; set; }

    public ICollection<AIAnalysis> Analyses { get; set; } = new List<AIAnalysis>();
    public ICollection<ReviewReply> Replies { get; set; } = new List<ReviewReply>();
}

public class ReviewReply
{
    [Key]
    public int ReplyID { get; set; }
    public int ReviewID { get; set; }
    public Review Review { get; set; } = null!;
    [Required, MaxLength(2000)]
    public string ReplyText { get; set; } = string.Empty;
    public int RepliedBy { get; set; }
    public User RepliedByUser { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public class AIAnalysis
{
    [Key]
    public int AnalysisID { get; set; }
    public int ReviewID { get; set; }
    public Review Review { get; set; } = null!;
    [Required, MaxLength(20)]
    public string Method { get; set; } = "Baseline";
    [Required, MaxLength(100)]
    public string ModelVersion { get; set; } = string.Empty;
    [MaxLength(100)]
    public string? PromptVersion { get; set; }
    public int ReviewContentVersion { get; set; } = 1;
    [Required, MaxLength(30)]
    public string Status { get; set; } = "Pending";
    public bool IsOfficial { get; set; }
    public bool IsOutdated { get; set; }
    public int SentenceCount { get; set; }
    public string? SentencesJson { get; set; }
    public int? LatencyMs { get; set; }
    [Column(TypeName = "decimal(12,6)")]
    public decimal? EstimatedCost { get; set; }
    public string? RawResponse { get; set; }
    [MaxLength(1000)]
    public string? ErrorMessage { get; set; }
    public int? CreatedBy { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }

    public ICollection<AIAnalysisItem> Items { get; set; } = new List<AIAnalysisItem>();
    public ICollection<EffectiveAnalysisLabel> EffectiveLabels { get; set; } = new List<EffectiveAnalysisLabel>();
    public ICollection<ReviewCorrection> Corrections { get; set; } = new List<ReviewCorrection>();
}

public class AIAnalysisItem
{
    [Key]
    public int AnalysisItemID { get; set; }
    public int AnalysisID { get; set; }
    public AIAnalysis Analysis { get; set; } = null!;
    public int SentenceIndex { get; set; }
    [MaxLength(1000)]
    public string? SentenceText { get; set; }
    public int AspectID { get; set; }
    public AspectCategory Aspect { get; set; } = null!;
    [Required, MaxLength(20)]
    public string SentimentCode { get; set; } = "Neutral";
    [Column(TypeName = "decimal(5,4)")]
    public decimal? Confidence { get; set; }
    [MaxLength(500)]
    public string? EvidenceText { get; set; }
}

public class EffectiveAnalysisLabel
{
    [Key]
    public int EffectiveLabelID { get; set; }
    public int AnalysisID { get; set; }
    public AIAnalysis Analysis { get; set; } = null!;
    public int? SourceAnalysisItemID { get; set; }
    public int AspectID { get; set; }
    public AspectCategory Aspect { get; set; } = null!;
    [Required, MaxLength(20)]
    public string SentimentCode { get; set; } = "Neutral";
    [Required, MaxLength(30)]
    public string OriginType { get; set; } = "AIOriginal";
    public bool IsRemoved { get; set; }
    [MaxLength(500)]
    public string? EvidenceText { get; set; }
    public int? LastUpdatedBy { get; set; }
    public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;
}

public class ReviewCorrection
{
    [Key]
    public int CorrectionID { get; set; }
    public int AnalysisID { get; set; }
    public AIAnalysis Analysis { get; set; } = null!;
    public int? EffectiveLabelID { get; set; }
    [Required, MaxLength(30)]
    public string ActionType { get; set; } = "Confirm";
    public int? OriginalAspectID { get; set; }
    [MaxLength(20)]
    public string? OriginalSentimentCode { get; set; }
    public int? NewAspectID { get; set; }
    [MaxLength(20)]
    public string? NewSentimentCode { get; set; }
    [MaxLength(500)]
    public string? Note { get; set; }
    public int CorrectedBy { get; set; }
    public User CorrectedByUser { get; set; } = null!;
    public DateTime CorrectedAt { get; set; } = DateTime.UtcNow;
}

public class ModelExperiment
{
    [Key]
    public int ExperimentID { get; set; }
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;
    [Required, MaxLength(20)]
    public string Method { get; set; } = "Baseline";
    [Required, MaxLength(100)]
    public string ModelVersion { get; set; } = string.Empty;
    [MaxLength(100)]
    public string? PromptVersion { get; set; }
    [Required, MaxLength(100)]
    public string DatasetVersion { get; set; } = string.Empty;
    [Required, MaxLength(50)]
    public string SplitName { get; set; } = "test";
    public int SampleCount { get; set; }
    public string? ParametersJson { get; set; }
    [Required]
    public string MetricsJson { get; set; } = "{}";
    [Column(TypeName = "decimal(10,2)")]
    public decimal? AvgLatencyMs { get; set; }
    [Column(TypeName = "decimal(6,4)")]
    public decimal? ErrorRate { get; set; }
    [Column(TypeName = "decimal(12,6)")]
    public decimal? TotalApiCost { get; set; }
    [MaxLength(1000)]
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ExperimentPrediction> Predictions { get; set; } = new List<ExperimentPrediction>();
}

public class ExperimentPrediction
{
    [Key]
    public int PredictionID { get; set; }
    public int ExperimentID { get; set; }
    public ModelExperiment Experiment { get; set; } = null!;
    [Required, MaxLength(100)]
    public string SampleKey { get; set; } = string.Empty;
    [Required]
    public string ReviewText { get; set; } = string.Empty;
    [Required]
    public string TrueLabelsJson { get; set; } = "[]";
    [Required]
    public string PredictedLabelsJson { get; set; } = "[]";
    public bool IsAspectExactMatch { get; set; }
    public bool IsFullExactMatch { get; set; }
    public int? LatencyMs { get; set; }
    [MaxLength(500)]
    public string? ErrorMessage { get; set; }
}

public class ActivityLog
{
    [Key]
    public int LogID { get; set; }
    public int? UserID { get; set; }
    public User? User { get; set; }
    [Required, MaxLength(100)]
    public string Action { get; set; } = string.Empty;
    [Required, MaxLength(80)]
    public string EntityType { get; set; } = string.Empty;
    [MaxLength(80)]
    public string? EntityID { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Employee
{
    [Key]
    public int EmployeeID { get; set; }
    public int RestaurantID { get; set; }
    public Restaurant Restaurant { get; set; } = null!;
    [Required, MaxLength(30)]
    public string EmployeeCode { get; set; } = string.Empty;
    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string Position { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string Department { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string Shift { get; set; } = "Toàn thời gian";
    [MaxLength(30)]
    public string? Phone { get; set; }
    [MaxLength(150)]
    public string? Email { get; set; }
    public DateTime? HireDate { get; set; }
    [Required, MaxLength(30)]
    public string EmploymentStatus { get; set; } = "Active"; // Active | OnLeave | Inactive
    [MaxLength(500)]
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
