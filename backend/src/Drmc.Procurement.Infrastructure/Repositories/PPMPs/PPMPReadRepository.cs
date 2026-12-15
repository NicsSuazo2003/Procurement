using Drmc.Procurement.Application.Features.PPMPs.DTO;
using Drmc.Procurement.Application.Features.PPMPs.Interfaces;
using Drmc.Procurement.Domain.Entities.Procurement;
using Drmc.Procurement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Drmc.Procurement.Infrastructure.Repositories.PPMPs;

public sealed class PPMPReadRepository(ApplicationDbContext context) : IPPMPReadRepository
{
    public async Task<PagedResult<PPMPDto>> GetPagedAsync(
        int? departmentId,
        int page,
        int pageSize,
        string[]? statuses,
        int? planningYear,
        CancellationToken cancellationToken = default) =>
        await GetPagedForSectionAsync(
            departmentId,
            null,
            page,
            pageSize,
            statuses,
            planningYear,
            cancellationToken);

    public async Task<PagedResult<PPMPDto>> GetPagedForSectionAsync(
        int? departmentId,
        int? sectionId,
        int page,
        int pageSize,
        string[]? statuses,
        int? planningYear,
        CancellationToken cancellationToken = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 25;
        if (pageSize > 100) pageSize = 100;

        var query = context.PPMPs.AsNoTracking().AsQueryable();
        if (departmentId.HasValue)
        {
            query = query.Where(ppmp => ppmp.DepartmentId == departmentId.Value);
        }
        if (sectionId.HasValue)
        {
            query = query.Where(ppmp => ppmp.Creator.SectionId == sectionId.Value);
        }

        if (planningYear.HasValue)
        {
            query = query.Where(ppmp => ppmp.PlanningYear.Year == planningYear.Value);
        }

        var normalizedStatuses = (statuses ?? Array.Empty<string>())
            .Where(status => !string.IsNullOrWhiteSpace(status))
            .SelectMany(status => status.Split(',', StringSplitOptions.RemoveEmptyEntries))
            .Select(status => status.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (normalizedStatuses.Length > 0)
        {
            query = query.Where(ppmp => normalizedStatuses.Contains(ppmp.Status));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await ProjectList(query)
            .OrderByDescending(ppmp => ppmp.SubmittedAt)
            .ThenByDescending(ppmp => ppmp.PPMPId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PPMPDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<PPPMSummaryDto> GetSummaryAsync(
        int? departmentId,
        CancellationToken cancellationToken = default) =>
        await GetSummaryForSectionAsync(departmentId, null, cancellationToken);

    public async Task<PPPMSummaryDto> GetSummaryForSectionAsync(
        int? departmentId,
        int? sectionId,
        CancellationToken cancellationToken = default)
    {
        var query = context.PPMPs.AsNoTracking().AsQueryable();
        if (departmentId.HasValue)
        {
            query = query.Where(ppmp => ppmp.DepartmentId == departmentId.Value);
        }
        if (sectionId.HasValue)
        {
            query = query.Where(ppmp => ppmp.Creator.SectionId == sectionId.Value);
        }

        var countsByStatus = await query
            .GroupBy(ppmp => ppmp.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var byStatus = countsByStatus.ToDictionary(
            item => item.Status,
            item => item.Count,
            StringComparer.OrdinalIgnoreCase);

        static int Get(Dictionary<string, int> statuses, string status) =>
            statuses.TryGetValue(status, out var count) ? count : 0;

        return new PPPMSummaryDto
        {
            Total = byStatus.Values.Sum(),
            AwaitingAction =
                Get(byStatus, "For Unit Head Approval") +
                Get(byStatus, "Approved by Unit Head") +
                Get(byStatus, "Under Review"),
            CompletedReview =
                Get(byStatus, "Reviewed") +
                Get(byStatus, "Included in APP"),
            ByStatus = byStatus
        };
    }

    private static IQueryable<PPMPDto> ProjectList(IQueryable<PPMP> query) =>
        query.Select(ppmp => new PPMPDto
        {
            PPMPId = ppmp.PPMPId,
            PPMPReference = ppmp.PPMPReference,
            PPMPNumber = ppmp.PPMPNumber,
            IsAddendum = ppmp.IsAddendum,
            PlanType = ppmp.PlanType,
            PPMPType = ppmp.PPMPType,
            DepartmentId = ppmp.DepartmentId,
            DepartmentName = ppmp.Department.DepartmentName,
            EndUserUnitName = ppmp.Creator.Section != null
                ? ppmp.Creator.Section.SectionName
                : ppmp.Department.DepartmentName,
            PlanningYearId = ppmp.PlanningYearId,
            PlanningYear = ppmp.PlanningYear.Year,
            CreatedBy = ppmp.CreatedBy,
            CreatedByName = ppmp.Creator.FullName,
            Status = ppmp.Status,
            EstimatedBudget = ppmp.EstimatedBudget,
            ApprovedWFPBudget = ppmp.ApprovedWFPBudget,
            PBDCStatus = ppmp.PBDCStatus,
            PBDCRecordNumber = ppmp.PBDCRecordNumber,
            CreatedAt = ppmp.CreatedAt,
            SubmittedAt = ppmp.SubmittedAt,
            UpdatedAt = ppmp.UpdatedAt,
            ItemCount = ppmp.Items.Count()
        });

    public Task<PPMPDetailDto?> GetByIdAsync(
        int id,
        int? departmentId,
        CancellationToken cancellationToken = default) =>
        GetByIdForSectionAsync(id, departmentId, null, cancellationToken);

    public async Task<PPMPDetailDto?> GetByIdForSectionAsync(
        int id,
        int? departmentId,
        int? sectionId,
        CancellationToken cancellationToken = default)
    {
        var detail = await context.PPMPs
            .AsNoTracking()
            .AsSplitQuery()
            .Where(ppmp =>
                ppmp.PPMPId == id &&
                (!departmentId.HasValue || ppmp.DepartmentId == departmentId.Value) &&
                (!sectionId.HasValue || ppmp.Creator.SectionId == sectionId.Value))
            .Select(ppmp => new PPMPDetailDto
            {
                PPMPId = ppmp.PPMPId,
                PPMPReference = ppmp.PPMPReference,
                PPMPNumber = ppmp.PPMPNumber,
                IsAddendum = ppmp.IsAddendum,
                PlanType = ppmp.PlanType,
                PPMPType = ppmp.PPMPType,
                DepartmentId = ppmp.DepartmentId,
                DepartmentName = ppmp.Department.DepartmentName,
                EndUserUnitName = ppmp.Creator.Section != null
                    ? ppmp.Creator.Section.SectionName
                    : ppmp.Department.DepartmentName,
                PlanningYearId = ppmp.PlanningYearId,
                PlanningYear = ppmp.PlanningYear.Year,
                CreatedBy = ppmp.CreatedBy,
                CreatedByName = ppmp.Creator.FullName,
                CreatedByPosition = ppmp.Creator.Position,
                Status = ppmp.Status,
                EstimatedBudget = ppmp.EstimatedBudget,
                ApprovedWFPBudget = ppmp.ApprovedWFPBudget,
                PBDCStatus = ppmp.PBDCStatus,
                PBDCRecordNumber = ppmp.PBDCRecordNumber,
                PBDCReviewedAt = ppmp.PBDCReviewedAt,
                PBDCApprovedAt = ppmp.PBDCApprovedAt,
                PBDCRemarks = ppmp.PBDCRemarks,
                CreatedAt = ppmp.CreatedAt,
                SubmittedAt = ppmp.SubmittedAt,
                UpdatedAt = ppmp.UpdatedAt,
                UnitHeadReturnReason = ppmp.Approvals
                    .Where(approval => approval.ApprovalType == "Unit Head Return")
                    .OrderByDescending(approval => approval.ApprovedAt)
                    .Select(approval => approval.Remarks)
                    .FirstOrDefault(),
                UnitHeadApprovedByName = ppmp.Approvals
                    .Where(approval => approval.ApprovalType == "Unit Head Approval")
                    .OrderByDescending(approval => approval.ApprovedAt)
                    .Select(approval => approval.Approver.FullName)
                    .FirstOrDefault(),
                UnitHeadApprovedByPosition = ppmp.Approvals
                    .Where(approval => approval.ApprovalType == "Unit Head Approval")
                    .OrderByDescending(approval => approval.ApprovedAt)
                    .Select(approval => approval.Approver.Position)
                    .FirstOrDefault(),
                Items = ppmp.Items
                    .Select(item => new PPMPItemDto
                    {
                        PPMPItemId = item.PPMPItemId,
                        ItemId = item.ItemId,
                        CategoryId = item.CategoryId,
                        TeamId = item.TeamId,
                        CategoryName = item.Category.CategoryName,
                        ItemCode = item.ItemCode,
                        ItemDescription = item.ItemDescription,
                        ItemType = item.ItemType,
                        Unit = item.Unit,
                        Specifications = item.Specifications,
                        GeneralDescriptionAndObjective = item.GeneralDescriptionAndObjective,
                        ProjectType = item.ProjectType,
                        PreProcurementConference = item.PreProcurementConference,
                        RecommendedModeOfProcurement = item.RecommendedModeOfProcurement,
                        StartOfProcurementActivity = item.StartOfProcurementActivity,
                        EndOfProcurementActivity = item.EndOfProcurementActivity,
                        ExpectedDeliveryImplementationPeriod = item.ExpectedDeliveryImplementationPeriod,
                        SourceOfFunds = item.SourceOfFunds,
                        AttachedSupportingDocuments = item.AttachedSupportingDocuments,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        EstimatedBudget = item.EstimatedBudget,
                        SectionAllocations = item.SectionAllocations
                            .Select(allocation => new PPMPSectionAllocationDto
                            {
                                AllocationId = allocation.AllocationId,
                                SectionId = allocation.SectionId,
                                SectionCode = allocation.Section.SectionCode,
                                SectionName = allocation.Section.SectionName,
                                Quantity = allocation.Quantity
                            })
                            .ToList(),
                        TeamAllocations = item.TeamAllocations
                            .Select(allocation => new PPMPItemTeamAllocationDto
                            {
                                TeamId = allocation.TeamId,
                                TeamCode = allocation.Team.TeamCode,
                                TeamName = allocation.Team.TeamName,
                                Quantity = allocation.Quantity
                            })
                            .ToList()
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (detail is not null)
        {
            detail.LinkedAPPs = await context.APPItemSources
                .AsNoTracking()
                .Where(source => source.PPMPItem.PPMPId == detail.PPMPId)
                .Select(source => new LinkedPPMPAppDto
                {
                    AppId = source.APPItem.APPCategory.APP.APPId,
                    AppReference = source.APPItem.APPCategory.APP.APPReference,
                    AppType = source.APPItem.APPCategory.APP.APPType,
                    Status = source.APPItem.APPCategory.APP.Status
                })
                .Distinct()
                .OrderBy(app => app.AppId)
                .ToListAsync(cancellationToken);

            detail.MarketScoping = await context.PPMPMarketScopings
                .AsNoTracking()
                .Where(s => s.PPMPId == detail.PPMPId)
                .Select(s => new PPMPMarketScopingDto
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
                })
                .FirstOrDefaultAsync(cancellationToken);

            detail.Documents = await context.PPMPDocuments
                .AsNoTracking()
                .Where(d => d.PPMPId == detail.PPMPId)
                .OrderByDescending(d => d.UploadedAt)
                .Select(d => new PPMPDocumentDto
                {
                    PPMPDocumentId = d.PPMPDocumentId,
                    PPMPId = d.PPMPId,
                    PPMPItemId = d.PPMPItemId,
                    DocumentType = d.DocumentType,
                    FileName = d.FileName,
                    ContentType = d.ContentType,
                    FileSizeBytes = d.FileSizeBytes,
                    Remarks = d.Remarks,
                    UploadedBy = d.UploadedBy,
                    UploadedByName = d.Uploader.FullName,
                    UploadedAt = d.UploadedAt
                })
                .ToListAsync(cancellationToken);
        }

        return detail;
    }

    public Task<List<PPMPChangeHistoryDto>> GetChangeHistoryAsync(
        int id,
        int? departmentId,
        CancellationToken cancellationToken = default) =>
        GetChangeHistoryForSectionAsync(id, departmentId, null, cancellationToken);

    public Task<List<PPMPChangeHistoryDto>> GetChangeHistoryForSectionAsync(
        int id,
        int? departmentId,
        int? sectionId,
        CancellationToken cancellationToken = default) =>
        context.PPMPChangeHistories
            .AsNoTracking()
            .AsSplitQuery()
            .Where(history =>
                history.PPMPId == id &&
                (!departmentId.HasValue || history.PPMP.DepartmentId == departmentId.Value) &&
                (!sectionId.HasValue || history.PPMP.Creator.SectionId == sectionId.Value))
            .OrderByDescending(history => history.ChangedAt)
            .ThenByDescending(history => history.ChangeHistoryId)
            .Select(history => new PPMPChangeHistoryDto
            {
                ChangeHistoryId = history.ChangeHistoryId,
                PPMPId = history.PPMPId,
                ChangedBy = history.ChangedBy,
                ChangedByName = history.ChangedByUser.FullName,
                Reason = history.Reason,
                PreviousBudget = history.PreviousBudget,
                UpdatedBudget = history.UpdatedBudget,
                ChangedAt = history.ChangedAt,
                Items = history.Items
                    .Select(item => new PPMPChangeHistoryItemDto
                    {
                        ChangeHistoryItemId = item.ChangeHistoryItemId,
                        PreviousItemId = item.PreviousItemId,
                        PreviousItemCode = item.PreviousItemCode,
                        PreviousDescription = item.PreviousDescription,
                        PreviousUnit = item.PreviousUnit,
                        PreviousQuantity = item.PreviousQuantity,
                        PreviousUnitPrice = item.PreviousUnitPrice,
                        PreviousEstimatedBudget = item.PreviousEstimatedBudget,
                        PreviousGeneralDescriptionAndObjective = item.PreviousGeneralDescriptionAndObjective,
                        PreviousProjectType = item.PreviousProjectType,
                        PreviousPreProcurementConference = item.PreviousPreProcurementConference,
                        PreviousRecommendedModeOfProcurement = item.PreviousRecommendedModeOfProcurement,
                        PreviousStartOfProcurementActivity = item.PreviousStartOfProcurementActivity,
                        PreviousEndOfProcurementActivity = item.PreviousEndOfProcurementActivity,
                        PreviousExpectedDeliveryImplementationPeriod = item.PreviousExpectedDeliveryImplementationPeriod,
                        PreviousSourceOfFunds = item.PreviousSourceOfFunds,
                        PreviousAttachedSupportingDocuments = item.PreviousAttachedSupportingDocuments,
                        UpdatedItemId = item.UpdatedItemId,
                        UpdatedItemCode = item.UpdatedItemCode,
                        UpdatedDescription = item.UpdatedDescription,
                        UpdatedUnit = item.UpdatedUnit,
                        UpdatedQuantity = item.UpdatedQuantity,
                        UpdatedUnitPrice = item.UpdatedUnitPrice,
                        UpdatedEstimatedBudget = item.UpdatedEstimatedBudget,
                        UpdatedGeneralDescriptionAndObjective = item.UpdatedGeneralDescriptionAndObjective,
                        UpdatedProjectType = item.UpdatedProjectType,
                        UpdatedPreProcurementConference = item.UpdatedPreProcurementConference,
                        UpdatedRecommendedModeOfProcurement = item.UpdatedRecommendedModeOfProcurement,
                        UpdatedStartOfProcurementActivity = item.UpdatedStartOfProcurementActivity,
                        UpdatedEndOfProcurementActivity = item.UpdatedEndOfProcurementActivity,
                        UpdatedExpectedDeliveryImplementationPeriod = item.UpdatedExpectedDeliveryImplementationPeriod,
                        UpdatedSourceOfFunds = item.UpdatedSourceOfFunds,
                        UpdatedAttachedSupportingDocuments = item.UpdatedAttachedSupportingDocuments,
                        SectionAllocations = item.SectionAllocations
                            .Select(allocation => new PPMPChangeHistorySectionAllocationDto
                            {
                                ChangeHistorySectionAllocationId = allocation.ChangeHistorySectionAllocationId,
                                PreviousSectionId = allocation.PreviousSectionId,
                                PreviousSectionCode = allocation.PreviousSectionCode,
                                PreviousSectionName = allocation.PreviousSectionName,
                                PreviousQuantity = allocation.PreviousQuantity,
                                UpdatedSectionId = allocation.UpdatedSectionId,
                                UpdatedSectionCode = allocation.UpdatedSectionCode,
                                UpdatedSectionName = allocation.UpdatedSectionName,
                                UpdatedQuantity = allocation.UpdatedQuantity
                            })
                            .ToList()
                    })
                    .ToList()
            })
            .ToListAsync(cancellationToken);
}
