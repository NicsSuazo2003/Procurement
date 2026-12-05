using Drmc.Procurement.Domain.Entities.Identity;

namespace Drmc.Procurement.Domain.Entities.APP;

public class APPDistribution
{
    public int APPDistributionId { get; set; }
    public int APPId { get; set; }
    public string RecipientUnit { get; set; } = string.Empty;
    public DateTime DistributedAt { get; set; } = DateTime.UtcNow;
    public int DistributedBy { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
    public int? AcknowledgedBy { get; set; }
    public string? Remarks { get; set; }

    public APP APP { get; set; } = null!;
    public User Distributor { get; set; } = null!;
    public User? Acknowledger { get; set; }
}
