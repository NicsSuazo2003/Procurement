using Drmc.Procurement.Application.Features.PurchaseRequests.DTO;

namespace Drmc.Procurement.Application.Features.PurchaseRequests.Interfaces;

public interface IPurchaseRequestService
{
    Task<List<ApprovedAPPItemBalanceDto>> GetApprovedAPPItemsWithBalanceAsync(
        int appId,
        CancellationToken cancellationToken = default);

    Task<List<PurchaseRequestListDto>> GetAllAsync(
        int? departmentId,
        int? sectionId,
        string? status = null,
        int? planningYearId = null,
        CancellationToken cancellationToken = default);

    Task<PurchaseRequestDetailDto?> GetByIdAsync(
        int id,
        int? departmentId,
        int? sectionId,
        CancellationToken cancellationToken = default);

    Task<PurchaseRequestDetailDto> CreateAsync(
        CreatePurchaseRequestRequest request,
        int userId,
        int? userDepartmentId,
        int? userSectionId,
        bool canCreateForAnyDepartment,
        bool isUnitHead,
        CancellationToken cancellationToken = default);

    Task<PurchaseRequestDetailDto> UpdateAsync(
        int id,
        UpdatePurchaseRequestRequest request,
        int userId,
        int? departmentId,
        CancellationToken cancellationToken = default);

    Task<PurchaseRequestDetailDto> SubmitAsync(
        int id,
        int userId,
        int? departmentId,
        bool isUnitHead,
        CancellationToken cancellationToken = default);

    Task<PurchaseRequestDetailDto> ApproveByUnitHeadAsync(
        int id,
        int userId,
        int? departmentId,
        CancellationToken cancellationToken = default);

    Task<PurchaseRequestDetailDto> ReturnByUnitHeadAsync(
        int id,
        int userId,
        int? departmentId,
        string reason,
        CancellationToken cancellationToken = default);

    Task<string> GetNextALOBSNumberAsync(
        int planningYearId,
        CancellationToken cancellationToken = default);

    Task<PurchaseRequestDetailDto> CertifyALOBSAsync(
        int id,
        int userId,
        CertifyALOBSRequest request,
        CancellationToken cancellationToken = default);

    Task<PurchaseRequestDetailDto> ReturnByBudgetAsync(
        int id,
        int userId,
        string reason,
        CancellationToken cancellationToken = default);

    Task<PurchaseRequestDetailDto> ApproveByHopeAsync(
        int id,
        int userId,
        CancellationToken cancellationToken = default);

    Task<PurchaseRequestDetailDto> CancelAsync(
        int id,
        int userId,
        int? departmentId,
        bool isProcurementOrAdmin,
        string? reason,
        CancellationToken cancellationToken = default);
}
