using System.ComponentModel.DataAnnotations;

namespace Drmc.Procurement.Application.Features.PPMPs.DTO;

public class PPMPItemTeamAllocationRequest
{
    [Range(1, int.MaxValue)]
    public int TeamId { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999")]
    public decimal Quantity { get; set; }
}

public class PPMPItemTeamAllocationDto
{
    public int TeamId { get; set; }

    public string TeamCode { get; set; } = string.Empty;

    public string TeamName { get; set; } = string.Empty;

    public decimal Quantity { get; set; }
}
