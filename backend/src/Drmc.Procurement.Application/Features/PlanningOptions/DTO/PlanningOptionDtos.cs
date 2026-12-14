namespace Drmc.Procurement.Application.Features.PlanningOptions.DTO;

public sealed class PlanningOptionDto
{
    public int PlanningOptionId { get; set; }
    public string OptionType { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
}

public sealed class CreatePlanningOptionRequest
{
    public string OptionType { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

public sealed class UpdatePlanningOptionRequest
{
    public string Value { get; set; } = string.Empty;
}
