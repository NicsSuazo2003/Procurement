using Drmc.Procurement.Application.Features.ProcurementProjects.DTO;
using Drmc.Procurement.Application.Features.ProcurementProjects.Interfaces;
using Drmc.Procurement.Domain.Entities.Procurement;
using Drmc.Procurement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Drmc.Procurement.Infrastructure.Services.ProcurementProjects;

public class ProcurementProjectService(ApplicationDbContext context) : IProcurementProjectService
{
    public static decimal GetPreProcurementThreshold(string classification) =>
        classification.Trim().ToLowerInvariant() switch
        {
            "infrastructure" => 10_000_000m,
            "consulting services" or "consulting" => 2_000_000m,
            _ => 5_000_000m // Goods (DRMC 2026 RA 12009 / HOP-SOP-PRO-002 & HOP-GL-PRO-006/008/009)
        };

    public static string ResolveExecutionTrack(string modeOfProcurement)
    {
        var normalized = modeOfProcurement.Trim().ToLowerInvariant();
        if (normalized.Contains("public bidding") || normalized.Contains("competitive bidding"))
            return "Competitive Bidding";

        return "Alternative Mode";
    }

    public async Task<List<EligiblePurchaseRequestDto>> GetEligiblePurchaseRequestsAsync(
        int? planningYearId = null,
        CancellationToken cancellationToken = default)
    {
        var alreadyLinkedPrIds = await context.ProcurementProjectPurchaseRequests
            .AsNoTracking()
            .Where(l => l.ProcurementProject.Status != ProcurementProjectStatuses.Cancelled)
            .Select(l => l.PurchaseRequestId)
            .ToListAsync(cancellationToken);

        var query = context.PurchaseRequests
            .AsNoTracking()
            .Include(pr => pr.PlanningYear)
            .Include(pr => pr.APP)
            .Include(pr => pr.Department)
            .Include(pr => pr.Section)
            .Include(pr => pr.Items)
            .Where(pr =>
                pr.Status == PurchaseRequestStatuses.Approved &&
                !alreadyLinkedPrIds.Contains(pr.PurchaseRequestId));

        if (planningYearId.HasValue)
            query = query.Where(pr => pr.PlanningYearId == planningYearId.Value);

        var prs = await query
            .OrderByDescending(pr => pr.ApprovedAt ?? pr.CreatedAt)
            .ToListAsync(cancellationToken);

        return prs.Select(pr => new EligiblePurchaseRequestDto
        {
            PurchaseRequestId = pr.PurchaseRequestId,
            PRNumber = pr.PRNumber,
            PlanningYearId = pr.PlanningYearId,
            PlanningYear = pr.PlanningYear.Year,
            APPReference = pr.APP.APPReference,
            DepartmentName = pr.Department.DepartmentName,
            SectionName = pr.Section?.SectionName,
            Purpose = pr.Purpose,
            ALOBSNumber = pr.ALOBSNumber,
            FundSource = pr.FundSource,
            TotalEstimatedCost = pr.TotalEstimatedCost,
            ItemCount = pr.Items.Count,
            PrimaryModeOfProcurement = pr.Items
                .Select(i => i.ModeOfProcurement)
                .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m)) ?? "Public Bidding",
            ApprovedAt = pr.ApprovedAt
        }).ToList();
    }

    public async Task<List<ProcurementProjectListDto>> GetAllAsync(
        string? status = null,
        int? planningYearId = null,
        string? executionTrack = null,
        CancellationToken cancellationToken = default)
    {
        var query = context.ProcurementProjects
            .AsNoTracking()
            .Include(p => p.PlanningYear)
            .Include(p => p.LinkedPurchaseRequests)
                .ThenInclude(l => l.PurchaseRequest)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(p => p.Status == status.Trim());

        if (planningYearId.HasValue)
            query = query.Where(p => p.PlanningYearId == planningYearId.Value);

        if (!string.IsNullOrWhiteSpace(executionTrack))
            query = query.Where(p => p.ExecutionTrack == executionTrack.Trim());

        var projects = await query
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);

        return projects.Select(p => new ProcurementProjectListDto
        {
            ProcurementProjectId = p.ProcurementProjectId,
            ProjectCode = p.ProjectCode,
            ProjectTitle = p.ProjectTitle,
            ProjectClassification = p.ProjectClassification,
            PlanningYearId = p.PlanningYearId,
            PlanningYear = p.PlanningYear.Year,
            ModeOfProcurement = p.ModeOfProcurement,
            ExecutionTrack = p.ExecutionTrack,
            FundSource = p.FundSource,
            ApprovedBudget = p.ApprovedBudget,
            Status = p.Status,
            IsPreProcurementRequired = p.IsPreProcurementRequired,
            FailedBiddingCount = p.FailedBiddingCount,
            LinkedPRCount = p.LinkedPurchaseRequests.Count,
            LinkedPRNumbers = p.LinkedPurchaseRequests
                .Select(l => l.PurchaseRequest.PRNumber)
                .OrderBy(n => n)
                .ToList(),
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        }).ToList();
    }

    public async Task<ProcurementProjectDetailDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var project = await context.ProcurementProjects
            .AsNoTracking()
            .Include(p => p.PlanningYear)
            .Include(p => p.CreatedByUser)
            .Include(p => p.PreProcCompletedByUser)
            .Include(p => p.MandatoryReviewCompletedByUser)
            .Include(p => p.LinkedPurchaseRequests)
                .ThenInclude(l => l.PurchaseRequest)
                    .ThenInclude(pr => pr.Department)
            .Include(p => p.LinkedPurchaseRequests)
                .ThenInclude(l => l.PurchaseRequest)
                    .ThenInclude(pr => pr.Section)
            .Include(p => p.LinkedPurchaseRequests)
                .ThenInclude(l => l.PurchaseRequest)
                    .ThenInclude(pr => pr.Items)
            .FirstOrDefaultAsync(p => p.ProcurementProjectId == id, cancellationToken);

        if (project == null) return null;

        return MapDetail(project);
    }

    public async Task<ProcurementProjectDetailDto> CreateAsync(
        CreateProcurementProjectRequest request,
        int userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.ProjectTitle))
            throw new InvalidOperationException("Project Title is required.");

        if (request.PurchaseRequestIds == null || request.PurchaseRequestIds.Count == 0)
            throw new InvalidOperationException("Select at least one HoPE-Approved Purchase Request.");

        var distinctPrIds = request.PurchaseRequestIds.Distinct().ToList();

        var prs = await context.PurchaseRequests
            .Include(pr => pr.PlanningYear)
            .Where(pr => distinctPrIds.Contains(pr.PurchaseRequestId))
            .ToListAsync(cancellationToken);

        if (prs.Count != distinctPrIds.Count)
            throw new InvalidOperationException("One or more selected Purchase Requests were not found.");

        var nonApproved = prs.FirstOrDefault(pr => pr.Status != PurchaseRequestStatuses.Approved);
        if (nonApproved != null)
            throw new InvalidOperationException(
                $"{nonApproved.PRNumber} is not HoPE-Approved (current status: {nonApproved.Status}). Only Approved Purchase Requests can be converted into a Procurement Project.");

        var distinctYears = prs.Select(pr => pr.PlanningYearId).Distinct().ToList();
        if (distinctYears.Count > 1)
            throw new InvalidOperationException("All linked Purchase Requests must belong to the same Planning Year.");

        var alreadyLinked = await context.ProcurementProjectPurchaseRequests
            .AsNoTracking()
            .Include(l => l.PurchaseRequest)
            .Include(l => l.ProcurementProject)
            .FirstOrDefaultAsync(l =>
                distinctPrIds.Contains(l.PurchaseRequestId) &&
                l.ProcurementProject.Status != ProcurementProjectStatuses.Cancelled,
                cancellationToken);

        if (alreadyLinked != null)
            throw new InvalidOperationException(
                $"{alreadyLinked.PurchaseRequest.PRNumber} is already linked to active project {alreadyLinked.ProcurementProject.ProjectCode}.");

        var planningYear = prs[0].PlanningYear;
        var classification = string.IsNullOrWhiteSpace(request.ProjectClassification)
            ? "Goods"
            : request.ProjectClassification.Trim();
        var mode = string.IsNullOrWhiteSpace(request.ModeOfProcurement)
            ? "Public Bidding"
            : request.ModeOfProcurement.Trim();
        var executionTrack = ResolveExecutionTrack(mode);
        var approvedBudget = prs.Sum(pr => pr.TotalEstimatedCost);
        var fundSource = string.Join(", ",
            prs.Select(pr => pr.FundSource)
                .Where(f => !string.IsNullOrWhiteSpace(f))
                .Distinct());
        if (string.IsNullOrWhiteSpace(fundSource))
            fundSource = "GAA";

        var threshold = GetPreProcurementThreshold(classification);
        var isPreProcRequired =
            (executionTrack == "Competitive Bidding" && approvedBudget > threshold) ||
            request.ForcePreProcurement;

        var prefix = $"PROJ-{planningYear.Year}-";
        var existingCodes = await context.ProcurementProjects
            .AsNoTracking()
            .Where(p => p.ProjectCode.StartsWith(prefix))
            .Select(p => p.ProjectCode)
            .ToListAsync(cancellationToken);

        var maxSeq = 0;
        foreach (var code in existingCodes)
        {
            if (int.TryParse(code[prefix.Length..], out var parsed) && parsed > maxSeq)
                maxSeq = parsed;
        }

        var now = DateTime.UtcNow;
        var project = new ProcurementProject
        {
            ProjectCode = $"{prefix}{(maxSeq + 1):D4}",
            ProjectTitle = request.ProjectTitle.Trim(),
            ProjectClassification = classification,
            PlanningYearId = planningYear.PlanningYearId,
            ModeOfProcurement = mode,
            ExecutionTrack = executionTrack,
            FundSource = fundSource.Length > 150 ? fundSource[..150] : fundSource,
            ApprovedBudget = approvedBudget,
            IsPreProcurementRequired = isPreProcRequired,
            Status = isPreProcRequired
                ? ProcurementProjectStatuses.ForPreProcurement
                : ProcurementProjectStatuses.ReadyForExecution,
            CreatedByUserId = userId,
            CreatedAt = now,
            UpdatedAt = now
        };

        foreach (var pr in prs)
        {
            project.LinkedPurchaseRequests.Add(new ProcurementProjectPurchaseRequest
            {
                PurchaseRequestId = pr.PurchaseRequestId,
                LinkedAt = now
            });
        }

        context.ProcurementProjects.Add(project);
        await context.SaveChangesAsync(cancellationToken);

        return (await GetByIdAsync(project.ProcurementProjectId, cancellationToken))!;
    }

    public async Task<ProcurementProjectDetailDto> RecordPreProcurementAsync(
        int id,
        int userId,
        RecordPreProcurementRequest request,
        CancellationToken cancellationToken = default)
    {
        var project = await LoadForActionAsync(id, cancellationToken);
        if (project.Status != ProcurementProjectStatuses.ForPreProcurement &&
            project.Status != ProcurementProjectStatuses.NeedsRevision)
        {
            throw new InvalidOperationException(
                "Pre-Procurement Conference can only be recorded for projects awaiting Pre-Procurement or Revision.");
        }

        if (string.IsNullOrWhiteSpace(request.Attendees))
            throw new InvalidOperationException("List of Pre-Procurement Conference attendees is required.");

        var outcome = request.Outcome?.Trim();
        if (!string.Equals(outcome, "Proceed", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(outcome, "NeedsRevision", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Outcome must be 'Proceed' or 'NeedsRevision'.");
        }

        var isProceed = string.Equals(outcome, "Proceed", StringComparison.OrdinalIgnoreCase);
        if (isProceed &&
            (!request.SpecsConfirmed || !request.ABCVerified || !request.BiddingDocsReady || !request.ScheduleConfirmed))
        {
            throw new InvalidOperationException(
                "All four Pre-Procurement readiness items (Specs, ABC/ALOBS, Bidding Docs, and Schedule) must be confirmed before proceeding to execution.");
        }

        project.PreProcConferenceDate = request.ConferenceDate;
        project.PreProcVenue = string.IsNullOrWhiteSpace(request.Venue) ? null : request.Venue.Trim();
        project.PreProcAttendees = request.Attendees.Trim();
        project.PreProcSpecsConfirmed = request.SpecsConfirmed;
        project.PreProcABCVerified = request.ABCVerified;
        project.PreProcBiddingDocsReady = request.BiddingDocsReady;
        project.PreProcScheduleConfirmed = request.ScheduleConfirmed;
        project.PreProcNotes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        project.PreProcOutcome = isProceed ? "Proceed" : "NeedsRevision";
        project.PreProcCompletedByUserId = userId;
        project.PreProcCompletedAt = DateTime.UtcNow;
        project.Status = isProceed
            ? ProcurementProjectStatuses.ReadyForExecution
            : ProcurementProjectStatuses.NeedsRevision;
        project.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(id, cancellationToken))!;
    }

    public async Task<ProcurementProjectDetailDto> WaivePreProcurementAsync(
        int id,
        int userId,
        CancellationToken cancellationToken = default)
    {
        var project = await LoadForActionAsync(id, cancellationToken);
        if (project.Status != ProcurementProjectStatuses.ForPreProcurement)
            throw new InvalidOperationException("Only projects awaiting Pre-Procurement can be waived.");

        var threshold = GetPreProcurementThreshold(project.ProjectClassification);
        if (project.ExecutionTrack == "Competitive Bidding" && project.ApprovedBudget > threshold)
        {
            throw new InvalidOperationException(
                $"Pre-Procurement Conference is mandatory under RA 12009 because the ABC ({project.ApprovedBudget:N2}) exceeds the {project.ProjectClassification} threshold ({threshold:N2}).");
        }

        project.IsPreProcurementRequired = false;
        project.PreProcOutcome = "Waived (Below Threshold)";
        project.PreProcCompletedByUserId = userId;
        project.PreProcCompletedAt = DateTime.UtcNow;
        project.Status = ProcurementProjectStatuses.ReadyForExecution;
        project.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(id, cancellationToken))!;
    }

    public async Task<ProcurementProjectDetailDto> ResubmitForPreProcurementAsync(
        int id,
        int userId,
        CancellationToken cancellationToken = default)
    {
        var project = await LoadForActionAsync(id, cancellationToken);
        if (project.Status != ProcurementProjectStatuses.NeedsRevision)
            throw new InvalidOperationException("Only projects in 'Needs Revision' status can be resubmitted for Pre-Procurement.");

        project.Status = ProcurementProjectStatuses.ForPreProcurement;
        project.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(id, cancellationToken))!;
    }

    public async Task<ProcurementProjectDetailDto> RecordFailedBiddingAsync(
        int id,
        int userId,
        RecordFailedBiddingRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new InvalidOperationException("Reason for failed bidding is required.");

        var project = await LoadForActionAsync(id, cancellationToken);
        if (project.Status != ProcurementProjectStatuses.ReadyForExecution &&
            project.Status != ProcurementProjectStatuses.BiddingFailed)
        {
            throw new InvalidOperationException(
                "Failed bidding can only be recorded for projects currently in execution or re-bidding.");
        }

        project.FailedBiddingCount += 1;
        project.LastFailedBiddingDate = request.FailedDate;
        project.LastFailedBiddingReason = request.Reason.Trim();
        project.Status = project.FailedBiddingCount >= 2
            ? ProcurementProjectStatuses.MandatoryReview
            : ProcurementProjectStatuses.BiddingFailed;
        project.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(id, cancellationToken))!;
    }

    public async Task<ProcurementProjectDetailDto> StartRebiddingAsync(
        int id,
        int userId,
        CancellationToken cancellationToken = default)
    {
        var project = await LoadForActionAsync(id, cancellationToken);
        if (project.Status != ProcurementProjectStatuses.BiddingFailed)
            throw new InvalidOperationException("Only 1st-failure projects can proceed directly to re-bidding.");

        project.Status = ProcurementProjectStatuses.ReadyForExecution;
        project.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(id, cancellationToken))!;
    }

    public async Task<ProcurementProjectDetailDto> CompleteMandatoryReviewAsync(
        int id,
        int userId,
        CompleteMandatoryReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Findings))
            throw new InvalidOperationException("Mandatory review findings are required.");

        var project = await LoadForActionAsync(id, cancellationToken);
        if (project.Status != ProcurementProjectStatuses.MandatoryReview)
            throw new InvalidOperationException("This project is not currently awaiting Mandatory Review.");

        var action = request.Action?.Trim() ?? string.Empty;
        switch (action)
        {
            case "RebidSameTerms":
                project.Status = ProcurementProjectStatuses.ReadyForExecution;
                break;
            case "ReviseSpecsOrABC":
                project.Status = ProcurementProjectStatuses.NeedsRevision;
                break;
            case "ShiftToNegotiatedTwoFailed":
                project.ModeOfProcurement = "Negotiated Procurement - Two Failed Biddings";
                project.ExecutionTrack = "Alternative Mode";
                project.Status = ProcurementProjectStatuses.ReadyForExecution;
                break;
            default:
                throw new InvalidOperationException(
                    "Invalid mandatory review action. Choose RebidSameTerms, ReviseSpecsOrABC, or ShiftToNegotiatedTwoFailed.");
        }

        project.MandatoryReviewDate = request.ReviewDate;
        project.MandatoryReviewFindings = request.Findings.Trim();
        project.MandatoryReviewAction = action;
        project.MandatoryReviewCompletedByUserId = userId;
        project.MandatoryReviewCompletedAt = DateTime.UtcNow;
        project.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(id, cancellationToken))!;
    }

    public async Task<ProcurementProjectDetailDto> CancelAsync(
        int id,
        int userId,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        var project = await LoadForActionAsync(id, cancellationToken);
        if (project.Status == ProcurementProjectStatuses.Cancelled)
            throw new InvalidOperationException("This Procurement Project is already cancelled.");

        project.Status = ProcurementProjectStatuses.Cancelled;
        if (!string.IsNullOrWhiteSpace(reason))
            project.PreProcNotes = string.IsNullOrWhiteSpace(project.PreProcNotes)
                ? $"Cancelled: {reason.Trim()}"
                : $"{project.PreProcNotes}\nCancelled: {reason.Trim()}";
        project.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(id, cancellationToken))!;
    }

    private async Task<ProcurementProject> LoadForActionAsync(
        int id,
        CancellationToken cancellationToken)
    {
        return await context.ProcurementProjects
            .FirstOrDefaultAsync(p => p.ProcurementProjectId == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Procurement Project #{id} was not found.");
    }

    private static ProcurementProjectDetailDto MapDetail(ProcurementProject p) => new()
    {
        ProcurementProjectId = p.ProcurementProjectId,
        ProjectCode = p.ProjectCode,
        ProjectTitle = p.ProjectTitle,
        ProjectClassification = p.ProjectClassification,
        PlanningYearId = p.PlanningYearId,
        PlanningYear = p.PlanningYear.Year,
        ModeOfProcurement = p.ModeOfProcurement,
        ExecutionTrack = p.ExecutionTrack,
        FundSource = p.FundSource,
        ApprovedBudget = p.ApprovedBudget,
        Status = p.Status,
        IsPreProcurementRequired = p.IsPreProcurementRequired,
        PreProcurementThreshold = GetPreProcurementThreshold(p.ProjectClassification),
        PreProcConferenceDate = p.PreProcConferenceDate,
        PreProcVenue = p.PreProcVenue,
        PreProcAttendees = p.PreProcAttendees,
        PreProcSpecsConfirmed = p.PreProcSpecsConfirmed,
        PreProcABCVerified = p.PreProcABCVerified,
        PreProcBiddingDocsReady = p.PreProcBiddingDocsReady,
        PreProcScheduleConfirmed = p.PreProcScheduleConfirmed,
        PreProcNotes = p.PreProcNotes,
        PreProcOutcome = p.PreProcOutcome,
        PreProcCompletedByName = p.PreProcCompletedByUser?.FullName,
        PreProcCompletedAt = p.PreProcCompletedAt,
        FailedBiddingCount = p.FailedBiddingCount,
        LastFailedBiddingDate = p.LastFailedBiddingDate,
        LastFailedBiddingReason = p.LastFailedBiddingReason,
        MandatoryReviewDate = p.MandatoryReviewDate,
        MandatoryReviewFindings = p.MandatoryReviewFindings,
        MandatoryReviewAction = p.MandatoryReviewAction,
        MandatoryReviewCompletedByName = p.MandatoryReviewCompletedByUser?.FullName,
        MandatoryReviewCompletedAt = p.MandatoryReviewCompletedAt,
        CreatedByName = p.CreatedByUser.FullName,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt,
        LinkedPurchaseRequests = p.LinkedPurchaseRequests
            .Select(l => new LinkedPurchaseRequestSummaryDto
            {
                PurchaseRequestId = l.PurchaseRequestId,
                PRNumber = l.PurchaseRequest.PRNumber,
                DepartmentName = l.PurchaseRequest.Department.DepartmentName,
                SectionName = l.PurchaseRequest.Section?.SectionName,
                Purpose = l.PurchaseRequest.Purpose,
                ALOBSNumber = l.PurchaseRequest.ALOBSNumber,
                FundSource = l.PurchaseRequest.FundSource,
                TotalEstimatedCost = l.PurchaseRequest.TotalEstimatedCost,
                ItemCount = l.PurchaseRequest.Items.Count
            })
            .OrderBy(x => x.PRNumber)
            .ToList(),
        Items = p.LinkedPurchaseRequests
            .SelectMany(l => l.PurchaseRequest.Items.Select(i => new ProjectConsolidatedItemDto
            {
                PurchaseRequestItemId = i.PurchaseRequestItemId,
                PRNumber = l.PurchaseRequest.PRNumber,
                StockNo = i.StockNo,
                Unit = i.Unit,
                ItemDescription = i.ItemDescription,
                ModeOfProcurement = i.ModeOfProcurement,
                Quantity = i.Quantity,
                EstimatedUnitCost = i.EstimatedUnitCost,
                EstimatedTotalCost = i.EstimatedTotalCost
            }))
            .OrderBy(i => i.PRNumber)
            .ThenBy(i => i.PurchaseRequestItemId)
            .ToList()
    };
}
