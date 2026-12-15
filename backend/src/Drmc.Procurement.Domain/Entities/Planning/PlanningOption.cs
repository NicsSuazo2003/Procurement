namespace Drmc.Procurement.Domain.Entities.Planning;

public class PlanningOption
{
    public int PlanningOptionId { get; set; }

    /// <summary>
    /// Option category: "ProcurementMode" or "FundSource"
    /// </summary>
    public string OptionType { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }
}
