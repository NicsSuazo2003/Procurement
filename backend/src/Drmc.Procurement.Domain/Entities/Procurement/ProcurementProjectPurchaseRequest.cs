namespace Drmc.Procurement.Domain.Entities.Procurement;

public class ProcurementProjectPurchaseRequest
{
    public int ProcurementProjectPurchaseRequestId { get; set; }
    public int ProcurementProjectId { get; set; }
    public int PurchaseRequestId { get; set; }
    public DateTime LinkedAt { get; set; }

    public ProcurementProject ProcurementProject { get; set; } = null!;
    public PurchaseRequest PurchaseRequest { get; set; } = null!;
}
