using Drmc.Procurement.Application.Features.ProcurementExecution.DTO;

namespace Drmc.Procurement.Application.Features.ProcurementExecution.Interfaces;

public interface IProcurementExecutionService
{
    Task<List<ReadyProjectForExecutionDto>> GetReadyProjectsAsync(
        CancellationToken cancellationToken = default);

    Task<List<ProcurementExecutionListDto>> GetAllAsync(
        string? status = null,
        string? executionTrack = null,
        CancellationToken cancellationToken = default);

    Task<ProcurementExecutionDetailDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<ProcurementExecutionDetailDto> StartExecutionAsync(
        StartProcurementExecutionRequest request,
        int userId,
        CancellationToken cancellationToken = default);

    Task<ProcurementExecutionDetailDto> AddSupplierBidAsync(
        int executionId,
        AddSupplierBidRequest request,
        CancellationToken cancellationToken = default);

    Task<ProcurementExecutionDetailDto> DeleteSupplierBidAsync(
        int executionId,
        int bidId,
        CancellationToken cancellationToken = default);

    Task<ProcurementExecutionDetailDto> AdvanceToOpeningAndEvaluationAsync(
        int executionId,
        CancellationToken cancellationToken = default);

    Task<ProcurementExecutionDetailDto> RecordPostQualificationAsync(
        int executionId,
        int userId,
        RecordPostQualificationRequest request,
        CancellationToken cancellationToken = default);

    Task<ProcurementExecutionDetailDto> ApproveBACResolutionAsync(
        int executionId,
        int userId,
        ApproveBACResolutionRequest request,
        CancellationToken cancellationToken = default);

    Task<ProcurementExecutionDetailDto> IssueNOAAsync(
        int executionId,
        int userId,
        IssueNOARequest request,
        CancellationToken cancellationToken = default);

    Task<ProcurementExecutionDetailDto> DeclareFailedAsync(
        int executionId,
        int userId,
        DeclareExecutionFailedRequest request,
        CancellationToken cancellationToken = default);
}
