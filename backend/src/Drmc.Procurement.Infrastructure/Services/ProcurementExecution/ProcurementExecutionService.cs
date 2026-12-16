using Drmc.Procurement.Application.Features.ProcurementExecution.DTO;
using Drmc.Procurement.Application.Features.ProcurementExecution.Interfaces;
using Drmc.Procurement.Domain.Entities.Procurement;
using Drmc.Procurement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Drmc.Procurement.Infrastructure.Services.ProcurementExecution;

public class ProcurementExecutionService(ApplicationDbContext context) : IProcurementExecutionService
{
    public async Task<List<ReadyProjectForExecutionDto>> GetReadyProjectsAsync(
        CancellationToken cancellationToken = default)
    {
        var activeProjectIds = await context.ProcurementExecutions
            .AsNoTracking()
            .Where(e => e.Status != ProcurementExecutionStatuses.Failed)
            .Select(e => e.ProcurementProjectId)
            .ToListAsync(cancellationToken);

        var projects = await context.ProcurementProjects
            .AsNoTracking()
            .Include(p => p.PlanningYear)
            .Include(p => p.LinkedPurchaseRequests)
                .ThenInclude(l => l.PurchaseRequest)
            .Where(p =>
                p.Status == ProcurementProjectStatuses.ReadyForExecution &&
                !activeProjectIds.Contains(p.ProcurementProjectId))
            .OrderByDescending(p => p.UpdatedAt)
            .ToListAsync(cancellationToken);

        return projects.Select(p => new ReadyProjectForExecutionDto
        {
            ProcurementProjectId = p.ProcurementProjectId,
            ProjectCode = p.ProjectCode,
            ProjectTitle = p.ProjectTitle,
            PlanningYear = p.PlanningYear.Year,
            ModeOfProcurement = p.ModeOfProcurement,
            ExecutionTrack = p.ExecutionTrack,
            FundSource = p.FundSource,
            ApprovedBudget = p.ApprovedBudget,
            FailedBiddingCount = p.FailedBiddingCount,
            LinkedPRNumbers = p.LinkedPurchaseRequests
                .Select(l => l.PurchaseRequest.PRNumber)
                .OrderBy(n => n)
                .ToList()
        }).ToList();
    }

    public async Task<List<ProcurementExecutionListDto>> GetAllAsync(
        string? status = null,
        string? executionTrack = null,
        CancellationToken cancellationToken = default)
    {
        var query = context.ProcurementExecutions
            .AsNoTracking()
            .Include(e => e.ProcurementProject)
                .ThenInclude(p => p.PlanningYear)
            .Include(e => e.SupplierBids)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(e => e.Status == status.Trim());

        if (!string.IsNullOrWhiteSpace(executionTrack))
            query = query.Where(e => e.ExecutionTrack == executionTrack.Trim());

        var rows = await query
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync(cancellationToken);

        return rows.Select(e =>
        {
            var winner = e.SelectedSupplierBidId.HasValue
                ? e.SupplierBids.FirstOrDefault(b => b.SupplierBidId == e.SelectedSupplierBidId.Value)
                : e.SupplierBids.FirstOrDefault(b => b.IsLowestCalculatedResponsive);

            return new ProcurementExecutionListDto
            {
                ProcurementExecutionId = e.ProcurementExecutionId,
                ProcurementProjectId = e.ProcurementProjectId,
                ProjectCode = e.ProcurementProject.ProjectCode,
                ProjectTitle = e.ProcurementProject.ProjectTitle,
                PlanningYear = e.ProcurementProject.PlanningYear.Year,
                ReferenceNumber = e.ReferenceNumber,
                ModeOfProcurement = e.ProcurementProject.ModeOfProcurement,
                ExecutionTrack = e.ExecutionTrack,
                RoundNo = e.RoundNo,
                Status = e.Status,
                ApprovedBudget = e.ProcurementProject.ApprovedBudget,
                AwardedAmount = e.AwardedAmount,
                BidCount = e.SupplierBids.Count,
                WinningSupplierName = winner?.SupplierName,
                PhilGEPSReferenceNo = e.PhilGEPSReferenceNo,
                NOANumber = e.NOANumber,
                CreatedAt = e.CreatedAt
            };
        }).ToList();
    }

    public async Task<ProcurementExecutionDetailDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var execution = await context.ProcurementExecutions
            .AsNoTracking()
            .Include(e => e.ProcurementProject)
                .ThenInclude(p => p.PlanningYear)
            .Include(e => e.ProcurementProject)
                .ThenInclude(p => p.LinkedPurchaseRequests)
                    .ThenInclude(l => l.PurchaseRequest)
                        .ThenInclude(pr => pr.APP)
            .Include(e => e.ProcurementProject)
                .ThenInclude(p => p.LinkedPurchaseRequests)
                    .ThenInclude(l => l.PurchaseRequest)
                        .ThenInclude(pr => pr.Items)
            .Include(e => e.CreatedByUser)
            .Include(e => e.PostQualByUser)
            .Include(e => e.BACRecommendedByUser)
            .Include(e => e.AwardedByUser)
            .Include(e => e.SupplierBids)
            .FirstOrDefaultAsync(e => e.ProcurementExecutionId == id, cancellationToken);

        return execution == null ? null : MapDetail(execution);
    }

    public async Task<ProcurementExecutionDetailDto> StartExecutionAsync(
        StartProcurementExecutionRequest request,
        int userId,
        CancellationToken cancellationToken = default)
    {
        var project = await context.ProcurementProjects
            .Include(p => p.PlanningYear)
            .FirstOrDefaultAsync(p => p.ProcurementProjectId == request.ProcurementProjectId, cancellationToken)
            ?? throw new KeyNotFoundException($"Procurement Project #{request.ProcurementProjectId} was not found.");

        if (project.Status != ProcurementProjectStatuses.ReadyForExecution)
            throw new InvalidOperationException(
                $"Only projects in 'Ready for Execution' status can start Bidding / Canvassing (current status: {project.Status}).");

        var hasActive = await context.ProcurementExecutions
            .AsNoTracking()
            .AnyAsync(e =>
                e.ProcurementProjectId == project.ProcurementProjectId &&
                e.Status != ProcurementExecutionStatuses.Failed,
                cancellationToken);

        if (hasActive)
            throw new InvalidOperationException(
                $"Project {project.ProjectCode} already has an active Bidding / Canvassing execution.");

        var priorRounds = await context.ProcurementExecutions
            .AsNoTracking()
            .CountAsync(e => e.ProcurementProjectId == project.ProcurementProjectId, cancellationToken);

        var isBidding = string.Equals(project.ExecutionTrack, "Competitive Bidding", StringComparison.OrdinalIgnoreCase);
        var prefix = isBidding
            ? $"ITB-{project.PlanningYear.Year}-"
            : $"RFQ-{project.PlanningYear.Year}-";

        var existingRefs = await context.ProcurementExecutions
            .AsNoTracking()
            .Where(e => e.ReferenceNumber.StartsWith(prefix))
            .Select(e => e.ReferenceNumber)
            .ToListAsync(cancellationToken);

        var maxSeq = 0;
        foreach (var r in existingRefs)
        {
            if (int.TryParse(r[prefix.Length..], out var parsed) && parsed > maxSeq)
                maxSeq = parsed;
        }

        var now = DateTime.UtcNow;
        var execution = new Domain.Entities.Procurement.ProcurementExecution
        {
            ProcurementProjectId = project.ProcurementProjectId,
            ReferenceNumber = $"{prefix}{(maxSeq + 1):D4}",
            ExecutionTrack = project.ExecutionTrack,
            RoundNo = priorRounds + 1,
            Status = ProcurementExecutionStatuses.PostingAndSolicitation,
            PhilGEPSReferenceNo = string.IsNullOrWhiteSpace(request.PhilGEPSReferenceNo) ? null : request.PhilGEPSReferenceNo.Trim(),
            PostingDate = request.PostingDate ?? now,
            PreBidConferenceDate = request.PreBidConferenceDate,
            SubmissionDeadline = request.SubmissionDeadline,
            OpeningDate = request.OpeningDate,
            SolicitationNotes = string.IsNullOrWhiteSpace(request.SolicitationNotes) ? null : request.SolicitationNotes.Trim(),
            CreatedByUserId = userId,
            CreatedAt = now,
            UpdatedAt = now
        };

        context.ProcurementExecutions.Add(execution);
        await context.SaveChangesAsync(cancellationToken);

        return (await GetByIdAsync(execution.ProcurementExecutionId, cancellationToken))!;
    }

    public async Task<ProcurementExecutionDetailDto> AddSupplierBidAsync(
        int executionId,
        AddSupplierBidRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.SupplierName))
            throw new InvalidOperationException("Supplier / Bidder Name is required.");

        if (request.QuotedAmount <= 0)
            throw new InvalidOperationException("Quoted / Bid Amount must be greater than zero.");

        var execution = await context.ProcurementExecutions
            .Include(e => e.ProcurementProject)
            .FirstOrDefaultAsync(e => e.ProcurementExecutionId == executionId, cancellationToken)
            ?? throw new KeyNotFoundException($"Procurement Execution #{executionId} was not found.");

        if (execution.Status is not (ProcurementExecutionStatuses.PostingAndSolicitation or ProcurementExecutionStatuses.OpeningAndEvaluation))
            throw new InvalidOperationException("Supplier quotations / bids can only be added during Posting & Solicitation or Opening & Evaluation.");

        var exceedsAbc = request.QuotedAmount > execution.ProcurementProject.ApprovedBudget;
        var isCompliant = request.IsEligibleAndCompliant && !exceedsAbc;
        var disqReason = request.DisqualificationReason?.Trim();
        if (exceedsAbc && string.IsNullOrWhiteSpace(disqReason))
        {
            disqReason = $"Quoted amount ({request.QuotedAmount:N2}) exceeds Approved Budget for the Contract (ABC: {execution.ProcurementProject.ApprovedBudget:N2}).";
        }

        var bid = new SupplierBid
        {
            ProcurementExecutionId = executionId,
            SupplierName = request.SupplierName.Trim(),
            SupplierAddress = string.IsNullOrWhiteSpace(request.SupplierAddress) ? null : request.SupplierAddress.Trim(),
            SupplierContact = string.IsNullOrWhiteSpace(request.SupplierContact) ? null : request.SupplierContact.Trim(),
            PhilGEPSRegistrationNo = string.IsNullOrWhiteSpace(request.PhilGEPSRegistrationNo) ? null : request.PhilGEPSRegistrationNo.Trim(),
            QuotedAmount = Math.Round(request.QuotedAmount, 2, MidpointRounding.AwayFromZero),
            DeliveryDays = request.DeliveryDays,
            IsEligibleAndCompliant = isCompliant,
            DisqualificationReason = isCompliant ? null : disqReason,
            IsLowestCalculatedResponsive = false,
            SubmittedAt = DateTime.UtcNow,
            Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim()
        };

        context.SupplierBids.Add(bid);
        execution.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);

        return (await GetByIdAsync(executionId, cancellationToken))!;
    }

    public async Task<ProcurementExecutionDetailDto> DeleteSupplierBidAsync(
        int executionId,
        int bidId,
        CancellationToken cancellationToken = default)
    {
        var execution = await context.ProcurementExecutions
            .Include(e => e.SupplierBids)
            .FirstOrDefaultAsync(e => e.ProcurementExecutionId == executionId, cancellationToken)
            ?? throw new KeyNotFoundException($"Procurement Execution #{executionId} was not found.");

        if (execution.Status is not (ProcurementExecutionStatuses.PostingAndSolicitation or ProcurementExecutionStatuses.OpeningAndEvaluation))
            throw new InvalidOperationException("Quotations / bids can only be removed before Post-Qualification.");

        var bid = execution.SupplierBids.FirstOrDefault(b => b.SupplierBidId == bidId)
            ?? throw new KeyNotFoundException($"Supplier bid #{bidId} was not found.");

        context.SupplierBids.Remove(bid);
        execution.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);

        return (await GetByIdAsync(executionId, cancellationToken))!;
    }

    public async Task<ProcurementExecutionDetailDto> AdvanceToOpeningAndEvaluationAsync(
        int executionId,
        CancellationToken cancellationToken = default)
    {
        var execution = await context.ProcurementExecutions
            .Include(e => e.SupplierBids)
            .FirstOrDefaultAsync(e => e.ProcurementExecutionId == executionId, cancellationToken)
            ?? throw new KeyNotFoundException($"Procurement Execution #{executionId} was not found.");

        if (execution.Status != ProcurementExecutionStatuses.PostingAndSolicitation)
            throw new InvalidOperationException("Only executions in Posting & Solicitation can advance to Opening & Evaluation.");

        if (execution.SupplierBids.Count == 0)
            throw new InvalidOperationException("Record at least one Supplier Quotation / Bid before opening evaluation (or declare Failed Bidding if no bids were received).");

        execution.Status = ProcurementExecutionStatuses.OpeningAndEvaluation;
        execution.OpeningDate ??= DateTime.UtcNow;
        execution.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(executionId, cancellationToken))!;
    }

    public async Task<ProcurementExecutionDetailDto> RecordPostQualificationAsync(
        int executionId,
        int userId,
        RecordPostQualificationRequest request,
        CancellationToken cancellationToken = default)
    {
        var execution = await context.ProcurementExecutions
            .Include(e => e.ProcurementProject)
            .Include(e => e.SupplierBids)
            .FirstOrDefaultAsync(e => e.ProcurementExecutionId == executionId, cancellationToken)
            ?? throw new KeyNotFoundException($"Procurement Execution #{executionId} was not found.");

        if (execution.Status is not (ProcurementExecutionStatuses.OpeningAndEvaluation or ProcurementExecutionStatuses.PostQualification))
            throw new InvalidOperationException("Post-Qualification can only be recorded during Opening & Evaluation or Post-Qualification.");

        var bid = execution.SupplierBids.FirstOrDefault(b => b.SupplierBidId == request.SupplierBidId)
            ?? throw new KeyNotFoundException($"Supplier bid #{request.SupplierBidId} was not found.");

        if (request.Passed)
        {
            if (bid.QuotedAmount > execution.ProcurementProject.ApprovedBudget)
                throw new InvalidOperationException("A bid exceeding the Approved Budget for the Contract (ABC) cannot pass Post-Qualification under RA 12009.");

            if (!bid.IsEligibleAndCompliant)
                throw new InvalidOperationException("A disqualified / non-compliant bid cannot pass Post-Qualification.");

            foreach (var b in execution.SupplierBids)
                b.IsLowestCalculatedResponsive = b.SupplierBidId == bid.SupplierBidId;

            execution.SelectedSupplierBidId = bid.SupplierBidId;
            execution.Status = ProcurementExecutionStatuses.ForBACResolution;
        }
        else
        {
            bid.IsEligibleAndCompliant = false;
            bid.IsLowestCalculatedResponsive = false;
            bid.DisqualificationReason = string.IsNullOrWhiteSpace(request.Remarks)
                ? "Post-disqualified during TWG / BAC Post-Qualification."
                : request.Remarks.Trim();
            execution.SelectedSupplierBidId = null;
            execution.Status = ProcurementExecutionStatuses.OpeningAndEvaluation;
        }

        execution.PostQualDate = request.PostQualDate;
        execution.PostQualPassed = request.Passed;
        execution.PostQualRemarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim();
        execution.PostQualByUserId = userId;
        execution.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(executionId, cancellationToken))!;
    }

    public async Task<ProcurementExecutionDetailDto> ApproveBACResolutionAsync(
        int executionId,
        int userId,
        ApproveBACResolutionRequest request,
        CancellationToken cancellationToken = default)
    {
        var execution = await context.ProcurementExecutions
            .Include(e => e.ProcurementProject)
                .ThenInclude(p => p.PlanningYear)
            .FirstOrDefaultAsync(e => e.ProcurementExecutionId == executionId, cancellationToken)
            ?? throw new KeyNotFoundException($"Procurement Execution #{executionId} was not found.");

        if (execution.Status != ProcurementExecutionStatuses.ForBACResolution)
            throw new InvalidOperationException("Only post-qualified executions awaiting BAC Resolution can be recommended here.");

        var year = execution.ProcurementProject.PlanningYear.Year;
        var resNo = string.IsNullOrWhiteSpace(request.BACResolutionNumber)
            ? await GenerateNextNumberAsync("BAC-RES", year, isNoa: false, cancellationToken)
            : request.BACResolutionNumber.Trim();

        execution.BACResolutionNumber = resNo;
        execution.BACResolutionDate = request.ResolutionDate;
        execution.BACResolutionRemarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim();
        execution.BACRecommendedByUserId = userId;
        execution.BACRecommendedAt = DateTime.UtcNow;
        execution.Status = ProcurementExecutionStatuses.ForHoPENOA;
        execution.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(executionId, cancellationToken))!;
    }

    public async Task<ProcurementExecutionDetailDto> IssueNOAAsync(
        int executionId,
        int userId,
        IssueNOARequest request,
        CancellationToken cancellationToken = default)
    {
        var execution = await context.ProcurementExecutions
            .Include(e => e.ProcurementProject)
                .ThenInclude(p => p.PlanningYear)
            .Include(e => e.SupplierBids)
            .FirstOrDefaultAsync(e => e.ProcurementExecutionId == executionId, cancellationToken)
            ?? throw new KeyNotFoundException($"Procurement Execution #{executionId} was not found.");

        if (execution.Status != ProcurementExecutionStatuses.ForHoPENOA)
            throw new InvalidOperationException("Only executions with an approved BAC Resolution can receive a HoPE Notice of Award.");

        var winner = execution.SupplierBids.FirstOrDefault(b => b.SupplierBidId == execution.SelectedSupplierBidId)
            ?? throw new InvalidOperationException("No post-qualified winning supplier bid is selected.");

        var year = execution.ProcurementProject.PlanningYear.Year;
        var noaNo = string.IsNullOrWhiteSpace(request.NOANumber)
            ? await GenerateNextNumberAsync("NOA", year, isNoa: true, cancellationToken)
            : request.NOANumber.Trim();

        execution.NOANumber = noaNo;
        execution.NOADate = request.NOADate;
        execution.AwardedAmount = winner.QuotedAmount;
        execution.NOARemarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim();
        execution.AwardedByUserId = userId;
        execution.AwardedAt = DateTime.UtcNow;
        execution.Status = ProcurementExecutionStatuses.Awarded;
        execution.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(executionId, cancellationToken))!;
    }

    public async Task<ProcurementExecutionDetailDto> DeclareFailedAsync(
        int executionId,
        int userId,
        DeclareExecutionFailedRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new InvalidOperationException("Reason for declaring failed bidding / canvassing is required.");

        var execution = await context.ProcurementExecutions
            .Include(e => e.ProcurementProject)
            .FirstOrDefaultAsync(e => e.ProcurementExecutionId == executionId, cancellationToken)
            ?? throw new KeyNotFoundException($"Procurement Execution #{executionId} was not found.");

        if (execution.Status is ProcurementExecutionStatuses.Awarded or ProcurementExecutionStatuses.Failed)
            throw new InvalidOperationException("This execution is already finalized.");

        execution.Status = ProcurementExecutionStatuses.Failed;
        execution.PostQualRemarks = $"FAILED ({request.FailedDate:yyyy-MM-dd}): {request.Reason.Trim()}";
        execution.UpdatedAt = DateTime.UtcNow;

        // Automatically update parent ProcurementProject failed-bidding counter & trigger Mandatory Review on 2nd failure
        var project = execution.ProcurementProject;
        project.FailedBiddingCount += 1;
        project.LastFailedBiddingDate = request.FailedDate;
        project.LastFailedBiddingReason = request.Reason.Trim();
        project.Status = project.FailedBiddingCount >= 2
            ? ProcurementProjectStatuses.MandatoryReview
            : ProcurementProjectStatuses.BiddingFailed;
        project.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(executionId, cancellationToken))!;
    }

    private async Task<string> GenerateNextNumberAsync(
        string codePrefix,
        int year,
        bool isNoa,
        CancellationToken cancellationToken)
    {
        var prefix = $"{codePrefix}-{year}-";
        var existing = isNoa
            ? await context.ProcurementExecutions
                .AsNoTracking()
                .Where(e => e.NOANumber != null && e.NOANumber.StartsWith(prefix))
                .Select(e => e.NOANumber!)
                .ToListAsync(cancellationToken)
            : await context.ProcurementExecutions
                .AsNoTracking()
                .Where(e => e.BACResolutionNumber != null && e.BACResolutionNumber.StartsWith(prefix))
                .Select(e => e.BACResolutionNumber!)
                .ToListAsync(cancellationToken);

        var maxSeq = 0;
        foreach (var val in existing)
        {
            if (int.TryParse(val[prefix.Length..], out var parsed) && parsed > maxSeq)
                maxSeq = parsed;
        }

        return $"{prefix}{(maxSeq + 1):D4}";
    }

    private static ProcurementExecutionDetailDto MapDetail(Domain.Entities.Procurement.ProcurementExecution e)
    {
        var abc = e.ProcurementProject.ApprovedBudget;
        return new ProcurementExecutionDetailDto
        {
            ProcurementExecutionId = e.ProcurementExecutionId,
            ProcurementProjectId = e.ProcurementProjectId,
            ProjectCode = e.ProcurementProject.ProjectCode,
            ProjectTitle = e.ProcurementProject.ProjectTitle,
            ProjectClassification = e.ProcurementProject.ProjectClassification,
            PlanningYear = e.ProcurementProject.PlanningYear.Year,
            ModeOfProcurement = e.ProcurementProject.ModeOfProcurement,
            ExecutionTrack = e.ExecutionTrack,
            FundSource = e.ProcurementProject.FundSource,
            ApprovedBudget = abc,
            HasIndicativeAPP = e.ProcurementProject.LinkedPurchaseRequests
                .Any(l => string.Equals(l.PurchaseRequest.APP.APPType, "Indicative", StringComparison.OrdinalIgnoreCase)),
            ReferenceNumber = e.ReferenceNumber,
            RoundNo = e.RoundNo,
            Status = e.Status,
            PhilGEPSReferenceNo = e.PhilGEPSReferenceNo,
            PostingDate = e.PostingDate,
            PreBidConferenceDate = e.PreBidConferenceDate,
            SubmissionDeadline = e.SubmissionDeadline,
            OpeningDate = e.OpeningDate,
            SolicitationNotes = e.SolicitationNotes,
            SelectedSupplierBidId = e.SelectedSupplierBidId,
            PostQualDate = e.PostQualDate,
            PostQualPassed = e.PostQualPassed,
            PostQualRemarks = e.PostQualRemarks,
            PostQualByName = e.PostQualByUser?.FullName,
            BACResolutionNumber = e.BACResolutionNumber,
            BACResolutionDate = e.BACResolutionDate,
            BACResolutionRemarks = e.BACResolutionRemarks,
            BACRecommendedByName = e.BACRecommendedByUser?.FullName,
            BACRecommendedAt = e.BACRecommendedAt,
            NOANumber = e.NOANumber,
            NOADate = e.NOADate,
            AwardedAmount = e.AwardedAmount,
            NOARemarks = e.NOARemarks,
            AwardedByName = e.AwardedByUser?.FullName,
            AwardedAt = e.AwardedAt,
            CreatedByName = e.CreatedByUser.FullName,
            CreatedAt = e.CreatedAt,
            UpdatedAt = e.UpdatedAt,
            LinkedPRNumbers = e.ProcurementProject.LinkedPurchaseRequests
                .Select(l => l.PurchaseRequest.PRNumber)
                .OrderBy(n => n)
                .ToList(),
            Items = e.ProcurementProject.LinkedPurchaseRequests
                .SelectMany(l => l.PurchaseRequest.Items.Select(i => new ExecutionItemDto
                {
                    PRNumber = l.PurchaseRequest.PRNumber,
                    StockNo = i.StockNo,
                    Unit = i.Unit,
                    ItemDescription = i.ItemDescription,
                    Quantity = i.Quantity,
                    EstimatedUnitCost = i.EstimatedUnitCost,
                    EstimatedTotalCost = i.EstimatedTotalCost
                }))
                .OrderBy(i => i.PRNumber)
                .ToList(),
            SupplierBids = e.SupplierBids
                .OrderByDescending(b => b.IsEligibleAndCompliant)
                .ThenBy(b => b.QuotedAmount)
                .Select(b => new SupplierBidDto
                {
                    SupplierBidId = b.SupplierBidId,
                    SupplierName = b.SupplierName,
                    SupplierAddress = b.SupplierAddress,
                    SupplierContact = b.SupplierContact,
                    PhilGEPSRegistrationNo = b.PhilGEPSRegistrationNo,
                    QuotedAmount = b.QuotedAmount,
                    DeliveryDays = b.DeliveryDays,
                    ExceedsABC = b.QuotedAmount > abc,
                    IsEligibleAndCompliant = b.IsEligibleAndCompliant,
                    DisqualificationReason = b.DisqualificationReason,
                    IsLowestCalculatedResponsive = b.IsLowestCalculatedResponsive,
                    SubmittedAt = b.SubmittedAt,
                    Remarks = b.Remarks
                })
                .ToList()
        };
    }
}
