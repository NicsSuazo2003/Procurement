using Drmc.Procurement.Application.Features.PPMPs.DTO;

namespace Drmc.Procurement.Application.Features.PPMPs.Interfaces;

public interface IPPMPAttachmentsService
{
    Task<PPMPMarketScopingDto> UpsertMarketScopingAsync(
        int ppmpId,
        UpsertPPMPMarketScopingRequest request,
        int userId,
        bool isProcurementStaff,
        bool isUnitHead,
        int? departmentId,
        int? sectionId,
        CancellationToken cancellationToken = default);

    Task<PPMPDocumentDto> UploadDocumentAsync(
        int ppmpId,
        int? ppmpItemId,
        string documentType,
        string? remarks,
        Stream fileStream,
        string originalFileName,
        string contentType,
        long fileSizeBytes,
        string storageRootPath,
        int userId,
        bool isProcurementStaff,
        int? departmentId,
        int? sectionId,
        CancellationToken cancellationToken = default);

    Task<PPMPDocumentDownloadResult?> DownloadDocumentAsync(
        int ppmpId,
        int documentId,
        string storageRootPath,
        int? departmentId,
        int? sectionId,
        CancellationToken cancellationToken = default);

    Task DeleteDocumentAsync(
        int ppmpId,
        int documentId,
        string storageRootPath,
        bool isProcurementStaff,
        int? departmentId,
        int? sectionId,
        CancellationToken cancellationToken = default);
}
