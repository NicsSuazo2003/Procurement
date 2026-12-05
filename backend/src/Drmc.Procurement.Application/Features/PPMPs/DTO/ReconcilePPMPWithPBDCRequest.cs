using System.ComponentModel.DataAnnotations;

namespace Drmc.Procurement.Application.Features.PPMPs.DTO;

public class ReconcilePPMPWithPBDCRequest
{
    [StringLength(100)]
    public string? PPMPNumber { get; set; }

    public bool IsAddendum { get; set; }

    [Required]
    [RegularExpression("Indicative|Final")]
    public string PlanType { get; set; } = "Indicative";

    [StringLength(100)]
    public string? PBDCRecordNumber { get; set; }

    [Range(typeof(decimal), "0", "9999999999999999")]
    public decimal ApprovedWFPBudget { get; set; }

    [Required]
    [RegularExpression("Submitted|Reviewed|Approved|Returned")]
    public string PBDCStatus { get; set; } = "Submitted";

    [StringLength(2000)]
    public string? Remarks { get; set; }
}
