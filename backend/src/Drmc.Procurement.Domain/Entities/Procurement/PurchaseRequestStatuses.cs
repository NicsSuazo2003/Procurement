namespace Drmc.Procurement.Domain.Entities.Procurement;

public static class PurchaseRequestStatuses
{
    public const string Draft = "Draft";
    public const string ForUnitHeadApproval = "For Unit Head Approval";
    public const string ReturnedByUnitHead = "Returned by Unit Head";
    public const string ForALOBSCertification = "For ALOBS Certification";
    public const string ReturnedByBudget = "Returned by Budget";
    public const string ALOBSCertified = "ALOBS Certified";
    public const string Approved = "Approved";
    public const string Cancelled = "Cancelled";
}
