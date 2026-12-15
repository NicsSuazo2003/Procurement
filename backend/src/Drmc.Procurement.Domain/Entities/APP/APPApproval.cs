using Drmc.Procurement.Domain.Entities.Identity;

namespace Drmc.Procurement.Domain.Entities.APP;

public class APPApproval
{
    public int APPApprovalId { get; set; }
    public int APPId { get; set; }
    public int ApprovedBy { get; set; }
    public string ApprovalStage { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? Remarks { get; set; }
    public DateTime ActedAt { get; set; } = DateTime.UtcNow;

    public APP APP { get; set; } = null!;
    public User Approver { get; set; } = null!;
}
