using Drmc.Procurement.Application.Features.APP.DTO;

namespace Drmc.Procurement.Application.Features.APP.Interfaces;

public interface IAPPService
{
    Task<IReadOnlyList<APPListDto>> GetAllAsync();

    Task<APPDetailDto?> GetByIdAsync(int id);

    Task<GenerateAPPResultDto> GenerateAsync(
        int planningYearId,
        int createdBy,
        string appType = "Indicative");

        Task<GenerateAPPResultDto> AddReviewedPPMPsAsync(
            int appId,
            int addedBy);

        Task<APPDetailDto> MarkPreparedAsync(int appId, int preparedBy);

        Task<APPDetailDto> MarkCAORecommendedAsync(int appId, int recommendedBy);

        Task<APPDetailDto> MarkRecommendedAsync(int appId, int recommendedBy);

        Task<APPDetailDto> MarkApprovedAsync(int appId, int approvedBy);

    Task<APPDetailDto> ReviseAsync(int appId, int revisedBy, string reason);

    Task<APPDetailDto> DistributeAsync(
        int appId,
        int distributedBy,
        string recipientUnit,
        string? remarks);

    Task<APPDetailDto> AcknowledgeDistributionAsync(
        int distributionId,
        int acknowledgedBy);

    Task<APPDetailDto> RecordPostingAsync(
        int appId,
        int recordedBy,
        RecordAPPPostingRequest request);

    Task<APPDetailDto> UpdateAPPItemAsync(
        int appId,
        int appItemId,
        int updatedBy,
        UpdateAPPItemRequest request);
}