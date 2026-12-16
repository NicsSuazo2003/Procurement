using Drmc.Procurement.Application.Features.PurchaseRequests.DTO;
using Drmc.Procurement.Application.Features.PurchaseRequests.Interfaces;
using Drmc.Procurement.Domain.Entities.APP;
using Drmc.Procurement.Domain.Entities.Procurement;
using Drmc.Procurement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Drmc.Procurement.Infrastructure.Services.PurchaseRequests;

public sealed class PurchaseRequestService(ApplicationDbContext context) : IPurchaseRequestService
{
    private static readonly string[] InactivePRStatuses =
    [
        PurchaseRequestStatuses.Cancelled,
        PurchaseRequestStatuses.ReturnedByUnitHead,
        PurchaseRequestStatuses.ReturnedByBudget
    ];

    public async Task<List<ApprovedAPPItemBalanceDto>> GetApprovedAPPItemsWithBalanceAsync(
        int appId,
        CancellationToken cancellationToken = default)
    {
        var app = await context.APPs
            .AsNoTracking()
            .Include(a => a.Categories)
                .ThenInclude(c => c.Items)
            .FirstOrDefaultAsync(a => a.APPId == appId, cancellationToken)
            ?? throw new KeyNotFoundException($"APP {appId} was not found.");

        if (app.Status != APPStatuses.Approved)
        {
            throw new InvalidOperationException(
                "Purchase Requests can only be created from an Approved APP (RA 12009: No APP, No PR).");
        }

        var categoryIds = app.Categories.Select(c => c.CategoryId).Distinct().ToList();
        var categoryMap = await context.ProcurementCategories
            .AsNoTracking()
            .Where(c => categoryIds.Contains(c.CategoryId))
            .ToDictionaryAsync(c => c.CategoryId, c => c.CategoryName, cancellationToken);

        var appItemIds = app.Categories
            .SelectMany(c => c.Items)
            .Select(i => i.APPItemId)
            .ToList();

        var reservedByItem = await context.PurchaseRequestItems
            .AsNoTracking()
            .Where(i => appItemIds.Contains(i.APPItemId) && !InactivePRStatuses.Contains(i.PurchaseRequest.Status))
            .GroupBy(i => i.APPItemId)
            .Select(g => new
            {
                APPItemId = g.Key,
                ReservedQty = g.Sum(x => x.Quantity),
                ReservedBudget = g.Sum(x => x.EstimatedTotalCost)
            })
            .ToDictionaryAsync(x => x.APPItemId, cancellationToken);

        var results = new List<ApprovedAPPItemBalanceDto>();
        foreach (var cat in app.Categories)
        {
            var categoryName = categoryMap.GetValueOrDefault(cat.CategoryId, $"Category #{cat.CategoryId}");
            foreach (var item in cat.Items.OrderBy(i => i.ItemDescription))
            {
                var reservedQty = reservedByItem.TryGetValue(item.APPItemId, out var r) ? r.ReservedQty : 0m;
                var reservedBudget = reservedByItem.TryGetValue(item.APPItemId, out var rb) ? rb.ReservedBudget : 0m;
                var remainingQty = Math.Max(0m, item.TotalQuantity - reservedQty);
                var remainingBudget = Math.Max(0m, item.EstimatedBudget - reservedBudget);

                results.Add(new ApprovedAPPItemBalanceDto
                {
                    APPItemId = item.APPItemId,
                    APPId = app.APPId,
                    APPReference = app.APPReference,
                    CategoryId = cat.CategoryId,
                    CategoryName = categoryName,
                    StockNo = item.ItemCode,
                    ItemDescription = item.ItemDescription,
                    Unit = item.Unit,
                    ModeOfProcurement = item.ModeOfProcurement,
                    SourceOfFunds = item.SourceOfFunds,
                    EstimatedUnitCost = item.EstimatedUnitPrice,
                    ApprovedQuantity = item.TotalQuantity,
                    RequestedQuantity = reservedQty,
                    RemainingQuantity = remainingQty,
                    ApprovedBudget = item.EstimatedBudget,
                    RemainingBudget = remainingBudget
                });
            }
        }

        return results;
    }

    public async Task<List<PurchaseRequestListDto>> GetAllAsync(
        int? departmentId,
        int? sectionId,
        string? status = null,
        int? planningYearId = null,
        CancellationToken cancellationToken = default)
    {
        var query = context.PurchaseRequests
            .AsNoTracking()
            .AsQueryable();

        if (departmentId.HasValue)
            query = query.Where(pr => pr.DepartmentId == departmentId.Value);

        if (sectionId.HasValue)
            query = query.Where(pr => pr.SectionId == sectionId.Value);

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(pr => pr.Status == status.Trim());

        if (planningYearId.HasValue)
            query = query.Where(pr => pr.PlanningYearId == planningYearId.Value);

        return await query
            .OrderByDescending(pr => pr.CreatedAt)
            .Select(pr => new PurchaseRequestListDto
            {
                PurchaseRequestId = pr.PurchaseRequestId,
                PRNumber = pr.PRNumber,
                APPId = pr.APPId,
                APPReference = pr.APP.APPReference,
                APPType = pr.APP.APPType,
                PlanningYearId = pr.PlanningYearId,
                PlanningYear = pr.PlanningYear.Year,
                DepartmentId = pr.DepartmentId,
                DepartmentName = pr.Department.DepartmentName,
                SectionId = pr.SectionId,
                SectionName = pr.Section != null ? pr.Section.SectionName : null,
                Purpose = pr.Purpose,
                Status = pr.Status,
                ALOBSNumber = pr.ALOBSNumber,
                ALOBSDate = pr.ALOBSDate,
                TotalEstimatedCost = pr.TotalEstimatedCost,
                ItemCount = pr.Items.Count,
                RequestedByName = pr.RequestedByUser.FullName,
                RequestedAt = pr.RequestedAt,
                ApprovedAt = pr.ApprovedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<PurchaseRequestDetailDto?> GetByIdAsync(
        int id,
        int? departmentId,
        int? sectionId,
        CancellationToken cancellationToken = default)
    {
        var query = context.PurchaseRequests
            .AsNoTracking()
            .Include(pr => pr.APP)
            .Include(pr => pr.PlanningYear)
            .Include(pr => pr.Department)
            .Include(pr => pr.Section)
            .Include(pr => pr.RequestedByUser)
            .Include(pr => pr.UnitHeadApprovedByUser)
            .Include(pr => pr.ALOBSCertifiedByUser)
            .Include(pr => pr.ApprovedByUser)
            .Include(pr => pr.Items)
            .Where(pr => pr.PurchaseRequestId == id);

        if (departmentId.HasValue)
            query = query.Where(pr => pr.DepartmentId == departmentId.Value);

        if (sectionId.HasValue)
            query = query.Where(pr => pr.SectionId == sectionId.Value);

        var pr = await query.FirstOrDefaultAsync(cancellationToken);
        if (pr is null) return null;

        var dto = MapDetail(pr);
        var linked = await context.ProcurementProjectPurchaseRequests
            .AsNoTracking()
            .Where(l =>
                l.PurchaseRequestId == pr.PurchaseRequestId &&
                l.ProcurementProject.Status != ProcurementProjectStatuses.Cancelled)
            .Select(l => new { l.ProcurementProjectId, l.ProcurementProject.ProjectCode })
            .FirstOrDefaultAsync(cancellationToken);

        if (linked != null)
        {
            dto.LinkedProjectId = linked.ProcurementProjectId;
            dto.LinkedProjectCode = linked.ProjectCode;
        }

        return dto;
    }

    public async Task<PurchaseRequestDetailDto> CreateAsync(
        CreatePurchaseRequestRequest request,
        int userId,
        int? userDepartmentId,
        int? userSectionId,
        bool canCreateForAnyDepartment,
        bool isUnitHead,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Purpose))
            throw new InvalidOperationException("Purpose / Remarks is required for a Purchase Request.");

        if (request.Items is null || request.Items.Count == 0)
            throw new InvalidOperationException("Select at least one Approved APP item for this Purchase Request.");

        var targetDepartmentId = canCreateForAnyDepartment && request.DepartmentId.HasValue
            ? request.DepartmentId.Value
            : userDepartmentId ?? throw new InvalidOperationException("Your account is not assigned to a department.");

        var targetSectionId = canCreateForAnyDepartment && request.SectionId.HasValue
            ? request.SectionId
            : userSectionId;

        var app = await context.APPs
            .AsNoTracking()
            .Include(a => a.PlanningYear)
            .FirstOrDefaultAsync(a => a.APPId == request.APPId, cancellationToken)
            ?? throw new KeyNotFoundException($"APP {request.APPId} was not found.");

        if (app.Status != APPStatuses.Approved)
        {
            throw new InvalidOperationException(
                "No APP, No PR: Purchase Requests can only be created against an Approved APP.");
        }

        if (!string.Equals(app.PlanningYear.Status, "Open", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Planning Year FY {app.PlanningYear.Year} is closed. Purchase Requests cannot be created for a closed planning year.");
        }

        var balances = await GetApprovedAPPItemsWithBalanceAsync(request.APPId, cancellationToken);
        var balanceMap = balances.ToDictionary(b => b.APPItemId);

        var grouped = request.Items
            .GroupBy(i => i.APPItemId)
            .Select(g => new { APPItemId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToList();

        var prItems = new List<PurchaseRequestItem>();
        decimal grandTotal = 0m;

        foreach (var line in grouped)
        {
            if (line.Quantity <= 0)
                throw new InvalidOperationException("Requested quantity must be greater than zero.");

            if (!balanceMap.TryGetValue(line.APPItemId, out var appItem))
                throw new InvalidOperationException($"APP item #{line.APPItemId} does not belong to {app.APPReference}.");

            if (line.Quantity > appItem.RemainingQuantity)
            {
                throw new InvalidOperationException(
                    $"Requested quantity ({line.Quantity:N2}) for '{appItem.ItemDescription}' exceeds the remaining Approved APP balance ({appItem.RemainingQuantity:N2} {appItem.Unit}).");
            }

            var lineTotal = Math.Round(line.Quantity * appItem.EstimatedUnitCost, 2, MidpointRounding.AwayFromZero);
            grandTotal += lineTotal;

            prItems.Add(new PurchaseRequestItem
            {
                APPItemId = appItem.APPItemId,
                StockNo = appItem.StockNo,
                Unit = appItem.Unit,
                ItemDescription = appItem.ItemDescription,
                ModeOfProcurement = appItem.ModeOfProcurement,
                Quantity = line.Quantity,
                EstimatedUnitCost = appItem.EstimatedUnitCost,
                EstimatedTotalCost = lineTotal
            });
        }

        var now = DateTime.UtcNow;
        var prNumber = $"PR-{app.PlanningYear.Year}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

        var initialStatus = !request.SubmitImmediately
            ? PurchaseRequestStatuses.Draft
            : isUnitHead
                ? PurchaseRequestStatuses.ForALOBSCertification
                : PurchaseRequestStatuses.ForUnitHeadApproval;

        var pr = new PurchaseRequest
        {
            PRNumber = prNumber,
            APPId = app.APPId,
            PlanningYearId = app.PlanningYearId,
            DepartmentId = targetDepartmentId,
            SectionId = targetSectionId,
            Purpose = request.Purpose.Trim(),
            Status = initialStatus,
            TotalEstimatedCost = grandTotal,
            RequestedByUserId = userId,
            RequestedAt = now,
            SubmittedAt = request.SubmitImmediately ? now : null,
            UnitHeadApprovedByUserId = request.SubmitImmediately && isUnitHead ? userId : null,
            UnitHeadApprovedAt = request.SubmitImmediately && isUnitHead ? now : null,
            CreatedAt = now,
            UpdatedAt = now,
            Items = prItems
        };

        context.PurchaseRequests.Add(pr);
        await context.SaveChangesAsync(cancellationToken);

        return (await GetByIdAsync(pr.PurchaseRequestId, null, null, cancellationToken))!;
    }

    public async Task<PurchaseRequestDetailDto> UpdateAsync(
        int id,
        UpdatePurchaseRequestRequest request,
        int userId,
        int? departmentId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Purpose))
            throw new InvalidOperationException("Purpose / Remarks is required for a Purchase Request.");

        if (request.Items is null || request.Items.Count == 0)
            throw new InvalidOperationException("At least one Approved APP item is required.");

        var query = context.PurchaseRequests
            .Include(p => p.PlanningYear)
            .Include(p => p.APP)
            .Include(p => p.Items)
            .Where(p => p.PurchaseRequestId == id);

        if (departmentId.HasValue)
            query = query.Where(p => p.DepartmentId == departmentId.Value);

        var pr = await query.FirstOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException($"Purchase Request #{id} was not found.");

        if (pr.Status is not (PurchaseRequestStatuses.Draft or PurchaseRequestStatuses.ReturnedByUnitHead or PurchaseRequestStatuses.ReturnedByBudget))
        {
            throw new InvalidOperationException(
                $"Only Draft or Returned Purchase Requests can be edited (current status: {pr.Status}).");
        }

        if (!string.Equals(pr.PlanningYear.Status, "Open", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Planning Year FY {pr.PlanningYear.Year} is closed and cannot be modified.");
        }

        // Compute remaining balances adding back this PR's current quantities
        var currentQtyByAppItem = pr.Items
            .GroupBy(i => i.APPItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        var balances = await GetApprovedAPPItemsWithBalanceAsync(pr.APPId, cancellationToken);
        var balanceMap = balances.ToDictionary(b => b.APPItemId);

        var grouped = request.Items
            .GroupBy(i => i.APPItemId)
            .Select(g => new { APPItemId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToList();

        var newItems = new List<PurchaseRequestItem>();
        decimal grandTotal = 0m;

        foreach (var line in grouped)
        {
            if (line.Quantity <= 0)
                throw new InvalidOperationException("Requested quantity must be greater than zero.");

            if (!balanceMap.TryGetValue(line.APPItemId, out var appItem))
                throw new InvalidOperationException($"APP item #{line.APPItemId} does not belong to {pr.APP.APPReference}.");

            var availableForThisPr =
                appItem.RemainingQuantity + currentQtyByAppItem.GetValueOrDefault(line.APPItemId, 0m);

            if (line.Quantity > availableForThisPr)
            {
                throw new InvalidOperationException(
                    $"Requested quantity ({line.Quantity:N2}) for '{appItem.ItemDescription}' exceeds the remaining Approved APP balance ({availableForThisPr:N2} {appItem.Unit}).");
            }

            var lineTotal = Math.Round(line.Quantity * appItem.EstimatedUnitCost, 2, MidpointRounding.AwayFromZero);
            grandTotal += lineTotal;

            newItems.Add(new PurchaseRequestItem
            {
                PurchaseRequestId = pr.PurchaseRequestId,
                APPItemId = appItem.APPItemId,
                StockNo = appItem.StockNo,
                Unit = appItem.Unit,
                ItemDescription = appItem.ItemDescription,
                ModeOfProcurement = appItem.ModeOfProcurement,
                Quantity = line.Quantity,
                EstimatedUnitCost = appItem.EstimatedUnitCost,
                EstimatedTotalCost = lineTotal
            });
        }

        context.PurchaseRequestItems.RemoveRange(pr.Items);
        pr.Items = newItems;
        pr.Purpose = request.Purpose.Trim();
        pr.TotalEstimatedCost = grandTotal;
        pr.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(id, null, null, cancellationToken))!;
    }

    public async Task<PurchaseRequestDetailDto> SubmitAsync(
        int id,
        int userId,
        int? departmentId,
        bool isUnitHead,
        CancellationToken cancellationToken = default)
    {
        var pr = await LoadForActionAsync(id, departmentId, cancellationToken);
        if (pr.Status is not (PurchaseRequestStatuses.Draft or PurchaseRequestStatuses.ReturnedByUnitHead or PurchaseRequestStatuses.ReturnedByBudget))
        {
            throw new InvalidOperationException(
                $"Only Draft or Returned Purchase Requests can be submitted (current status: {pr.Status}).");
        }

        var now = DateTime.UtcNow;
        if (isUnitHead)
        {
            pr.Status = PurchaseRequestStatuses.ForALOBSCertification;
            pr.UnitHeadApprovedByUserId = userId;
            pr.UnitHeadApprovedAt = now;
        }
        else
        {
            pr.Status = PurchaseRequestStatuses.ForUnitHeadApproval;
        }

        pr.ReturnReason = null;
        pr.SubmittedAt = now;
        pr.UpdatedAt = now;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(id, null, null, cancellationToken))!;
    }

    public async Task<PurchaseRequestDetailDto> ApproveByUnitHeadAsync(
        int id,
        int userId,
        int? departmentId,
        CancellationToken cancellationToken = default)
    {
        var pr = await LoadForActionAsync(id, departmentId, cancellationToken);
        if (pr.Status != PurchaseRequestStatuses.ForUnitHeadApproval)
            throw new InvalidOperationException("Only Purchase Requests awaiting Unit Head approval can be approved here.");

        pr.Status = PurchaseRequestStatuses.ForALOBSCertification;
        pr.UnitHeadApprovedByUserId = userId;
        pr.UnitHeadApprovedAt = DateTime.UtcNow;
        pr.ReturnReason = null;
        pr.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(id, null, null, cancellationToken))!;
    }

    public async Task<PurchaseRequestDetailDto> ReturnByUnitHeadAsync(
        int id,
        int userId,
        int? departmentId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new InvalidOperationException("A return reason is required.");

        var pr = await LoadForActionAsync(id, departmentId, cancellationToken);
        if (pr.Status != PurchaseRequestStatuses.ForUnitHeadApproval)
            throw new InvalidOperationException("Only Purchase Requests awaiting Unit Head approval can be returned here.");

        pr.Status = PurchaseRequestStatuses.ReturnedByUnitHead;
        pr.ReturnReason = reason.Trim();
        pr.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(id, null, null, cancellationToken))!;
    }

    public async Task<string> GetNextALOBSNumberAsync(
        int planningYearId,
        CancellationToken cancellationToken = default)
    {
        var year = await context.PlanningYears
            .AsNoTracking()
            .Where(py => py.PlanningYearId == planningYearId)
            .Select(py => py.Year)
            .FirstOrDefaultAsync(cancellationToken);

        var targetYear = year > 0 ? year : DateTime.UtcNow.Year;
        var prefix = $"ALOBS-{targetYear}-";

        var existingNumbers = await context.PurchaseRequests
            .AsNoTracking()
            .Where(pr =>
                pr.Status != PurchaseRequestStatuses.Cancelled &&
                pr.ALOBSNumber != null &&
                pr.ALOBSNumber.StartsWith(prefix))
            .Select(pr => pr.ALOBSNumber!)
            .ToListAsync(cancellationToken);

        var maxSeq = 0;
        foreach (var number in existingNumbers)
        {
            var suffix = number[prefix.Length..];
            if (int.TryParse(suffix, out var parsed) && parsed > maxSeq)
                maxSeq = parsed;
        }

        return $"{prefix}{(maxSeq + 1):D4}";
    }

    public async Task<PurchaseRequestDetailDto> CertifyALOBSAsync(
        int id,
        int userId,
        CertifyALOBSRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.ALOBSNumber))
            throw new InvalidOperationException("ALOBS Number is required.");
        if (string.IsNullOrWhiteSpace(request.FundSource))
            throw new InvalidOperationException("Source of Funds is required.");

        var normalizedAlobs = request.ALOBSNumber.Trim();

        var pr = await LoadForActionAsync(id, null, cancellationToken);
        if (pr.Status != PurchaseRequestStatuses.ForALOBSCertification)
            throw new InvalidOperationException("Only Purchase Requests awaiting ALOBS certification can be certified.");

        var duplicatePr = await context.PurchaseRequests
            .AsNoTracking()
            .Where(other =>
                other.PurchaseRequestId != id &&
                other.Status != PurchaseRequestStatuses.Cancelled &&
                other.ALOBSNumber != null &&
                other.ALOBSNumber == normalizedAlobs)
            .Select(other => other.PRNumber)
            .FirstOrDefaultAsync(cancellationToken);

        if (duplicatePr != null)
            throw new InvalidOperationException(
                $"ALOBS Number '{normalizedAlobs}' is already assigned to {duplicatePr}. Please use a unique ALOBS control number.");

        pr.ALOBSNumber = normalizedAlobs;
        pr.ALOBSDate = request.ALOBSDate;
        pr.FundSource = request.FundSource.Trim();
        pr.ALOBSRemarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim();
        pr.ALOBSCertifiedByUserId = userId;
        pr.ALOBSCertifiedAt = DateTime.UtcNow;
        pr.Status = PurchaseRequestStatuses.ALOBSCertified;
        pr.ReturnReason = null;
        pr.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(id, null, null, cancellationToken))!;
    }

    public async Task<PurchaseRequestDetailDto> ReturnByBudgetAsync(
        int id,
        int userId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new InvalidOperationException("A return reason is required.");

        var pr = await LoadForActionAsync(id, null, cancellationToken);
        if (pr.Status != PurchaseRequestStatuses.ForALOBSCertification)
            throw new InvalidOperationException("Only Purchase Requests awaiting ALOBS certification can be returned by Budget.");

        pr.Status = PurchaseRequestStatuses.ReturnedByBudget;
        pr.ReturnReason = reason.Trim();
        pr.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(id, null, null, cancellationToken))!;
    }

    public async Task<PurchaseRequestDetailDto> ApproveByHopeAsync(
        int id,
        int userId,
        CancellationToken cancellationToken = default)
    {
        var pr = await LoadForActionAsync(id, null, cancellationToken);
        if (pr.Status != PurchaseRequestStatuses.ALOBSCertified)
            throw new InvalidOperationException("Only ALOBS-certified Purchase Requests can receive final HoPE approval.");

        pr.Status = PurchaseRequestStatuses.Approved;
        pr.ApprovedByUserId = userId;
        pr.ApprovedAt = DateTime.UtcNow;
        pr.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(id, null, null, cancellationToken))!;
    }

    public async Task<PurchaseRequestDetailDto> CancelAsync(
        int id,
        int userId,
        int? departmentId,
        bool isProcurementOrAdmin,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        var pr = await LoadForActionAsync(id, isProcurementOrAdmin ? null : departmentId, cancellationToken);
        if (pr.Status == PurchaseRequestStatuses.Approved)
            throw new InvalidOperationException("Approved Purchase Requests cannot be cancelled.");

        pr.Status = PurchaseRequestStatuses.Cancelled;
        if (!string.IsNullOrWhiteSpace(reason))
            pr.ReturnReason = reason.Trim();
        pr.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(id, null, null, cancellationToken))!;
    }

    private async Task<PurchaseRequest> LoadForActionAsync(
        int id,
        int? departmentId,
        CancellationToken cancellationToken)
    {
        var query = context.PurchaseRequests.Where(pr => pr.PurchaseRequestId == id);
        if (departmentId.HasValue)
            query = query.Where(pr => pr.DepartmentId == departmentId.Value);

        return await query.FirstOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException($"Purchase Request #{id} was not found.");
    }

    private static PurchaseRequestDetailDto MapDetail(PurchaseRequest pr) => new()
    {
        PurchaseRequestId = pr.PurchaseRequestId,
        PRNumber = pr.PRNumber,
        APPId = pr.APPId,
        APPReference = pr.APP.APPReference,
        APPType = pr.APP.APPType,
        PlanningYearId = pr.PlanningYearId,
        PlanningYear = pr.PlanningYear.Year,
        DepartmentId = pr.DepartmentId,
        DepartmentName = pr.Department.DepartmentName,
        SectionId = pr.SectionId,
        SectionName = pr.Section?.SectionName,
        Purpose = pr.Purpose,
        Status = pr.Status,
        ReturnReason = pr.ReturnReason,
        TotalEstimatedCost = pr.TotalEstimatedCost,
        RequestedByUserId = pr.RequestedByUserId,
        RequestedByName = pr.RequestedByUser.FullName,
        RequestedByPosition = pr.RequestedByUser.Position,
        RequestedAt = pr.RequestedAt,
        SubmittedAt = pr.SubmittedAt,
        UnitHeadApprovedByName = pr.UnitHeadApprovedByUser?.FullName,
        UnitHeadApprovedByPosition = pr.UnitHeadApprovedByUser?.Position,
        UnitHeadApprovedAt = pr.UnitHeadApprovedAt,
        ALOBSNumber = pr.ALOBSNumber,
        ALOBSDate = pr.ALOBSDate,
        FundSource = pr.FundSource,
        ALOBSRemarks = pr.ALOBSRemarks,
        ALOBSCertifiedByName = pr.ALOBSCertifiedByUser?.FullName,
        ALOBSCertifiedByPosition = pr.ALOBSCertifiedByUser?.Position,
        ALOBSCertifiedAt = pr.ALOBSCertifiedAt,
        ApprovedByName = pr.ApprovedByUser?.FullName,
        ApprovedByPosition = pr.ApprovedByUser?.Position,
        ApprovedAt = pr.ApprovedAt,
        Items = pr.Items
            .OrderBy(i => i.PurchaseRequestItemId)
            .Select(i => new PurchaseRequestItemDto
            {
                PurchaseRequestItemId = i.PurchaseRequestItemId,
                APPItemId = i.APPItemId,
                StockNo = i.StockNo,
                Unit = i.Unit,
                ItemDescription = i.ItemDescription,
                ModeOfProcurement = i.ModeOfProcurement,
                Quantity = i.Quantity,
                EstimatedUnitCost = i.EstimatedUnitCost,
                EstimatedTotalCost = i.EstimatedTotalCost
            })
            .ToList()
    };
}
