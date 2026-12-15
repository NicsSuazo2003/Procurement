namespace Drmc.Procurement.Application.Features.APP.DTO;

public class APPListDto
{
    public int APPId { get; set; }
    public int PlanningYearId { get; set; }
    public string APPReference { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string APPType { get; set; } = "Indicative";
    public int RevisionNo { get; set; }
    public decimal TotalEstimatedBudget { get; set; }
    public decimal TotalEPABudget { get; set; }
    public decimal TotalPSDBMCSEBudget { get; set; }
    public decimal TotalMOOE { get; set; }
    public decimal TotalCapitalOutlay { get; set; }
    public DateTime CreatedAt { get; set; }
    public int CategoryCount { get; set; }
    public int ItemCount { get; set; }
}

public class APPDetailDto
{
    public int APPId { get; set; }
    public int PlanningYearId { get; set; }
    public int CreatedBy { get; set; }
    public string APPReference { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string APPType { get; set; } = "Indicative";
    public string? RevisedReason { get; set; }
    public decimal TotalEstimatedBudget { get; set; }
    public decimal TotalEPABudget { get; set; }
    public decimal TotalPSDBMCSEBudget { get; set; }
    public decimal TotalCompetitiveBiddingBudget { get; set; }
    public decimal TotalAlternativeModesBudget { get; set; }
    public decimal TotalMOOE { get; set; }
    public decimal TotalCapitalOutlay { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? GppbSubmittedAt { get; set; }
    public DateTime? TransparencyPostedAt { get; set; }
    public string? PostingReference { get; set; }
    public int RevisionNo { get; set; }
    public int? PreparedByUserId { get; set; }
    public string? PreparedByName { get; set; }
    public string? PreparedByPosition { get; set; }
    public DateTime? PreparedAt { get; set; }
    public int? CAORecommendedByUserId { get; set; }
    public string? CAORecommendedByName { get; set; }
    public string? CAORecommendedByPosition { get; set; }
    public DateTime? CAORecommendedAt { get; set; }
    public int? RecommendedByUserId { get; set; }
    public string? RecommendedByName { get; set; }
    public string? RecommendedByPosition { get; set; }
    public DateTime? RecommendedAt { get; set; }
    public int? ApprovedByUserId { get; set; }
    public string? ApprovedByName { get; set; }
    public string? ApprovedByPosition { get; set; }
    public List<APPApprovalDto> Approvals { get; set; } = [];
    public List<APPDistributionDto> Distributions { get; set; } = [];
    public List<APPCategoryDto> Categories { get; set; } = [];
}

public class APPApprovalDto
{
    public int APPApprovalId { get; set; }
    public string ApprovalStage { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? Remarks { get; set; }
    public int ApprovedBy { get; set; }
    public DateTime ActedAt { get; set; }
}

public class APPDistributionDto
{
    public int APPDistributionId { get; set; }
    public string RecipientUnit { get; set; } = string.Empty;
    public DateTime DistributedAt { get; set; }
    public int DistributedBy { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
    public int? AcknowledgedBy { get; set; }
    public string? Remarks { get; set; }
}

public class APPRevisionRequest
{
    public string Reason { get; set; } = string.Empty;
}

public class APPDistributionRequest
{
    public string RecipientUnit { get; set; } = string.Empty;
    public string? Remarks { get; set; }
}

public class RecordAPPPostingRequest
{
    public DateTime? GppbSubmittedAt { get; set; }
    public DateTime? TransparencyPostedAt { get; set; }
    public string? PostingReference { get; set; }
}

public class APPCategoryDto
{
    public int APPCategoryId { get; set; }
    public int CategoryId { get; set; }
    public decimal TotalEstimatedBudget { get; set; }
    public List<APPItemDto> Items { get; set; } = [];
}

public class APPItemDto
{
    public int APPItemId { get; set; }
    public int? ItemId { get; set; }
    public string ItemCode { get; set; } = string.Empty;
    public string ItemDescription { get; set; } = string.Empty;
    public string? ItemType { get; set; }
    public string Unit { get; set; } = string.Empty;
    public string? Specifications { get; set; }
    public string? PAPCode { get; set; }
    public string? ObjectCode { get; set; }
    public string? ProcurementProjectName { get; set; }
    public string? GeneralDescription { get; set; }
    public string? EndUser { get; set; }
    public string? Classification { get; set; }
    public string? ModeOfProcurement { get; set; }
    public string? BidEvaluationCriteria { get; set; }
    public bool IsEarlyProcurementActivity { get; set; }
    public bool IsPSDBMCSE { get; set; }
    public bool IsUpdatedInRevision { get; set; }
    public bool? MarginalizedSectorConsideration { get; set; }
    public bool? GreenTechnicalSpecifications { get; set; }
    public string? TargetPRSubmissionDate { get; set; }
    public string? StartOfProcurementActivity { get; set; }
    public string? EndOfProcurementActivity { get; set; }
    public string? SourceOfFunds { get; set; }
    public decimal? MOOE { get; set; }
    public decimal? CapitalOutlay { get; set; }
    public decimal? MultiYearContractCost { get; set; }
    public decimal? LifeCycleCost { get; set; }
    public string? ProcurementStrategyTools { get; set; }
    public string? ProspectiveBidders { get; set; }
    public string? PotentialObservers { get; set; }
    public string? ProcurementAgent { get; set; }
    public string? CollaboratingEntities { get; set; }
    public string? Remarks { get; set; }
    public decimal TotalQuantity { get; set; }
    public decimal EstimatedUnitPrice { get; set; }
    public decimal EstimatedBudget { get; set; }
    public List<APPItemSourceDto> Sources { get; set; } = [];
}

public class APPItemSourceDto
{
    public int APPItemSourceId { get; set; }
    public int PPMPItemId { get; set; }
    public int PPMPId { get; set; }
    public string PPMPReference { get; set; } = string.Empty;
    public decimal ContributedQuantity { get; set; }
    public decimal ContributedBudget { get; set; }
}

public class GenerateAPPResultDto
{
    public int APPId { get; set; }
    public string APPReference { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string APPType { get; set; } = "Indicative";
    public int IncludedPPMPCount { get; set; }
    public int CategoryCount { get; set; }
    public int ItemCount { get; set; }
    public decimal TotalEstimatedBudget { get; set; }
}

public class UpdateAPPItemRequest
{
    public string? PAPCode { get; set; }
    public string? ObjectCode { get; set; }
    public string? ProcurementProjectName { get; set; }
    public string? GeneralDescription { get; set; }
    public string? Classification { get; set; }
    public string? ModeOfProcurement { get; set; }
    public string? BidEvaluationCriteria { get; set; }
    public bool IsEarlyProcurementActivity { get; set; }
    public bool IsPSDBMCSE { get; set; }
    public bool? MarginalizedSectorConsideration { get; set; }
    public bool? GreenTechnicalSpecifications { get; set; }
    public string? TargetPRSubmissionDate { get; set; }
    public string? StartOfProcurementActivity { get; set; }
    public string? EndOfProcurementActivity { get; set; }
    public string? SourceOfFunds { get; set; }
    public decimal? MOOE { get; set; }
    public decimal? CapitalOutlay { get; set; }
    public decimal? MultiYearContractCost { get; set; }
    public decimal? LifeCycleCost { get; set; }
    public string? ProcurementStrategyTools { get; set; }
    public string? ProspectiveBidders { get; set; }
    public string? PotentialObservers { get; set; }
    public string? ProcurementAgent { get; set; }
    public string? CollaboratingEntities { get; set; }
    public string? Remarks { get; set; }
}