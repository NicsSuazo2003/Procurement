using Drmc.Procurement.Domain.Entities.Identity;

namespace Drmc.Procurement.Domain.Entities.Procurement;

public class ProcurementExecution
{
    public int ProcurementExecutionId { get; set; }
    public int ProcurementProjectId { get; set; }
    public string ReferenceNumber { get; set; } = null!;
    public string ExecutionTrack { get; set; } = "Competitive Bidding";
    public int RoundNo { get; set; } = 1;
    public string Status { get; set; } = ProcurementExecutionStatuses.PostingAndSolicitation;

    // Posting / RFQ Solicitation (PhilGEPS / DRMC-QR-104)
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
    public int? PostQualByUserId { get; set; }

    // BAC Resolution Recommending Award
    public string? BACResolutionNumber { get; set; }
    public DateTime? BACResolutionDate { get; set; }
    public string? BACResolutionRemarks { get; set; }
    public int? BACRecommendedByUserId { get; set; }
    public DateTime? BACRecommendedAt { get; set; }

    // HoPE Notice of Award (NOA)
    public string? NOANumber { get; set; }
    public DateTime? NOADate { get; set; }
    public decimal? AwardedAmount { get; set; }
    public string? NOARemarks { get; set; }
    public int? AwardedByUserId { get; set; }
    public DateTime? AwardedAt { get; set; }

    public int CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation
    public ProcurementProject ProcurementProject { get; set; } = null!;
    public User CreatedByUser { get; set; } = null!;
    public User? PostQualByUser { get; set; }
    public User? BACRecommendedByUser { get; set; }
    public User? AwardedByUser { get; set; }
    public ICollection<SupplierBid> SupplierBids { get; set; } = new List<SupplierBid>();
}
