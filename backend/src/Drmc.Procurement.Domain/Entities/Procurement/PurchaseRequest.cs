using Drmc.Procurement.Domain.Entities.APP;
using Drmc.Procurement.Domain.Entities.Identity;
using Drmc.Procurement.Domain.Entities.Organization;
using Drmc.Procurement.Domain.Entities.Planning;

namespace Drmc.Procurement.Domain.Entities.Procurement;

public class PurchaseRequest
{
    public int PurchaseRequestId { get; set; }

    public string PRNumber { get; set; } = string.Empty;

    public int APPId { get; set; }
    public int PlanningYearId { get; set; }
    public int DepartmentId { get; set; }
    public int? SectionId { get; set; }

    public string Purpose { get; set; } = string.Empty;
    public string Status { get; set; } = PurchaseRequestStatuses.Draft;
    public string? ReturnReason { get; set; }

    public decimal TotalEstimatedCost { get; set; }

    public int RequestedByUserId { get; set; }
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SubmittedAt { get; set; }

    public int? UnitHeadApprovedByUserId { get; set; }
    public DateTime? UnitHeadApprovedAt { get; set; }

    // ALOBS / Fund Availability Certification
    public string? ALOBSNumber { get; set; }
    public DateTime? ALOBSDate { get; set; }
    public string? FundSource { get; set; }
    public string? ALOBSRemarks { get; set; }
    public int? ALOBSCertifiedByUserId { get; set; }
    public DateTime? ALOBSCertifiedAt { get; set; }

    // Final HoPE / MCC II Approval
    public int? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public APP.APP APP { get; set; } = null!;
    public PlanningYear PlanningYear { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public DepartmentSection? Section { get; set; }
    public User RequestedByUser { get; set; } = null!;
    public User? UnitHeadApprovedByUser { get; set; }
    public User? ALOBSCertifiedByUser { get; set; }
    public User? ApprovedByUser { get; set; }

    public ICollection<PurchaseRequestItem> Items { get; set; }
        = new List<PurchaseRequestItem>();
}
