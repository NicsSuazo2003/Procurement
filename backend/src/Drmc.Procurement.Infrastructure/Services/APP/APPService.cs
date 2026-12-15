
using Drmc.Procurement.Application.Features.APP.DTO;
using Drmc.Procurement.Application.Features.APP.Interfaces;
using Drmc.Procurement.Infrastructure.Persistence;
using Drmc.Procurement.Domain.Entities.APP;
using APPEntity = Drmc.Procurement.Domain.Entities.APP.APP;

using Microsoft.EntityFrameworkCore;

namespace Drmc.Procurement.Infrastructure.Services.APP;

public class APPService : IAPPService
{
    private readonly ApplicationDbContext _context;

    public APPService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<APPListDto>> GetAllAsync()
    {
        var apps = await _context.APPs
            .Include(x => x.Categories)
                .ThenInclude(x => x.Items)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return apps.Select(app => new APPListDto
        {
            APPId = app.APPId,
            PlanningYearId = app.PlanningYearId,
            APPReference = app.APPReference,
            Status = app.Status,
            APPType = app.APPType == "Updated"
                ? "Updated"
                : (app.RevisedReason is null ? app.APPType : "Revised"),
            RevisionNo = app.RevisionNo,
            TotalEstimatedBudget = app.Categories.Sum(
                category => category.TotalEstimatedBudget),
            TotalEPABudget = app.Categories
                .SelectMany(c => c.Items)
                .Where(i => i.IsEarlyProcurementActivity)
                .Sum(i => i.EstimatedBudget),
            TotalPSDBMCSEBudget = app.Categories
                .SelectMany(c => c.Items)
                .Where(i => i.IsPSDBMCSE)
                .Sum(i => i.EstimatedBudget),
            TotalMOOE = app.Categories
                .SelectMany(c => c.Items)
                .Sum(i => i.MOOE ?? 0m),
            TotalCapitalOutlay = app.Categories
                .SelectMany(c => c.Items)
                .Sum(i => i.CapitalOutlay ?? 0m),
            CreatedAt = app.CreatedAt,
            CategoryCount = app.Categories.Count,
            ItemCount = app.Categories.Sum(
                category => category.Items.Count)
        }).ToList();
    }

    public async Task<APPDetailDto?> GetByIdAsync(int id)
    {
        var app = await _context.APPs
            .AsNoTracking()
            .Include(x => x.Categories)
                .ThenInclude(x => x.Items)
                    .ThenInclude(x => x.Sources)
                        .ThenInclude(x => x.PPMPItem)
                            .ThenInclude(x => x.PPMP)
            .Include(x => x.PreparedByUser)
            .Include(x => x.CAORecommendedByUser)
            .Include(x => x.RecommendedByUser)
            .Include(x => x.ApprovedByUser)
            .Include(x => x.Approvals)
            .Include(x => x.Distributions)
            .FirstOrDefaultAsync(x => x.APPId == id);

        if (app == null)
        {
            return null;
        }

        return MapToDetailDto(app);
    }

    public async Task<GenerateAPPResultDto> GenerateAsync(
        int planningYearId,
        int createdBy,
        string appType = "Indicative")
    {
        if (appType is not ("Indicative" or "Final"))
        {
            throw new InvalidOperationException(
                "APP type must be Indicative or Final.");
        }

        var planningYear = await _context.PlanningYears
            .FirstOrDefaultAsync(x =>
                x.PlanningYearId == planningYearId);

        if (planningYear == null)
        {
            throw new InvalidOperationException(
                "The selected planning year does not exist.");
        }

        var creator = await _context.Users
            .FirstOrDefaultAsync(x => x.UserId == createdBy);

        if (creator == null || !creator.IsActive)
        {
            throw new InvalidOperationException(
                "The authenticated user does not exist or is inactive.");
        }

        // Keep one APP of each planning type for a planning year.
        var existingAPP = await _context.APPs
            .AnyAsync(x =>
                x.PlanningYearId == planningYearId &&
                x.APPType == appType);

        if (existingAPP)
        {
            throw new InvalidOperationException(
                $"A {appType} APP already exists for this planning year.");
        }

        if (appType == "Final" &&
            !await _context.APPs.AnyAsync(x =>
                x.PlanningYearId == planningYearId &&
                x.APPType == "Indicative" &&
                x.Status == APPStatuses.Approved))
        {
            throw new InvalidOperationException(
                "The Indicative APP must be approved before generating the Final APP.");
        }

        // Indicative APPs use PBDC-approved PPMPs; final APPs include all
        // approved PPMPs, including those consolidated into the indicative APP.
        var reviewedPPMPs = await _context.PPMPs
            .Include(x => x.Items)
            .Include(x => x.Department)
            .Where(x =>
                x.PlanningYearId == planningYearId &&
                (x.Status == "Approved by PBDC" ||
                 (appType == "Final" && x.Status == "Included in APP")) &&
                x.PBDCStatus == "Approved")
            .ToListAsync();

        if (reviewedPPMPs.Count == 0)
        {
            throw new InvalidOperationException(
                "There are no reviewed PPMPs available for APP generation.");
        }

        if (reviewedPPMPs.Any(x => x.Items.Count == 0))
        {
            throw new InvalidOperationException(
                "At least one reviewed PPMP has no items. " +
                "Please review the PPMP records before generating the APP.");
        }

        var now = DateTime.UtcNow;

        var app = new APPEntity
        {
            PlanningYearId = planningYearId,
            CreatedBy = createdBy,

            // Use the selected planning year, not the server's current year.
            APPReference =
                $"APP-{planningYear.Year}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",

            Status = APPStatuses.Draft,
            APPType = appType,
            CreatedAt = now,
            Categories = []
        };

        // Consolidate into APP categories.
        // Keep each source PPMP item separate for traceability.
        var allPPMPItems = reviewedPPMPs
            .SelectMany(ppmp => ppmp.Items)
            .ToList();

        var groupedItems = allPPMPItems
            .GroupBy(item => item.CategoryId);

        foreach (var categoryGroup in groupedItems)
        {
            var appCategory = new APPCategory
            {
                CategoryId = categoryGroup.Key,
                TotalEstimatedBudget = 0,
                Items = []
            };

            foreach (var ppmpItem in categoryGroup)
            {
                var appItem = CreateAPPItemFromPPMPItem(
                    ppmpItem,
                    ppmpItem.PPMP.Department.DepartmentName);

                appCategory.Items.Add(appItem);

                appCategory.TotalEstimatedBudget +=
                    appItem.EstimatedBudget;
            }

            app.Categories.Add(appCategory);
        }

        _context.APPs.Add(app);

        // Mark source PPMPs as included in the APP.
        foreach (var ppmp in reviewedPPMPs)
        {
            if (ppmp.Status != "Included in APP")
            {
                ppmp.Status = "Included in APP";
                ppmp.UpdatedAt = now;
            }
        }

        // SaveChanges is atomic and works with the configured SQL retry strategy.
        await _context.SaveChangesAsync();

        return BuildAPPResult(app, reviewedPPMPs.Count);
    }

    public async Task<GenerateAPPResultDto> AddReviewedPPMPsAsync(
        int appId,
        int addedBy)
    {
        // Load the existing APP and its categories/items.
        var app = await _context.APPs
            .Include(x => x.Categories)
                .ThenInclude(x => x.Items)
            .FirstOrDefaultAsync(x => x.APPId == appId);

        if (app == null)
        {
            throw new InvalidOperationException(
                "The APP record does not exist.");
        }

        // Do not modify an APP that has moved beyond Draft.
        if (app.Status != APPStatuses.Draft)
        {
            throw new InvalidOperationException(
                "Only Draft APP records can receive additional PPMPs.");
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(x => x.UserId == addedBy);

        if (user == null || !user.IsActive)
        {
            throw new InvalidOperationException(
                "The authenticated user does not exist or is inactive.");
        }

        // Find subsequently reviewed PPMPs for this APP's planning year.
        var reviewedPPMPs = await _context.PPMPs
            .Include(x => x.Items)
            .Include(x => x.Department)
            .Where(x =>
                x.PlanningYearId == app.PlanningYearId &&
                x.Status == "Approved by PBDC" &&
                x.PBDCStatus == "Approved")
            .ToListAsync();

        if (reviewedPPMPs.Count == 0)
        {
            throw new InvalidOperationException(
                "There are no additional reviewed PPMPs available for this APP.");
        }

        if (reviewedPPMPs.Any(x => x.Items.Count == 0))
        {
            throw new InvalidOperationException(
                "At least one reviewed PPMP has no items. " +
                "Please review the PPMP records before adding them.");
        }

        var ppmpItemIds = reviewedPPMPs
            .SelectMany(x => x.Items)
            .Select(x => x.PPMPItemId)
            .ToList();

        // Prevent a PPMP item from being linked to an APP more than once.
        var alreadyLinkedItemIds = await _context.APPItemSources
            .Where(x =>
                ppmpItemIds.Contains(x.PPMPItemId) &&
                x.APPItem.APPCategory.APPId == appId)
            .Select(x => x.PPMPItemId)
            .ToListAsync();

        if (alreadyLinkedItemIds.Count > 0)
        {
            throw new InvalidOperationException(
                "One or more reviewed PPMP items are already linked to an APP. " +
                "Please check their PPMP statuses and APP source records.");
        }

        var now = DateTime.UtcNow;

        // Add each PPMP item to its matching APP category.
        foreach (var ppmp in reviewedPPMPs)
        {
            foreach (var ppmpItem in ppmp.Items)
            {
                var appCategory = app.Categories
                    .FirstOrDefault(x =>
                        x.CategoryId == ppmpItem.CategoryId);

                // Create the category only if this APP does not have it yet.
                if (appCategory == null)
                {
                    appCategory = new APPCategory
                    {
                        CategoryId = ppmpItem.CategoryId,
                        TotalEstimatedBudget = 0,
                        Items = []
                    };

                    app.Categories.Add(appCategory);
                }

                // Keep the source PPMP item as a separate APP item.
                var appItem = CreateAPPItemFromPPMPItem(
                    ppmpItem,
                    ppmp.Department.DepartmentName);

                appCategory.Items.Add(appItem);

                appCategory.TotalEstimatedBudget +=
                    appItem.EstimatedBudget;
            }

            ppmp.Status = "Included in APP";
            ppmp.UpdatedAt = now;
        }

        // SaveChanges is atomic and works with the configured SQL retry strategy.
        await _context.SaveChangesAsync();

        return BuildAPPResult(app, reviewedPPMPs.Count);
    }

    public async Task<APPDetailDto> ReviseAsync(
        int appId,
        int revisedBy,
        string reason)
    {
        var app = await _context.APPs
            .FirstOrDefaultAsync(x => x.APPId == appId);
        if (app is null)
        {
            throw new KeyNotFoundException("The APP record does not exist.");
        }

        if (app.Status != APPStatuses.Approved)
        {
            throw new InvalidOperationException(
                "Only an approved APP can be revised.");
        }

        var normalizedReason = reason?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedReason))
        {
            throw new InvalidOperationException(
                "A reason is required to revise an APP.");
        }

        if (normalizedReason.Length > 2000)
        {
            throw new InvalidOperationException(
                "The revision reason cannot exceed 2000 characters.");
        }

        if (!await IsActiveProcurementStaffAsync(revisedBy))
        {
            throw new InvalidOperationException(
                "Only active Procurement Staff can revise an APP.");
        }

        app.RevisionNo++;
        app.RevisedReason = normalizedReason;
        if (app.APPType == "Final")
        {
            app.APPType = "Updated";
        }
        app.Status = APPStatuses.Draft;
        app.PreparedByUserId = null;
        app.PreparedAt = null;
        app.CAORecommendedByUserId = null;
        app.CAORecommendedAt = null;
        app.RecommendedByUserId = null;
        app.RecommendedAt = null;
        app.ApprovedByUserId = null;
        app.ApprovedAt = null;
        _context.APPApprovals.Add(new APPApproval
        {
            APPId = appId,
            ApprovedBy = revisedBy,
            ApprovalStage = "Revision",
            Action = "Revised",
            Remarks = normalizedReason,
            ActedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
        return await GetByIdAsync(appId)
            ?? throw new InvalidOperationException(
                "The APP was revised, but its details could not be retrieved.");
    }

    public async Task<APPDetailDto> UpdateAPPItemAsync(
        int appId,
        int appItemId,
        int updatedBy,
        UpdateAPPItemRequest request)
    {
        var app = await _context.APPs
            .Include(x => x.Categories)
                .ThenInclude(x => x.Items)
            .FirstOrDefaultAsync(x => x.APPId == appId);

        if (app == null)
        {
            throw new KeyNotFoundException("The APP record does not exist.");
        }

        if (app.Status != APPStatuses.Draft)
        {
            throw new InvalidOperationException(
                "Only a Draft APP can have its project details updated.");
        }

        var item = app.Categories
            .SelectMany(c => c.Items)
            .FirstOrDefault(i => i.APPItemId == appItemId);

        if (item == null)
        {
            throw new KeyNotFoundException("The APP item does not exist.");
        }

        item.PAPCode = request.PAPCode?.Trim();
        item.ObjectCode = request.ObjectCode?.Trim();
        item.ProcurementProjectName = string.IsNullOrWhiteSpace(request.ProcurementProjectName)
            ? item.ProcurementProjectName
            : request.ProcurementProjectName.Trim();
        item.GeneralDescription = request.GeneralDescription?.Trim();
        item.Classification = request.Classification?.Trim();
        item.ModeOfProcurement = request.ModeOfProcurement?.Trim();
        item.BidEvaluationCriteria = request.BidEvaluationCriteria?.Trim();
        item.IsEarlyProcurementActivity = request.IsEarlyProcurementActivity;
        item.IsPSDBMCSE = request.IsPSDBMCSE;
        item.MarginalizedSectorConsideration = request.MarginalizedSectorConsideration;
        item.GreenTechnicalSpecifications = request.GreenTechnicalSpecifications;
        item.TargetPRSubmissionDate = request.TargetPRSubmissionDate?.Trim();
        item.StartOfProcurementActivity = request.StartOfProcurementActivity?.Trim();
        item.EndOfProcurementActivity = request.EndOfProcurementActivity?.Trim();
        item.SourceOfFunds = request.SourceOfFunds?.Trim();
        item.MOOE = request.MOOE;
        item.CapitalOutlay = request.CapitalOutlay;
        item.MultiYearContractCost = request.MultiYearContractCost;
        item.LifeCycleCost = request.LifeCycleCost;
        item.ProcurementStrategyTools = request.ProcurementStrategyTools?.Trim();
        item.ProspectiveBidders = request.ProspectiveBidders?.Trim();
        item.PotentialObservers = request.PotentialObservers?.Trim();
        item.ProcurementAgent = request.ProcurementAgent?.Trim();
        item.CollaboratingEntities = request.CollaboratingEntities?.Trim();
        item.Remarks = request.Remarks?.Trim();
        item.IsUpdatedInRevision = app.RevisionNo > 1 || app.APPType == "Updated";

        await _context.SaveChangesAsync();

        return await GetByIdAsync(appId)
            ?? throw new InvalidOperationException(
                "The APP item was updated, but the APP details could not be retrieved.");
    }

    public async Task<APPDetailDto> DistributeAsync(
        int appId,
        int distributedBy,
        string recipientUnit,
        string? remarks)
    {
        var app = await _context.APPs
            .FirstOrDefaultAsync(x => x.APPId == appId);
        if (app is null)
        {
            throw new KeyNotFoundException("The APP record does not exist.");
        }

        if (app.Status != APPStatuses.Approved)
        {
            throw new InvalidOperationException(
                "Only an approved APP can be distributed.");
        }

        var normalizedRecipient = recipientUnit?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedRecipient))
        {
            throw new InvalidOperationException(
                "A recipient unit is required.");
        }

        if (normalizedRecipient.Length > 100)
        {
            throw new InvalidOperationException(
                "Recipient unit cannot exceed 100 characters.");
        }

        if (!await IsActiveProcurementStaffAsync(distributedBy))
        {
            throw new InvalidOperationException(
                "Only active Procurement Staff can distribute an APP.");
        }

        _context.APPDistributions.Add(new APPDistribution
        {
            APPId = appId,
            RecipientUnit = normalizedRecipient,
            DistributedBy = distributedBy,
            DistributedAt = DateTime.UtcNow,
            Remarks = remarks?.Trim()
        });

        await _context.SaveChangesAsync();
        return await GetByIdAsync(appId)
            ?? throw new InvalidOperationException(
                "The APP distribution was recorded, but its details could not be retrieved.");
    }

    public async Task<APPDetailDto> AcknowledgeDistributionAsync(
        int distributionId,
        int acknowledgedBy)
    {
        var distribution = await _context.APPDistributions
            .Include(x => x.APP)
            .FirstOrDefaultAsync(x => x.APPDistributionId == distributionId);
        if (distribution is null)
        {
            throw new KeyNotFoundException(
                "The APP distribution record does not exist.");
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(x => x.UserId == acknowledgedBy && x.IsActive);
        if (user is null)
        {
            throw new InvalidOperationException(
                "The acknowledging user does not exist or is inactive.");
        }

        var recipientDepartment = user.DepartmentId.HasValue
            ? await _context.Departments
                .AsNoTracking()
                .Where(x => x.DepartmentId == user.DepartmentId.Value)
                .Select(x => new { x.DepartmentCode, x.DepartmentName })
                .FirstOrDefaultAsync()
            : null;
        if (recipientDepartment is null ||
            (!string.Equals(
                 recipientDepartment.DepartmentCode,
                 distribution.RecipientUnit,
                 StringComparison.OrdinalIgnoreCase) &&
             !string.Equals(
                 recipientDepartment.DepartmentName,
                 distribution.RecipientUnit,
                 StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                "Only a user from the receiving unit can acknowledge this APP distribution.");
        }

        if (distribution.AcknowledgedAt.HasValue)
        {
            throw new InvalidOperationException(
                "This APP distribution has already been acknowledged.");
        }

        distribution.AcknowledgedBy = acknowledgedBy;
        distribution.AcknowledgedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return await GetByIdAsync(distribution.APPId)
            ?? throw new InvalidOperationException(
                "The APP acknowledgment was recorded, but its details could not be retrieved.");
    }

    private Task<bool> IsActiveProcurementStaffAsync(int userId) =>
        _context.Users
            .AnyAsync(user =>
                user.UserId == userId &&
                user.IsActive &&
                user.UserRoles.Any(userRole =>
                    userRole.Role.RoleName == "Procurement Staff"));

    public Task<APPDetailDto> MarkPreparedAsync(int appId, int preparedBy) =>
        RecordApprovalAsync(
            appId,
            preparedBy,
            APPApprovalRoles.PreparedBy,
            APPStatuses.Draft,
            APPStatuses.Prepared,
            (query, at) => query.ExecuteUpdateAsync(setters => setters
                .SetProperty(app => app.PreparedByUserId, preparedBy)
                .SetProperty(app => app.PreparedAt, at)
                .SetProperty(app => app.Status, APPStatuses.Prepared)));

    public Task<APPDetailDto> MarkRecommendedAsync(int appId, int recommendedBy) =>
        RecordApprovalAsync(
            appId,
            recommendedBy,
            APPApprovalRoles.RecommendedBy,
            APPStatuses.CAORecommended,
            APPStatuses.Recommended,
            (query, at) => query.ExecuteUpdateAsync(setters => setters
                .SetProperty(app => app.RecommendedByUserId, recommendedBy)
                .SetProperty(app => app.RecommendedAt, at)
                .SetProperty(app => app.Status, APPStatuses.Recommended)));

    public Task<APPDetailDto> MarkCAORecommendedAsync(int appId, int recommendedBy) =>
        RecordApprovalAsync(
            appId,
            recommendedBy,
            APPApprovalRoles.CAORecommendedBy,
            APPStatuses.Prepared,
            APPStatuses.CAORecommended,
            (query, at) => query.ExecuteUpdateAsync(setters => setters
                .SetProperty(app => app.CAORecommendedByUserId, recommendedBy)
                .SetProperty(app => app.CAORecommendedAt, at)
                .SetProperty(app => app.Status, APPStatuses.CAORecommended)));

    public Task<APPDetailDto> MarkApprovedAsync(int appId, int approvedBy) =>
        RecordApprovalAsync(
            appId,
            approvedBy,
            APPApprovalRoles.ApprovedBy,
            APPStatuses.Recommended,
            APPStatuses.Approved,
            (query, at) => query.ExecuteUpdateAsync(setters => setters
                .SetProperty(app => app.ApprovedByUserId, approvedBy)
                .SetProperty(app => app.ApprovedAt, at)
                .SetProperty(app => app.Status, APPStatuses.Approved)));

    private async Task<APPDetailDto> RecordApprovalAsync(
        int appId,
        int userId,
        string requiredRole,
        string expectedStatus,
        string nextStatus,
        Func<IQueryable<APPEntity>, DateTime, Task<int>> updateApproval)
    {
        var app = await _context.APPs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.APPId == appId);

        if (app is null)
        {
            throw new KeyNotFoundException("The APP record does not exist.");
        }

        if (app.Status != expectedStatus)
        {
            throw new InvalidOperationException(
                $"The APP must be in {expectedStatus} status before it can be marked {nextStatus}.");
        }

        var user = await _context.Users
            .Include(x => x.UserRoles)
                .ThenInclude(x => x.Role)
            .FirstOrDefaultAsync(x => x.UserId == userId);

        if (user is null || !user.IsActive)
        {
            throw new InvalidOperationException(
                "The authenticated user does not exist or is inactive.");
        }

        var allowedRoles = requiredRole switch
        {
            APPApprovalRoles.PreparedBy =>
                new[] { APPApprovalRoles.PreparedBy, "Procurement Staff" },
            APPApprovalRoles.CAORecommendedBy =>
                new[] { APPApprovalRoles.CAORecommendedBy },
            APPApprovalRoles.RecommendedBy =>
                new[] { APPApprovalRoles.RecommendedBy, "BAC" },
            APPApprovalRoles.ApprovedBy =>
                new[] { APPApprovalRoles.ApprovedBy, "Medical Center Chief" },
            _ => new[] { requiredRole }
        };
        if (!user.UserRoles.Any(x => allowedRoles.Contains(x.Role.RoleName)))
        {
            throw new InvalidOperationException(
                "The user does not have a role authorized for this APP approval stage.");
        }

        if (app.PreparedByUserId == userId ||
            app.CAORecommendedByUserId == userId ||
            app.RecommendedByUserId == userId ||
            app.ApprovedByUserId == userId)
        {
            throw new InvalidOperationException(
                "Each APP approval stage must be completed by a different user.");
        }

        var updateQuery = _context.APPs
            .Where(x =>
                x.APPId == appId &&
                x.Status == expectedStatus &&
                x.PreparedByUserId == app.PreparedByUserId &&
                x.CAORecommendedByUserId == app.CAORecommendedByUserId &&
                x.RecommendedByUserId == app.RecommendedByUserId &&
                x.ApprovedByUserId == app.ApprovedByUserId);
        var updatedCount = await updateApproval(updateQuery, DateTime.UtcNow);

        if (updatedCount == 0)
        {
            throw new InvalidOperationException(
                "The APP changed while this sign-off was being recorded. Reload it and try again.");
        }

        _context.APPApprovals.Add(new APPApproval
        {
            APPId = appId,
            ApprovedBy = userId,
            ApprovalStage = requiredRole,
            Action = nextStatus,
            ActedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();

        return await GetByIdAsync(appId)
            ?? throw new InvalidOperationException(
                "The APP approval was saved, but its details could not be retrieved.");
    }

    public async Task<APPDetailDto> RecordPostingAsync(
        int appId,
        int recordedBy,
        RecordAPPPostingRequest request)
    {
        var app = await _context.APPs
            .FirstOrDefaultAsync(x => x.APPId == appId)
            ?? throw new KeyNotFoundException($"APP {appId} was not found.");

        if (app.Status != APPStatuses.Approved)
        {
            throw new InvalidOperationException(
                "GPPB submission and Transparency / PhilGEPS posting can only be recorded after the APP is Approved.");
        }

        var normalizedReference = string.IsNullOrWhiteSpace(request.PostingReference)
            ? null
            : request.PostingReference.Trim();

        if (!request.GppbSubmittedAt.HasValue &&
            !request.TransparencyPostedAt.HasValue &&
            normalizedReference is null)
        {
            throw new InvalidOperationException(
                "Provide at least a GPPB submission date, Transparency / PhilGEPS posting date, or posting reference.");
        }

        if (normalizedReference is { Length: > 300 })
        {
            throw new InvalidOperationException(
                "Posting reference must not exceed 300 characters.");
        }

        app.GppbSubmittedAt = request.GppbSubmittedAt;
        app.TransparencyPostedAt = request.TransparencyPostedAt;
        app.PostingReference = normalizedReference;

        var parts = new List<string>();
        if (request.GppbSubmittedAt.HasValue)
            parts.Add($"GPPB submitted: {request.GppbSubmittedAt.Value:yyyy-MM-dd}");
        if (request.TransparencyPostedAt.HasValue)
            parts.Add($"Transparency/PhilGEPS posted: {request.TransparencyPostedAt.Value:yyyy-MM-dd}");
        if (normalizedReference is not null)
            parts.Add($"Ref: {normalizedReference}");

        _context.APPApprovals.Add(new APPApproval
        {
            APPId = app.APPId,
            ApprovalStage = "GPPB / Transparency Posting",
            Action = "Recorded",
            Remarks = string.Join(" | ", parts),
            ApprovedBy = recordedBy,
            ActedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();

        return await GetByIdAsync(appId)
            ?? throw new InvalidOperationException(
                "The APP posting record was saved, but its details could not be retrieved.");
    }

    private static APPItem CreateAPPItemFromPPMPItem(
        Drmc.Procurement.Domain.Entities.Procurement.PPMPItem ppmpItem,
        string endUser)
    {
        return new APPItem
        {
            ItemId = ppmpItem.ItemId,
            ItemCode = ppmpItem.ItemCode,
            ItemDescription = ppmpItem.ItemDescription,
            ItemType = ppmpItem.ItemType,
            Unit = ppmpItem.Unit,
            Specifications = ppmpItem.Specifications,
            PAPCode = ppmpItem.ItemCode,
            ProcurementProjectName = ppmpItem.ItemDescription,
            GeneralDescription = ppmpItem.GeneralDescriptionAndObjective,
            EndUser = endUser,
            Classification = ppmpItem.ProjectType,
            ModeOfProcurement = ppmpItem.RecommendedModeOfProcurement,
            StartOfProcurementActivity = ppmpItem.StartOfProcurementActivity,
            EndOfProcurementActivity = ppmpItem.EndOfProcurementActivity,
            SourceOfFunds = ppmpItem.SourceOfFunds,
            Remarks = ppmpItem.AttachedSupportingDocuments,
            TotalQuantity = ppmpItem.Quantity,
            EstimatedUnitPrice = ppmpItem.UnitPrice,
            EstimatedBudget = ppmpItem.EstimatedBudget,

            Sources =
            [
                new APPItemSource
                {
                    PPMPItemId = ppmpItem.PPMPItemId,
                    ContributedQuantity = ppmpItem.Quantity,
                    ContributedBudget = ppmpItem.EstimatedBudget
                }
            ]
        };
    }

    private static GenerateAPPResultDto BuildAPPResult(
        APPEntity app,
        int includedPPMPCount)
    {
        return new GenerateAPPResultDto
        {
            APPId = app.APPId,
            APPReference = app.APPReference,
            Status = app.Status,
            APPType = app.RevisedReason is null ? app.APPType : "Revised",
            IncludedPPMPCount = includedPPMPCount,
            CategoryCount = app.Categories.Count,
            ItemCount = app.Categories.Sum(
                category => category.Items.Count),
            TotalEstimatedBudget = app.Categories.Sum(
                category => category.TotalEstimatedBudget)
        };
    }

    private static APPDetailDto MapToDetailDto(APPEntity app)
    {
        return new APPDetailDto
        {
            APPId = app.APPId,
            PlanningYearId = app.PlanningYearId,
            CreatedBy = app.CreatedBy,
            APPReference = app.APPReference,
            Status = app.Status,
            APPType = app.APPType,
            RevisedReason = app.RevisedReason,
            RevisionNo = app.RevisionNo,
            TotalEstimatedBudget = app.Categories.Sum(
                category => category.TotalEstimatedBudget),
            TotalEPABudget = app.Categories
                .SelectMany(c => c.Items)
                .Where(i => i.IsEarlyProcurementActivity)
                .Sum(i => i.EstimatedBudget),
            TotalPSDBMCSEBudget = app.Categories
                .SelectMany(c => c.Items)
                .Where(i => i.IsPSDBMCSE)
                .Sum(i => i.EstimatedBudget),
            TotalCompetitiveBiddingBudget = app.Categories
                .SelectMany(c => c.Items)
                .Where(i => string.Equals(i.ModeOfProcurement, "Public Bidding", StringComparison.OrdinalIgnoreCase)
                         || string.Equals(i.ModeOfProcurement, "Competitive Bidding", StringComparison.OrdinalIgnoreCase))
                .Sum(i => i.EstimatedBudget),
            TotalAlternativeModesBudget = app.Categories
                .SelectMany(c => c.Items)
                .Where(i => !string.Equals(i.ModeOfProcurement, "Public Bidding", StringComparison.OrdinalIgnoreCase)
                         && !string.Equals(i.ModeOfProcurement, "Competitive Bidding", StringComparison.OrdinalIgnoreCase))
                .Sum(i => i.EstimatedBudget),
            TotalMOOE = app.Categories
                .SelectMany(c => c.Items)
                .Sum(i => i.MOOE ?? 0m),
            TotalCapitalOutlay = app.Categories
                .SelectMany(c => c.Items)
                .Sum(i => i.CapitalOutlay ?? 0m),
            CreatedAt = app.CreatedAt,
            ApprovedAt = app.ApprovedAt,
            GppbSubmittedAt = app.GppbSubmittedAt,
            TransparencyPostedAt = app.TransparencyPostedAt,
            PostingReference = app.PostingReference,
            PreparedByUserId = app.PreparedByUserId,
            PreparedByName = app.PreparedByUser?.FullName,
            PreparedByPosition = app.PreparedByUser?.Position,
            PreparedAt = app.PreparedAt,
            CAORecommendedByUserId = app.CAORecommendedByUserId,
            CAORecommendedByName = app.CAORecommendedByUser?.FullName,
            CAORecommendedByPosition = app.CAORecommendedByUser?.Position,
            CAORecommendedAt = app.CAORecommendedAt,
            RecommendedByUserId = app.RecommendedByUserId,
            RecommendedByName = app.RecommendedByUser?.FullName,
            RecommendedByPosition = app.RecommendedByUser?.Position,
            RecommendedAt = app.RecommendedAt,
            ApprovedByUserId = app.ApprovedByUserId,
            ApprovedByName = app.ApprovedByUser?.FullName,
            ApprovedByPosition = app.ApprovedByUser?.Position,
            Approvals = app.Approvals
                .OrderBy(x => x.ActedAt)
                .Select(x => new APPApprovalDto
                {
                    APPApprovalId = x.APPApprovalId,
                    ApprovalStage = x.ApprovalStage,
                    Action = x.Action,
                    Remarks = x.Remarks,
                    ApprovedBy = x.ApprovedBy,
                    ActedAt = x.ActedAt
                })
                .ToList(),
            Distributions = app.Distributions
                .OrderBy(x => x.DistributedAt)
                .Select(x => new APPDistributionDto
                {
                    APPDistributionId = x.APPDistributionId,
                    RecipientUnit = x.RecipientUnit,
                    DistributedAt = x.DistributedAt,
                    DistributedBy = x.DistributedBy,
                    AcknowledgedAt = x.AcknowledgedAt,
                    AcknowledgedBy = x.AcknowledgedBy,
                    Remarks = x.Remarks
                })
                .ToList(),

            Categories = app.Categories.Select(category =>
                new APPCategoryDto
                {
                    APPCategoryId = category.APPCategoryId,
                    CategoryId = category.CategoryId,
                    TotalEstimatedBudget =
                        category.TotalEstimatedBudget,

                    Items = category.Items.Select(item =>
                        new APPItemDto
                        {
                            APPItemId = item.APPItemId,
                            ItemId = item.ItemId,
                            ItemCode = item.ItemCode,
                            ItemDescription = item.ItemDescription,
                            ItemType = item.ItemType,
                            Unit = item.Unit,
                            Specifications = item.Specifications,
                            PAPCode = item.PAPCode,
                            ObjectCode = item.ObjectCode,
                            ProcurementProjectName = item.ProcurementProjectName,
                            GeneralDescription = item.GeneralDescription,
                            EndUser = item.EndUser,
                            Classification = item.Classification,
                            ModeOfProcurement = item.ModeOfProcurement,
                            BidEvaluationCriteria = item.BidEvaluationCriteria,
                            IsEarlyProcurementActivity = item.IsEarlyProcurementActivity,
                            IsPSDBMCSE = item.IsPSDBMCSE,
                            IsUpdatedInRevision = item.IsUpdatedInRevision,
                            MarginalizedSectorConsideration = item.MarginalizedSectorConsideration,
                            GreenTechnicalSpecifications = item.GreenTechnicalSpecifications,
                            TargetPRSubmissionDate = item.TargetPRSubmissionDate,
                            StartOfProcurementActivity = item.StartOfProcurementActivity,
                            EndOfProcurementActivity = item.EndOfProcurementActivity,
                            SourceOfFunds = item.SourceOfFunds,
                            MOOE = item.MOOE,
                            CapitalOutlay = item.CapitalOutlay,
                            MultiYearContractCost = item.MultiYearContractCost,
                            LifeCycleCost = item.LifeCycleCost,
                            ProcurementStrategyTools = item.ProcurementStrategyTools,
                            ProspectiveBidders = item.ProspectiveBidders,
                            PotentialObservers = item.PotentialObservers,
                            ProcurementAgent = item.ProcurementAgent,
                            CollaboratingEntities = item.CollaboratingEntities,
                            Remarks = item.Remarks,
                            TotalQuantity = item.TotalQuantity,
                            EstimatedUnitPrice =
                                item.EstimatedUnitPrice,
                            EstimatedBudget = item.EstimatedBudget,

                            Sources = item.Sources.Select(source =>
                                new APPItemSourceDto
                                {
                                    APPItemSourceId =
                                        source.APPItemSourceId,
                                    PPMPItemId = source.PPMPItemId,
                                    PPMPId =
                                        source.PPMPItem.PPMPId,
                                    PPMPReference =
                                        source.PPMPItem.PPMP.PPMPReference,
                                    ContributedQuantity =
                                        source.ContributedQuantity,
                                    ContributedBudget =
                                        source.ContributedBudget
                                }).ToList()
                        }).ToList()
                }).ToList()
        };
    }
}
