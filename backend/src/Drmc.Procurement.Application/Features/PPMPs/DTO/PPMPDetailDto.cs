namespace Drmc.Procurement.Application.Features.PPMPs.DTO;

public class PPMPDetailDto
{
    public int PPMPId { get; set; }

    public string PPMPReference { get; set; } = string.Empty;
    public string? PPMPNumber { get; set; }
    public string PlanType { get; set; } = "Indicative";

    public string PPMPType { get; set; } = string.Empty;

    public int DepartmentId { get; set; }

    public string DepartmentName { get; set; } = string.Empty;

    public int PlanningYearId { get; set; }

    public int PlanningYear { get; set; }

    public int CreatedBy { get; set; }

    public string CreatedByName { get; set; } = string.Empty;

    public string? CreatedByPosition { get; set; }

    public string Status { get; set; } = string.Empty;

    public decimal EstimatedBudget { get; set; }
    public decimal? ApprovedWFPBudget { get; set; }
    public string PBDCStatus { get; set; } = "Not Submitted";
    public string? PBDCRecordNumber { get; set; }
    public DateTime? PBDCReviewedAt { get; set; }
    public DateTime? PBDCApprovedAt { get; set; }
    public string? PBDCRemarks { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public List<PPMPItemDto> Items { get; set; } = new();
}