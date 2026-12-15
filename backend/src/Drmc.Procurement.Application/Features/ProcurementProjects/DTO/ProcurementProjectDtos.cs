namespace Drmc.Procurement.Application.Features.ProcurementProjects.DTO;

public class EligiblePurchaseRequestDto
{
    public int PurchaseRequestId { get; set; }
    public string PRNumber { get; set; } = null!;
    public int PlanningYearId { get; set; }
    public int PlanningYear { get; set; }
    public string APPReference { get; set; } = null!;
    public string DepartmentName { get; set; } = null!;
    public string? SectionName { get; set; }
    public string Purpose { get; set; } = null!;
    public string? ALOBSNumber { get; set; }
    public string? FundSource { get; set; }
    public decimal TotalEstimatedCost { get; set; }
    public int ItemCount { get; set; }
    public string? PrimaryModeOfProcurement { get; set; }
    public DateTime? ApprovedAt { get; set; }
}

public class ProcurementProjectListDto
{
    public int ProcurementProjectId { get; set; }
    public string ProjectCode { get; set; } = null!;
    public string ProjectTitle { get; set; } = null!;
    public string ProjectClassification { get; set; } = null!;
    public int PlanningYearId { get; set; }
    public int PlanningYear { get; set; }
    public string ModeOfProcurement { get; set; } = null!;
    public string ExecutionTrack { get; set; } = null!;
    public string FundSource { get; set; } = null!;
    public decimal ApprovedBudget { get; set; }
    public string Status { get; set; } = null!;
    public bool IsPreProcurementRequired { get; set; }
    public int FailedBiddingCount { get; set; }
    public int LinkedPRCount { get; set; }
    public List<string> LinkedPRNumbers { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class LinkedPurchaseRequestSummaryDto
{
    public int PurchaseRequestId { get; set; }
    public string PRNumber { get; set; } = null!;
    public string DepartmentName { get; set; } = null!;
    public string? SectionName { get; set; }
    public string Purpose { get; set; } = null!;
    public string? ALOBSNumber { get; set; }
    public string? FundSource { get; set; }
    public decimal TotalEstimatedCost { get; set; }
    public int ItemCount { get; set; }
}

public class ProjectConsolidatedItemDto
{
    public int PurchaseRequestItemId { get; set; }
    public string PRNumber { get; set; } = null!;
    public string StockNo { get; set; } = null!;
    public string Unit { get; set; } = null!;
    public string ItemDescription { get; set; } = null!;
    public string? ModeOfProcurement { get; set; }
    public decimal Quantity { get; set; }
    public decimal EstimatedUnitCost { get; set; }
    public decimal EstimatedTotalCost { get; set; }
}

public class ProcurementProjectDetailDto
{
    public int ProcurementProjectId { get; set; }
    public string ProjectCode { get; set; } = null!;
    public string ProjectTitle { get; set; } = null!;
    public string ProjectClassification { get; set; } = null!;
    public int PlanningYearId { get; set; }
    public int PlanningYear { get; set; }
    public string ModeOfProcurement { get; set; } = null!;
    public string ExecutionTrack { get; set; } = null!;
    public string FundSource { get; set; } = null!;
    public decimal ApprovedBudget { get; set; }
    public string Status { get; set; } = null!;
    public bool IsPreProcurementRequired { get; set; }
    public decimal PreProcurementThreshold { get; set; }

    // Pre-Procurement Conference
    public DateTime? PreProcConferenceDate { get; set; }
    public string? PreProcVenue { get; set; }
    public string? PreProcAttendees { get; set; }
    public bool PreProcSpecsConfirmed { get; set; }
    public bool PreProcABCVerified { get; set; }
    public bool PreProcBiddingDocsReady { get; set; }
    public bool PreProcScheduleConfirmed { get; set; }
    public string? PreProcNotes { get; set; }
    public string? PreProcOutcome { get; set; }
    public string? PreProcCompletedByName { get; set; }
    public DateTime? PreProcCompletedAt { get; set; }

    // Failed Bidding & Mandatory Review
    public int FailedBiddingCount { get; set; }
    public DateTime? LastFailedBiddingDate { get; set; }
    public string? LastFailedBiddingReason { get; set; }
    public DateTime? MandatoryReviewDate { get; set; }
    public string? MandatoryReviewFindings { get; set; }
    public string? MandatoryReviewAction { get; set; }
    public string? MandatoryReviewCompletedByName { get; set; }
    public DateTime? MandatoryReviewCompletedAt { get; set; }

    public string CreatedByName { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public List<LinkedPurchaseRequestSummaryDto> LinkedPurchaseRequests { get; set; } = new();
    public List<ProjectConsolidatedItemDto> Items { get; set; } = new();
}

public class CreateProcurementProjectRequest
{
    public string ProjectTitle { get; set; } = null!;
    public string ProjectClassification { get; set; } = "Goods";
    public string ModeOfProcurement { get; set; } = "Public Bidding";
    public bool ForcePreProcurement { get; set; }
    public List<int> PurchaseRequestIds { get; set; } = new();
}

public class RecordPreProcurementRequest
{
    public DateTime ConferenceDate { get; set; }
    public string? Venue { get; set; }
    public string Attendees { get; set; } = null!;
    public bool SpecsConfirmed { get; set; }
    public bool ABCVerified { get; set; }
    public bool BiddingDocsReady { get; set; }
    public bool ScheduleConfirmed { get; set; }
    public string? Notes { get; set; }
    public string Outcome { get; set; } = "Proceed"; // "Proceed" or "NeedsRevision"
}

public class RecordFailedBiddingRequest
{
    public DateTime FailedDate { get; set; }
    public string Reason { get; set; } = null!;
}

public class CompleteMandatoryReviewRequest
{
    public DateTime ReviewDate { get; set; }
    public string Findings { get; set; } = null!;
    public string Action { get; set; } = "RebidSameTerms"; // "RebidSameTerms" | "ReviseSpecsOrABC" | "ShiftToNegotiatedTwoFailed"
}

public class CancelProjectRequest
{
    public string? Reason { get; set; }
}
