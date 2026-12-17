namespace Drmc.Procurement.Application.Features.ProcurementExecution.DTO;

public class ReadyProjectForExecutionDto
{
    public int ProcurementProjectId { get; set; }
    public string ProjectCode { get; set; } = null!;
    public string ProjectTitle { get; set; } = null!;
    public int PlanningYear { get; set; }
    public string ModeOfProcurement { get; set; } = null!;
    public string ExecutionTrack { get; set; } = null!;
    public string FundSource { get; set; } = null!;
    public decimal ApprovedBudget { get; set; }
    public int FailedBiddingCount { get; set; }
    public List<string> LinkedPRNumbers { get; set; } = new();
}

public class ProcurementExecutionListDto
{
    public int ProcurementExecutionId { get; set; }
    public int ProcurementProjectId { get; set; }
    public string ProjectCode { get; set; } = null!;
    public string ProjectTitle { get; set; } = null!;
    public int PlanningYear { get; set; }
    public string ReferenceNumber { get; set; } = null!;
    public string ModeOfProcurement { get; set; } = null!;
    public string ExecutionTrack { get; set; } = null!;
    public int RoundNo { get; set; }
    public string Status { get; set; } = null!;
    public decimal ApprovedBudget { get; set; }
    public decimal? AwardedAmount { get; set; }
    public int BidCount { get; set; }
    public string? WinningSupplierName { get; set; }
    public string? PhilGEPSReferenceNo { get; set; }
    public string? NOANumber { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class SupplierBidDto
{
    public int SupplierBidId { get; set; }
    public string SupplierName { get; set; } = null!;
    public string? SupplierAddress { get; set; }
    public string? SupplierContact { get; set; }
    public string? PhilGEPSRegistrationNo { get; set; }
    public decimal QuotedAmount { get; set; }
    public int? DeliveryDays { get; set; }
    public bool ExceedsABC { get; set; }
    public bool IsEligibleAndCompliant { get; set; }
    public string? DisqualificationReason { get; set; }
    public bool IsLowestCalculatedResponsive { get; set; }
    public DateTime SubmittedAt { get; set; }
    public string? Remarks { get; set; }
}

public class ExecutionItemDto
{
    public string PRNumber { get; set; } = null!;
    public string StockNo { get; set; } = null!;
    public string Unit { get; set; } = null!;
    public string ItemDescription { get; set; } = null!;
    public decimal Quantity { get; set; }
    public decimal EstimatedUnitCost { get; set; }
    public decimal EstimatedTotalCost { get; set; }
}

public class ProcurementExecutionDetailDto
{
    public int ProcurementExecutionId { get; set; }
    public int ProcurementProjectId { get; set; }
    public string ProjectCode { get; set; } = null!;
    public string ProjectTitle { get; set; } = null!;
    public string ProjectClassification { get; set; } = null!;
    public int PlanningYear { get; set; }
    public string ModeOfProcurement { get; set; } = null!;
    public string ExecutionTrack { get; set; } = null!;
    public string FundSource { get; set; } = null!;
    public decimal ApprovedBudget { get; set; }
    public bool HasIndicativeAPP { get; set; }

    public string ReferenceNumber { get; set; } = null!;
    public int RoundNo { get; set; }
    public string Status { get; set; } = null!;

    // Posting / Solicitation
    public string? PhilGEPSReferenceNo { get; set; }
    public DateTime? PostingDate { get; set; }
    public DateTime? PreBidConferenceDate { get; set; }
    public DateTime? SubmissionDeadline { get; set; }
    public DateTime? OpeningDate { get; set; }
    public string? SolicitationNotes { get; set; }

    // Post-Qualification
    public int? SelectedSupplierBidId { get; set; }
    public DateTime? PostQualDate { get; set; }
    public bool? PostQualPassed { get; set; }
    public string? PostQualRemarks { get; set; }
    public string? PostQualByName { get; set; }

    // BAC Resolution
    public string? BACResolutionNumber { get; set; }
    public DateTime? BACResolutionDate { get; set; }
    public string? BACResolutionRemarks { get; set; }
    public string? BACRecommendedByName { get; set; }
    public DateTime? BACRecommendedAt { get; set; }

    // HoPE NOA
    public string? NOANumber { get; set; }
    public DateTime? NOADate { get; set; }
    public decimal? AwardedAmount { get; set; }
    public string? NOARemarks { get; set; }
    public string? AwardedByName { get; set; }
    public DateTime? AwardedAt { get; set; }

    public string CreatedByName { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public List<string> LinkedPRNumbers { get; set; } = new();
    public List<ExecutionItemDto> Items { get; set; } = new();
    public List<SupplierBidDto> SupplierBids { get; set; } = new();
}

public class StartProcurementExecutionRequest
{
    public int ProcurementProjectId { get; set; }
    public string? PhilGEPSReferenceNo { get; set; }
    public DateTime? PostingDate { get; set; }
    public DateTime? PreBidConferenceDate { get; set; }
    public DateTime? SubmissionDeadline { get; set; }
    public DateTime? OpeningDate { get; set; }
    public string? SolicitationNotes { get; set; }
}

public class AddSupplierBidRequest
{
    public string SupplierName { get; set; } = null!;
    public string? SupplierAddress { get; set; }
    public string? SupplierContact { get; set; }
    public string? PhilGEPSRegistrationNo { get; set; }
    public decimal QuotedAmount { get; set; }
    public int? DeliveryDays { get; set; }
    public bool IsEligibleAndCompliant { get; set; } = true;
    public string? DisqualificationReason { get; set; }
    public string? Remarks { get; set; }
}

public class RecordPostQualificationRequest
{
    public int SupplierBidId { get; set; }
    public DateTime PostQualDate { get; set; }
    public bool Passed { get; set; }
    public string? Remarks { get; set; }
}

public class ApproveBACResolutionRequest
{
    public string? BACResolutionNumber { get; set; }
    public DateTime ResolutionDate { get; set; }
    public string? Remarks { get; set; }
}

public class IssueNOARequest
{
    public string? NOANumber { get; set; }
    public DateTime NOADate { get; set; }
    public string? Remarks { get; set; }
}

public class DeclareExecutionFailedRequest
{
    public DateTime FailedDate { get; set; }
    public string Reason { get; set; } = null!;
}
