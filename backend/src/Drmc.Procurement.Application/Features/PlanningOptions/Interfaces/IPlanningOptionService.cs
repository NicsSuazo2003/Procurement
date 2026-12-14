using Drmc.Procurement.Application.Features.PlanningOptions.DTO;

namespace Drmc.Procurement.Application.Features.PlanningOptions.Interfaces;

public interface IPlanningOptionService
{
    Task<List<PlanningOptionDto>> GetAllAsync(string? optionType = null, CancellationToken cancellationToken = default);
    Task<PlanningOptionDto> CreateAsync(CreatePlanningOptionRequest request, CancellationToken cancellationToken = default);
    Task<PlanningOptionDto?> UpdateAsync(int id, UpdatePlanningOptionRequest request, CancellationToken cancellationToken = default);
    Task<bool> SetActiveStatusAsync(int id, bool isActive, CancellationToken cancellationToken = default);
}
