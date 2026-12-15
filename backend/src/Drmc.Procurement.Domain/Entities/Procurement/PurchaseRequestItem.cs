using Drmc.Procurement.Domain.Entities.APP;

namespace Drmc.Procurement.Domain.Entities.Procurement;

public class PurchaseRequestItem
{
    public int PurchaseRequestItemId { get; set; }

    public int PurchaseRequestId { get; set; }
    public int APPItemId { get; set; }

    public string StockNo { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string ItemDescription { get; set; } = string.Empty;
    public string? ModeOfProcurement { get; set; }

    public decimal Quantity { get; set; }
    public decimal EstimatedUnitCost { get; set; }
    public decimal EstimatedTotalCost { get; set; }

    public PurchaseRequest PurchaseRequest { get; set; } = null!;
    public APPItem APPItem { get; set; } = null!;
}
