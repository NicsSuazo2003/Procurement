namespace Drmc.Procurement.Domain.Entities.Procurement;

public class SupplierBid
{
    public int SupplierBidId { get; set; }
    public int ProcurementExecutionId { get; set; }
    public string SupplierName { get; set; } = null!;
    public string? SupplierAddress { get; set; }
    public string? SupplierContact { get; set; }
    public string? PhilGEPSRegistrationNo { get; set; }
    public decimal QuotedAmount { get; set; }
    public int? DeliveryDays { get; set; }
    public bool IsEligibleAndCompliant { get; set; } = true;
    public string? DisqualificationReason { get; set; }
    public bool IsLowestCalculatedResponsive { get; set; }
    public DateTime SubmittedAt { get; set; }
    public string? Remarks { get; set; }

    public ProcurementExecution ProcurementExecution { get; set; } = null!;
}
