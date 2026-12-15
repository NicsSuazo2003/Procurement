using Drmc.Procurement.Application.Common.Messaging;
using Drmc.Procurement.Application.Features.PPMPs.DTO;
using Drmc.Procurement.Application.Features.PPMPs.Interfaces;

namespace Drmc.Procurement.Application.Features.PPMPs.Queries;

public sealed record GetPagedPPMPsQuery(int? DepartmentId, int Page, int PageSize, string[]? Statuses, int? PlanningYear, int? SectionId = null) : IQuery<PagedResult<PPMPDto>>;
public sealed record GetPPPMSummaryQuery(int? DepartmentId, int? SectionId = null) : IQuery<PPPMSummaryDto>;
public sealed record GetPPMPByIdQuery(int Id, int? DepartmentId, int? SectionId = null) : IQuery<PPMPDetailDto?>;
public sealed record GetPPMPChangeHistoryQuery(int Id, int? DepartmentId, int? SectionId = null) : IQuery<List<PPMPChangeHistoryDto>>;

public sealed class GetPagedPPMPsHandler(IPPMPReadRepository readRepository) : IRequestHandler<GetPagedPPMPsQuery, PagedResult<PPMPDto>>
{
    public Task<PagedResult<PPMPDto>> Handle(GetPagedPPMPsQuery query, CancellationToken cancellationToken = default) =>
        readRepository.GetPagedForSectionAsync(query.DepartmentId, query.SectionId, query.Page, query.PageSize, query.Statuses, query.PlanningYear, cancellationToken);
}

public sealed class GetPPPMSummaryHandler(IPPMPReadRepository readRepository) : IRequestHandler<GetPPPMSummaryQuery, PPPMSummaryDto>
{
    public Task<PPPMSummaryDto> Handle(GetPPPMSummaryQuery query, CancellationToken cancellationToken = default) =>
        readRepository.GetSummaryForSectionAsync(query.DepartmentId, query.SectionId, cancellationToken);
}

public sealed class GetPPMPByIdHandler(IPPMPReadRepository readRepository) : IRequestHandler<GetPPMPByIdQuery, PPMPDetailDto?>
{
    public Task<PPMPDetailDto?> Handle(GetPPMPByIdQuery query, CancellationToken cancellationToken = default) =>
        readRepository.GetByIdForSectionAsync(query.Id, query.DepartmentId, query.SectionId, cancellationToken);
}

public sealed class GetPPMPChangeHistoryHandler(IPPMPReadRepository readRepository) : IRequestHandler<GetPPMPChangeHistoryQuery, List<PPMPChangeHistoryDto>>
{
    public Task<List<PPMPChangeHistoryDto>> Handle(GetPPMPChangeHistoryQuery query, CancellationToken cancellationToken = default) =>
        readRepository.GetChangeHistoryForSectionAsync(query.Id, query.DepartmentId, query.SectionId, cancellationToken);
}
