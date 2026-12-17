namespace Drmc.Procurement.Application.Features.PurchaseRequests.DTO;

public sealed class ApprovedAPPItemBalanceDto
{
    public int APPItemId { get; set; }
    public int APPId { get; set; }
    public string APPReference { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string StockNo { get; set; } = string.Empty;
    public string ItemDescription { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string? ModeOfProcurement { get; set; }
    public string? SourceOfFunds { get; set; }
    public decimal EstimatedUnitCost { get; set; }
    public decimal ApprovedQuantity { get; set; }
    public decimal RequestedQuantity { get; set; }
    public decimal RemainingQuantity { get; set; }
    public decimal ApprovedBudget { get; set; }
    public decimal RemainingBudget { get; set; }
}

public sealed class PurchaseRequestListDto
{
    public int PurchaseRequestId { get; set; }
    public string PRNumber { get; set; } = string.Empty;
    public int APPId { get; set; }
    public string APPReference { get; set; } = string.Empty;
    public string APPType { get; set; } = "Indicative";
    public int PlanningYearId { get; set; }
    public int PlanningYear { get; set; }
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public int? SectionId { get; set; }
    public string? SectionName { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? ALOBSNumber { get; set; }
    public DateTime? ALOBSDate { get; set; }
    public decimal TotalEstimatedCost { get; set; }
    public int ItemCount { get; set; }
    public string RequestedByName { get; set; } = string.Empty;
    public DateTime RequestedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
}

public sealed class PurchaseRequestItemDto
{
    public int PurchaseRequestItemId { get; set; }
    public int APPItemId { get; set; }
    public string StockNo { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string ItemDescription { get; set; } = string.Empty;
    public string? ModeOfProcurement { get; set; }
    public decimal Quantity { get; set; }
    public decimal EstimatedUnitCost { get; set; }
    public decimal EstimatedTotalCost { get; set; }
}

public sealed class PurchaseRequestDetailDto
{
    public int PurchaseRequestId { get; set; }
    public string PRNumber { get; set; } = string.Empty;
    public int APPId { get; set; }
    public string APPReference { get; set; } = string.Empty;
    public string APPType { get; set; } = "Indicative";
    public int? LinkedProjectId { get; set; }
    public string? LinkedProjectCode { get; set; }
    public int PlanningYearId { get; set; }
    public int PlanningYear { get; set; }
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public int? SectionId { get; set; }
    public string? SectionName { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? ReturnReason { get; set; }
    public decimal TotalEstimatedCost { get; set; }

    public int RequestedByUserId { get; set; }
    public string RequestedByName { get; set; } = string.Empty;
    public string? RequestedByPosition { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }

    public string? UnitHeadApprovedByName { get; set; }
    public string? UnitHeadApprovedByPosition { get; set; }
    public DateTime? UnitHeadApprovedAt { get; set; }

    public string? ALOBSNumber { get; set; }
    public DateTime? ALOBSDate { get; set; }
    public string? FundSource { get; set; }
    public string? ALOBSRemarks { get; set; }
    public string? ALOBSCertifiedByName { get; set; }
    public string? ALOBSCertifiedByPosition { get; set; }
    public DateTime? ALOBSCertifiedAt { get; set; }

    public string? ApprovedByName { get; set; }
    public string? ApprovedByPosition { get; set; }
    public DateTime? ApprovedAt { get; set; }

    public List<PurchaseRequestItemDto> Items { get; set; } = [];
}

public sealed class CreatePurchaseRequestRequest
{
    public int APPId { get; set; }
    public int? DepartmentId { get; set; }
    public int? SectionId { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public bool SubmitImmediately { get; set; }
    public List<CreatePurchaseRequestItemRequest> Items { get; set; } = [];
}

public sealed class CreatePurchaseRequestItemRequest
{
    public int APPItemId { get; set; }
    public decimal Quantity { get; set; }
}

public sealed class UpdatePurchaseRequestRequest
{
    public string Purpose { get; set; } = string.Empty;
    public List<CreatePurchaseRequestItemRequest> Items { get; set; } = [];
}

public sealed class CertifyALOBSRequest
{
    public string ALOBSNumber { get; set; } = string.Empty;
    public DateTime ALOBSDate { get; set; }
    public string FundSource { get; set; } = string.Empty;
    public string? Remarks { get; set; }
}

public sealed class ReturnPurchaseRequestRequest
{
    public string Reason { get; set; } = string.Empty;
}
