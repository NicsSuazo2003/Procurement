namespace Drmc.Procurement.Domain.Entities.Procurement;

public class PPMPItemTeamAllocation
{
    public int PPMPItemTeamAllocationId { get; set; }

    public int PPMPItemId { get; set; }

    public int TeamId { get; set; }

    public decimal Quantity { get; set; }

    public PPMPItem PPMPItem { get; set; } = null!;

    public Drmc.Procurement.Domain.Entities.Organization.Team Team { get; set; } = null!;
}
