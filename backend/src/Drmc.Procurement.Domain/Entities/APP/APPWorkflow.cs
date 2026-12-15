namespace Drmc.Procurement.Domain.Entities.APP;

public static class APPApprovalRoles
{
    public const string PreparedBy = "Bids and Awards Committee Secretariat";
    public const string CAORecommendedBy = "Chief Administrative Officer";
    public const string RecommendedBy = "Bids and Awards Committee Chairperson";
    public const string ApprovedBy = "Head of the Procuring Entity";
}

public static class APPStatuses
{
    public const string Draft = "Draft";
    public const string Prepared = "Prepared";
    public const string CAORecommended = "CAO Recommended";
    public const string Recommended = "Recommended";
    public const string Approved = "Approved";
}
