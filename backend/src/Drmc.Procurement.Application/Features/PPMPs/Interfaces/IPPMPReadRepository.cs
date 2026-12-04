using Drmc.Procurement.Application.Features.PPMPs.DTO;

namespace Drmc.Procurement.Application.Features.PPMPs.Interfaces;

public interface IPPMPReadRepository
{
    Task<PagedResult<PPMPDto>> GetPagedAsync(
        int? departmentId,
        int page,
        int pageSize,
        string[]? statuses,
        int? planningYear,
        CancellationToken cancellationToken = default);

    Task<PagedResult<PPMPDto>> GetPagedForSectionAsync(
        int? departmentId,
        int? sectionId,
        int page,
        int pageSize,
        string[]? statuses,
        int? planningYear,
        CancellationToken cancellationToken = default) =>
        sectionId.HasValue
            ? Task.FromException<PagedResult<PPMPDto>>(
                new NotSupportedException("This repository does not support section-scoped PPMP reads."))
            : GetPagedAsync(departmentId, page, pageSize, statuses, planningYear, cancellationToken);

    Task<PPPMSummaryDto> GetSummaryAsync(
        int? departmentId,
        CancellationToken cancellationToken = default);

    Task<PPPMSummaryDto> GetSummaryForSectionAsync(
        int? departmentId,
        int? sectionId,
        CancellationToken cancellationToken = default) =>
        sectionId.HasValue
            ? Task.FromException<PPPMSummaryDto>(
                new NotSupportedException("This repository does not support section-scoped PPMP reads."))
            : GetSummaryAsync(departmentId, cancellationToken);

    Task<PPMPDetailDto?> GetByIdAsync(
        int id,
        int? departmentId,
        CancellationToken cancellationToken = default);

    Task<PPMPDetailDto?> GetByIdForSectionAsync(
        int id,
        int? departmentId,
        int? sectionId,
        CancellationToken cancellationToken = default) =>
        sectionId.HasValue
            ? Task.FromException<PPMPDetailDto?>(
                new NotSupportedException("This repository does not support section-scoped PPMP reads."))
            : GetByIdAsync(id, departmentId, cancellationToken);

    Task<List<PPMPChangeHistoryDto>> GetChangeHistoryAsync(
        int id,
        int? departmentId,
        CancellationToken cancellationToken = default);

    Task<List<PPMPChangeHistoryDto>> GetChangeHistoryForSectionAsync(
        int id,
        int? departmentId,
        int? sectionId,
        CancellationToken cancellationToken = default) =>
        sectionId.HasValue
            ? Task.FromException<List<PPMPChangeHistoryDto>>(
                new NotSupportedException("This repository does not support section-scoped PPMP reads."))
            : GetChangeHistoryAsync(id, departmentId, cancellationToken);
}
