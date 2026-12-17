using Drmc.Procurement.Application.Features.ProcurementProjects.DTO;

namespace Drmc.Procurement.Application.Features.ProcurementProjects.Interfaces;

public interface IProcurementProjectService
{
    Task<List<EligiblePurchaseRequestDto>> GetEligiblePurchaseRequestsAsync(
        int? planningYearId = null,
        CancellationToken cancellationToken = default);

    Task<List<ProcurementProjectListDto>> GetAllAsync(
        string? status = null,
        int? planningYearId = null,
        string? executionTrack = null,
        CancellationToken cancellationToken = default);

    Task<ProcurementProjectDetailDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<ProcurementProjectDetailDto> CreateAsync(
        CreateProcurementProjectRequest request,
        int userId,
        CancellationToken cancellationToken = default);

    Task<ProcurementProjectDetailDto> RecordPreProcurementAsync(
        int id,
        int userId,
        RecordPreProcurementRequest request,
        CancellationToken cancellationToken = default);

    Task<ProcurementProjectDetailDto> WaivePreProcurementAsync(
        int id,
        int userId,
        CancellationToken cancellationToken = default);

    Task<ProcurementProjectDetailDto> ResubmitForPreProcurementAsync(
        int id,
        int userId,
        CancellationToken cancellationToken = default);

    Task<ProcurementProjectDetailDto> RecordFailedBiddingAsync(
        int id,
        int userId,
        RecordFailedBiddingRequest request,
        CancellationToken cancellationToken = default);

    Task<ProcurementProjectDetailDto> StartRebiddingAsync(
        int id,
        int userId,
        CancellationToken cancellationToken = default);

    Task<ProcurementProjectDetailDto> CompleteMandatoryReviewAsync(
        int id,
        int userId,
        CompleteMandatoryReviewRequest request,
        CancellationToken cancellationToken = default);

    Task<ProcurementProjectDetailDto> CancelAsync(
        int id,
        int userId,
        string? reason,
        CancellationToken cancellationToken = default);
}
