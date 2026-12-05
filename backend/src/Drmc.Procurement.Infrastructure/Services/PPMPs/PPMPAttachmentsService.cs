using Drmc.Procurement.Application.Features.PPMPs.DTO;
using Drmc.Procurement.Application.Features.PPMPs.Interfaces;
using Drmc.Procurement.Domain.Entities.Procurement;
using Drmc.Procurement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Drmc.Procurement.Infrastructure.Services.PPMPs;

public sealed class PPMPAttachmentsService(ApplicationDbContext context) : IPPMPAttachmentsService
{
    private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".png", ".jpg", ".jpeg"
    };

    private static readonly HashSet<string> AllowedResultStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Yes", "No", "Not Applicable"
    };

    public async Task<PPMPMarketScopingDto> UpsertMarketScopingAsync(
        int ppmpId,
        UpsertPPMPMarketScopingRequest request,
        int userId,
        bool isProcurementStaff,
        bool isUnitHead,
        int? departmentId,
        int? sectionId,
        CancellationToken cancellationToken = default)
    {
        var ppmp = await LoadAccessiblePPMPAsync(ppmpId, departmentId, sectionId, cancellationToken);

        var canEdit =
            (isProcurementStaff && ppmp.Status is "Under Review" or "Updated" or "Returned by PBDC") ||
            (isUnitHead && ppmp.Status is "For Unit Head Approval") ||
            (!isProcurementStaff && !isUnitHead && ppmp.Status is "Draft" or "Returned by Unit Head" or "Returned by PBDC");

        if (!canEdit)
        {
            throw new InvalidOperationException(
                $"Market scoping cannot be modified while PPMP status is '{ppmp.Status}'.");
        }

        if (string.IsNullOrWhiteSpace(request.ProjectName))
            throw new InvalidOperationException("Project Name is required for the Market Scoping form.");
        if (string.IsNullOrWhiteSpace(request.PeriodFrom) || string.IsNullOrWhiteSpace(request.PeriodTo))
            throw new InvalidOperationException("Period of Market Scoping (From and To) is required.");
        if (string.IsNullOrWhiteSpace(request.ExpectedDeliveryDate))
            throw new InvalidOperationException("Expected Date of Delivery is required.");
        if (string.IsNullOrWhiteSpace(request.RepresentativeName) || string.IsNullOrWhiteSpace(request.RepresentativeDesignation))
            throw new InvalidOperationException("Representative Name and Designation are required.");

        var hasActivity =
            request.ActivityConsultations ||
            request.ActivitySummitsFora ||
            request.ActivityTechnicalReports ||
            request.ActivityBrochuresPublications ||
            request.ActivityPriceSourcing ||
            request.ActivityPhilGepsWebsite ||
            request.ActivityOther;

        if (!hasActivity)
            throw new InvalidOperationException("Select at least one Market Scoping Activity conducted.");

        if (request.ActivityOther && string.IsNullOrWhiteSpace(request.ActivityOtherText))
            throw new InvalidOperationException("Specify the other market scoping activity conducted.");

        var user = await context.Users
            .AsNoTracking()
            .Where(u => u.UserId == userId)
            .Select(u => new { u.FullName, u.Position })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException("Authenticated user not found.");

        var scoping = await context.PPMPMarketScopings
            .FirstOrDefaultAsync(s => s.PPMPId == ppmpId, cancellationToken);

        if (scoping is null)
        {
            scoping = new PPMPMarketScoping { PPMPId = ppmpId };
            context.PPMPMarketScopings.Add(scoping);
        }

        scoping.ProjectName = request.ProjectName.Trim();
        scoping.EstimatedBudget = request.EstimatedBudget > 0 ? request.EstimatedBudget : ppmp.EstimatedBudget;
        scoping.PeriodFrom = request.PeriodFrom.Trim();
        scoping.PeriodTo = request.PeriodTo.Trim();
        scoping.ExpectedDeliveryDate = request.ExpectedDeliveryDate.Trim();
        scoping.RepresentativeName = request.RepresentativeName.Trim();
        scoping.RepresentativeDesignation = request.RepresentativeDesignation.Trim();

        scoping.ActivityConsultations = request.ActivityConsultations;
        scoping.ActivitySummitsFora = request.ActivitySummitsFora;
        scoping.ActivityTechnicalReports = request.ActivityTechnicalReports;
        scoping.ActivityBrochuresPublications = request.ActivityBrochuresPublications;
        scoping.ActivityPriceSourcing = request.ActivityPriceSourcing;
        scoping.ActivityPhilGepsWebsite = request.ActivityPhilGepsWebsite;
        scoping.ActivityOther = request.ActivityOther;
        scoping.ActivityOtherText = request.ActivityOther ? request.ActivityOtherText?.Trim() : null;

        scoping.CostEstimateStatus = NormalizeStatus(request.CostEstimateStatus);
        scoping.CostEstimateRecommendation = request.CostEstimateRecommendation?.Trim();
        scoping.DesignSpecStatus = NormalizeStatus(request.DesignSpecStatus);
        scoping.DesignSpecRecommendation = request.DesignSpecRecommendation?.Trim();
        scoping.TechnicalCriteriaStatus = NormalizeStatus(request.TechnicalCriteriaStatus);
        scoping.TechnicalCriteriaRecommendation = request.TechnicalCriteriaRecommendation?.Trim();
        scoping.DeliveryLeadTimeStatus = NormalizeStatus(request.DeliveryLeadTimeStatus);
        scoping.DeliveryLeadTimeRecommendation = request.DeliveryLeadTimeRecommendation?.Trim();
        scoping.StorageWarehousingStatus = NormalizeStatus(request.StorageWarehousingStatus);
        scoping.StorageWarehousingRecommendation = request.StorageWarehousingRecommendation?.Trim();
        scoping.IdentifiedRisksStatus = NormalizeStatus(request.IdentifiedRisksStatus);
        scoping.IdentifiedRisksRecommendation = request.IdentifiedRisksRecommendation?.Trim();

        var now = DateTime.UtcNow;
        if (isUnitHead)
        {
            scoping.ApprovedByName = user.FullName;
            scoping.ApprovedByPosition = user.Position;
            scoping.ApprovedAt = now;
        }
        else
        {
            scoping.PreparedByName ??= user.FullName;
            scoping.PreparedByPosition ??= user.Position;
            scoping.PreparedAt ??= now;
        }

        scoping.UpdatedAt = now;
        await context.SaveChangesAsync(cancellationToken);

        return MapScoping(scoping);
    }

    public async Task<PPMPDocumentDto> UploadDocumentAsync(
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
        CancellationToken cancellationToken = default)
    {
        var ppmp = await LoadAccessiblePPMPAsync(ppmpId, departmentId, sectionId, cancellationToken);

        var canUpload = isProcurementStaff
            ? ppmp.Status is "Under Review" or "Updated" or "Returned by PBDC"
            : ppmp.Status is "Draft" or "Returned by Unit Head" or "Returned by PBDC";

        if (!canUpload)
        {
            throw new InvalidOperationException(
                $"Supporting documents cannot be uploaded while PPMP status is '{ppmp.Status}'.");
        }

        if (string.IsNullOrWhiteSpace(documentType))
            throw new InvalidOperationException("Document type is required.");
        if (fileSizeBytes <= 0)
            throw new InvalidOperationException("Uploaded file is empty.");
        if (fileSizeBytes > MaxFileSizeBytes)
            throw new InvalidOperationException("File exceeds the 10 MB maximum upload size.");

        var safeName = Path.GetFileName(originalFileName).Trim();
        var ext = Path.GetExtension(safeName);
        if (string.IsNullOrWhiteSpace(safeName) || !AllowedExtensions.Contains(ext))
        {
            throw new InvalidOperationException(
                "Unsupported file type. Allowed formats: PDF, DOC, DOCX, XLS, XLSX, PNG, JPG.");
        }

        if (ppmpItemId.HasValue)
        {
            var itemExists = await context.PPMPItems
                .AnyAsync(i => i.PPMPId == ppmpId && i.PPMPItemId == ppmpItemId.Value, cancellationToken);
            if (!itemExists)
                throw new InvalidOperationException("The selected PPMP item does not belong to this PPMP.");
        }

        var uploaderName = await context.Users
            .AsNoTracking()
            .Where(u => u.UserId == userId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(cancellationToken) ?? "User";

        var folder = Path.Combine(storageRootPath, "ppmp-documents", ppmpId.ToString());
        Directory.CreateDirectory(folder);

        var storedFileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var fullPath = Path.Combine(folder, storedFileName);

        await using (var destination = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await fileStream.CopyToAsync(destination, cancellationToken);
        }

        var document = new PPMPDocument
        {
            PPMPId = ppmpId,
            PPMPItemId = ppmpItemId,
            DocumentType = documentType.Trim(),
            FileName = safeName,
            StoredFileName = storedFileName,
            ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType,
            FileSizeBytes = fileSizeBytes,
            Remarks = remarks?.Trim(),
            UploadedBy = userId,
            UploadedAt = DateTime.UtcNow
        };

        context.PPMPDocuments.Add(document);
        await context.SaveChangesAsync(cancellationToken);

        return new PPMPDocumentDto
        {
            PPMPDocumentId = document.PPMPDocumentId,
            PPMPId = document.PPMPId,
            PPMPItemId = document.PPMPItemId,
            DocumentType = document.DocumentType,
            FileName = document.FileName,
            ContentType = document.ContentType,
            FileSizeBytes = document.FileSizeBytes,
            Remarks = document.Remarks,
            UploadedBy = document.UploadedBy,
            UploadedByName = uploaderName,
            UploadedAt = document.UploadedAt
        };
    }

    public async Task<PPMPDocumentDownloadResult?> DownloadDocumentAsync(
        int ppmpId,
        int documentId,
        string storageRootPath,
        int? departmentId,
        int? sectionId,
        CancellationToken cancellationToken = default)
    {
        var doc = await context.PPMPDocuments
            .AsNoTracking()
            .Where(d =>
                d.PPMPDocumentId == documentId &&
                d.PPMPId == ppmpId &&
                (!departmentId.HasValue || d.PPMP.DepartmentId == departmentId.Value) &&
                (!sectionId.HasValue || d.PPMP.Creator.SectionId == sectionId.Value))
            .FirstOrDefaultAsync(cancellationToken);

        if (doc is null) return null;

        var fullPath = Path.Combine(storageRootPath, "ppmp-documents", ppmpId.ToString(), doc.StoredFileName);
        if (!File.Exists(fullPath)) return null;

        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken);
        return new PPMPDocumentDownloadResult(bytes, doc.ContentType, doc.FileName);
    }

    public async Task DeleteDocumentAsync(
        int ppmpId,
        int documentId,
        string storageRootPath,
        bool isProcurementStaff,
        int? departmentId,
        int? sectionId,
        CancellationToken cancellationToken = default)
    {
        var ppmp = await LoadAccessiblePPMPAsync(ppmpId, departmentId, sectionId, cancellationToken);

        var canDelete = isProcurementStaff
            ? ppmp.Status is "Under Review" or "Updated" or "Returned by PBDC"
            : ppmp.Status is "Draft" or "Returned by Unit Head" or "Returned by PBDC";

        if (!canDelete)
        {
            throw new InvalidOperationException(
                $"Supporting documents cannot be removed while PPMP status is '{ppmp.Status}'.");
        }

        var doc = await context.PPMPDocuments
            .FirstOrDefaultAsync(d => d.PPMPDocumentId == documentId && d.PPMPId == ppmpId, cancellationToken)
            ?? throw new InvalidOperationException("Supporting document was not found.");

        context.PPMPDocuments.Remove(doc);
        await context.SaveChangesAsync(cancellationToken);

        var fullPath = Path.Combine(storageRootPath, "ppmp-documents", ppmpId.ToString(), doc.StoredFileName);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    private async Task<PPMP> LoadAccessiblePPMPAsync(
        int ppmpId,
        int? departmentId,
        int? sectionId,
        CancellationToken cancellationToken)
    {
        var ppmp = await context.PPMPs
            .Include(p => p.Creator)
            .FirstOrDefaultAsync(p =>
                p.PPMPId == ppmpId &&
                (!departmentId.HasValue || p.DepartmentId == departmentId.Value) &&
                (!sectionId.HasValue || p.Creator.SectionId == sectionId.Value),
                cancellationToken);

        return ppmp ?? throw new InvalidOperationException($"PPMP with ID {ppmpId} was not found.");
    }

    private static string NormalizeStatus(string? value)
    {
        var trimmed = value?.Trim() ?? "Yes";
        return AllowedResultStatuses.Contains(trimmed)
            ? AllowedResultStatuses.First(v => v.Equals(trimmed, StringComparison.OrdinalIgnoreCase))
            : "Yes";
    }

    private static PPMPMarketScopingDto MapScoping(PPMPMarketScoping s) => new()
    {
        PPMPMarketScopingId = s.PPMPMarketScopingId,
        PPMPId = s.PPMPId,
        ProjectName = s.ProjectName,
        EstimatedBudget = s.EstimatedBudget,
        PeriodFrom = s.PeriodFrom,
        PeriodTo = s.PeriodTo,
        ExpectedDeliveryDate = s.ExpectedDeliveryDate,
        RepresentativeName = s.RepresentativeName,
        RepresentativeDesignation = s.RepresentativeDesignation,
        ActivityConsultations = s.ActivityConsultations,
        ActivitySummitsFora = s.ActivitySummitsFora,
        ActivityTechnicalReports = s.ActivityTechnicalReports,
        ActivityBrochuresPublications = s.ActivityBrochuresPublications,
        ActivityPriceSourcing = s.ActivityPriceSourcing,
        ActivityPhilGepsWebsite = s.ActivityPhilGepsWebsite,
        ActivityOther = s.ActivityOther,
        ActivityOtherText = s.ActivityOtherText,
        CostEstimateStatus = s.CostEstimateStatus,
        CostEstimateRecommendation = s.CostEstimateRecommendation,
        DesignSpecStatus = s.DesignSpecStatus,
        DesignSpecRecommendation = s.DesignSpecRecommendation,
        TechnicalCriteriaStatus = s.TechnicalCriteriaStatus,
        TechnicalCriteriaRecommendation = s.TechnicalCriteriaRecommendation,
        DeliveryLeadTimeStatus = s.DeliveryLeadTimeStatus,
        DeliveryLeadTimeRecommendation = s.DeliveryLeadTimeRecommendation,
        StorageWarehousingStatus = s.StorageWarehousingStatus,
        StorageWarehousingRecommendation = s.StorageWarehousingRecommendation,
        IdentifiedRisksStatus = s.IdentifiedRisksStatus,
        IdentifiedRisksRecommendation = s.IdentifiedRisksRecommendation,
        PreparedByName = s.PreparedByName,
        PreparedByPosition = s.PreparedByPosition,
        PreparedAt = s.PreparedAt,
        ApprovedByName = s.ApprovedByName,
        ApprovedByPosition = s.ApprovedByPosition,
        ApprovedAt = s.ApprovedAt,
        UpdatedAt = s.UpdatedAt
    };
}
