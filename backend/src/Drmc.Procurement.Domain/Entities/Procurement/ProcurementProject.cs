using Drmc.Procurement.Domain.Entities.Identity;
using Drmc.Procurement.Domain.Entities.Planning;

namespace Drmc.Procurement.Domain.Entities.Procurement;

public class ProcurementProject
{
    public int ProcurementProjectId { get; set; }
    public string ProjectCode { get; set; } = null!;
    public string ProjectTitle { get; set; } = null!;
    public string ProjectClassification { get; set; } = "Goods";
    public int PlanningYearId { get; set; }
    public string ModeOfProcurement { get; set; } = "Public Bidding";
    public string ExecutionTrack { get; set; } = "Competitive Bidding";
    public string FundSource { get; set; } = "GAA";
    public decimal ApprovedBudget { get; set; }
    public string Status { get; set; } = ProcurementProjectStatuses.ForPreProcurement;
    public bool IsPreProcurementRequired { get; set; }

    // Pre-Procurement Conference (RA 12009 / NGPA Sec. 20)
    public DateTime? PreProcConferenceDate { get; set; }
    public string? PreProcVenue { get; set; }
    public string? PreProcAttendees { get; set; }
    public bool PreProcSpecsConfirmed { get; set; }
    public bool PreProcABCVerified { get; set; }
    public bool PreProcBiddingDocsReady { get; set; }
    public bool PreProcScheduleConfirmed { get; set; }
    public string? PreProcNotes { get; set; }
    public string? PreProcOutcome { get; set; }
    public int? PreProcCompletedByUserId { get; set; }
    public DateTime? PreProcCompletedAt { get; set; }

    // Failed Bidding & Mandatory Review (RA 12009 / NGPA)
    public int FailedBiddingCount { get; set; }
    public DateTime? LastFailedBiddingDate { get; set; }
    public string? LastFailedBiddingReason { get; set; }
    public DateTime? MandatoryReviewDate { get; set; }
    public string? MandatoryReviewFindings { get; set; }
    public string? MandatoryReviewAction { get; set; }
    public int? MandatoryReviewCompletedByUserId { get; set; }
    public DateTime? MandatoryReviewCompletedAt { get; set; }

    public int CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation
    public PlanningYear PlanningYear { get; set; } = null!;
    public User CreatedByUser { get; set; } = null!;
    public User? PreProcCompletedByUser { get; set; }
    public User? MandatoryReviewCompletedByUser { get; set; }
    public ICollection<ProcurementProjectPurchaseRequest> LinkedPurchaseRequests { get; set; } =
        new List<ProcurementProjectPurchaseRequest>();
}
