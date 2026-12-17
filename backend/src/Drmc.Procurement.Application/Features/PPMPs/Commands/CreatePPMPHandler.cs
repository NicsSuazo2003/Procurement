using Drmc.Procurement.Application.Common.Messaging;
using Drmc.Procurement.Application.Features.PPMPs.DTO;
using Drmc.Procurement.Application.Features.PPMPs.Interfaces;
using Drmc.Procurement.Application.Features.PPMPs;
using Drmc.Procurement.Domain.Entities.Procurement;
using System.Globalization;

namespace Drmc.Procurement.Application.Features.PPMPs.Commands;

public sealed class CreatePPMPHandler(
    IPPMPRepository ppmpRepository,
    IPPMPReferenceRepository referenceRepository,
    IPPMPReadRepository readRepository)
    : IRequestHandler<CreatePPMPCommand, PPMPDetailDto>
{
    public async Task<PPMPDetailDto> Handle(
        CreatePPMPCommand command,
        CancellationToken cancellationToken = default)
    {
        var request = command.Request;

        if (request.DepartmentId != command.DepartmentId)
        {
            throw new InvalidOperationException(
                "You can only create a PPMP for your own unit.");
        }

        if (request.Items == null || request.Items.Count == 0)
        {
            throw new InvalidOperationException(
                "A PPMP must contain at least one item.");
        }

        var department = await referenceRepository.GetActiveDepartmentAsync(
            request.DepartmentId,
            cancellationToken);
        if (department == null)
        {
            throw new InvalidOperationException(
                "The selected unit does not exist or is inactive.");
        }

        var planningYear = await referenceRepository.GetPlanningYearAsync(
            request.PlanningYearId,
            cancellationToken);
        if (planningYear == null)
        {
            throw new InvalidOperationException(
                "The selected planning year does not exist.");
        }

        var ppmpType = request.PPMPType?.Trim();
        if (!string.Equals(ppmpType, PPMPTypes.Initial, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(ppmpType, PPMPTypes.Supplemental, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "The PPMP type must be Initial or Supplemental.");
        }

        var rawPlanType = request.PlanType?.Trim();
        var planType = string.IsNullOrWhiteSpace(rawPlanType)
            ? "Indicative"
            : string.Equals(rawPlanType, "Final", StringComparison.OrdinalIgnoreCase)
                ? "Final"
                : string.Equals(rawPlanType, "Indicative", StringComparison.OrdinalIgnoreCase)
                    ? "Indicative"
                    : throw new InvalidOperationException(
                        "The PPMP plan type must be Indicative or Final.");

        var hasInitialPPMP = await referenceRepository.HasInitialPPMPAsync(
            request.DepartmentId,
            request.PlanningYearId,
            cancellationToken);

        if (string.Equals(ppmpType, PPMPTypes.Initial, StringComparison.OrdinalIgnoreCase) &&
            hasInitialPPMP)
        {
            throw new InvalidOperationException(
                "An Initial Annual PPMP already exists for your unit in this planning year. To add items, reflect new funds, or revise your plan, select 'Supplemental / Revised PPMP' instead.");
        }

        if (string.Equals(ppmpType, PPMPTypes.Supplemental, StringComparison.OrdinalIgnoreCase) &&
            !hasInitialPPMP)
        {
            throw new InvalidOperationException(
                "Please submit your unit's Initial Annual PPMP for this planning year first before creating a Supplemental / Revised PPMP.");
        }

        if (!string.Equals(planningYear.Status, "Open", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "The selected planning year is not open.");
        }

        var creator = await referenceRepository.GetActiveUserAsync(
            command.CreatedBy,
            cancellationToken);
        if (creator == null)
        {
            throw new InvalidOperationException(
                "The selected creator does not exist or is inactive.");
        }

        if (creator.DepartmentId != command.DepartmentId)
        {
            throw new InvalidOperationException(
                "The creator does not belong to the selected unit.");
        }

        var submittedCategoryIds = request.Items
            .Select(item => item.CategoryId)
            .Distinct()
            .ToHashSet();

        var validCategoryIds = await referenceRepository.GetActiveCategoryIdsAsync(
            request.PlanningYearId,
            submittedCategoryIds,
            cancellationToken);
        var invalidCategories = submittedCategoryIds
            .Except(validCategoryIds)
            .ToList();

        if (invalidCategories.Count > 0)
        {
            throw new InvalidOperationException(
                $"Category ID {invalidCategories[0]} is inactive or not assigned to the selected planning year.");
        }

        var submittedItemIds = request.Items
            .Where(item => item.ItemId.HasValue)
            .Select(item => item.ItemId!.Value)
            .Distinct()
            .ToHashSet();

        var catalogueItems = submittedItemIds.Count == 0
            ? new Dictionary<int, Item>()
            : await referenceRepository.GetActiveItemsByIdsAsync(
                submittedItemIds,
                cancellationToken);

        var missingItemIds = submittedItemIds
            .Except(catalogueItems.Keys)
            .ToList();
        if (missingItemIds.Count > 0)
        {
            throw new InvalidOperationException(
                $"Catalogue item ID {missingItemIds[0]} does not exist or is inactive.");
        }

        var submittedSectionIds = request.Items
            .SelectMany(item => item.SectionAllocations ?? new List<CreatePPMPSectionAllocationRequest>())
            .Select(allocation => allocation.SectionId)
            .Distinct()
            .ToHashSet();

        var validSectionIds = await referenceRepository.GetActiveDepartmentSectionIdsAsync(
            request.DepartmentId,
            submittedSectionIds,
            cancellationToken);
        var invalidSections = submittedSectionIds
            .Except(validSectionIds)
            .ToList();
        if (invalidSections.Count > 0)
        {
            throw new InvalidOperationException(
                $"Sub-Unit ID {invalidSections[0]} does not exist, is inactive, or does not belong to the selected unit.");
        }

        if (command.SectionId.HasValue &&
            (submittedSectionIds.Count != 1 ||
             !submittedSectionIds.Contains(command.SectionId.Value)))
        {
            throw new InvalidOperationException(
                "Items must be allocated only to your assigned sub-unit.");
        }

        var teamAllocationsByItem = request.Items
            .Select(GetTeamAllocations)
            .ToArray();
        if (command.SectionId.HasValue &&
            teamAllocationsByItem.Any(allocations => allocations.Count == 0))
        {
            throw new InvalidOperationException(
                "Each item must be assigned to at least one of your unit's teams.");
        }

        for (var index = 0; index < teamAllocationsByItem.Length; index++)
        {
            var allocations = teamAllocationsByItem[index];
            if (allocations.GroupBy(allocation => allocation.TeamId).Any(group => group.Count() > 1))
            {
                throw new InvalidOperationException(
                    $"Item '{request.Items[index].ItemDescription}' contains duplicate team allocations.");
            }

            if (allocations.Any(allocation =>
                    allocation.Quantity <= 0 ||
                    decimal.Truncate(allocation.Quantity) != allocation.Quantity))
            {
                throw new InvalidOperationException(
                    "Per DRMC HOP-GL-PRO-004, team allocation quantities must be positive whole numbers.");
            }

            if (allocations.Count > 0 &&
                allocations.Sum(allocation => allocation.Quantity) != request.Items[index].Quantity)
            {
                throw new InvalidOperationException(
                    $"Team allocation quantities for '{request.Items[index].ItemDescription}' must equal its total quantity.");
            }
        }

        var submittedTeamIds = teamAllocationsByItem
            .SelectMany(allocations => allocations)
            .Select(allocation => allocation.TeamId)
            .Distinct()
            .ToHashSet();

        var validTeamIds = command.SectionId.HasValue
            ? await referenceRepository.GetActiveTeamIdsForSectionAsync(
                request.DepartmentId,
                command.SectionId.Value,
                submittedTeamIds,
                cancellationToken)
            : await referenceRepository.GetActiveTeamIdsForUserAsync(
                command.CreatedBy,
                request.DepartmentId,
                submittedTeamIds,
                cancellationToken);
        if (submittedTeamIds.Except(validTeamIds).Any())
        {
            throw new InvalidOperationException(command.SectionId.HasValue
                ? "One or more selected teams do not belong to your assigned unit."
                : "One or more items belong to a team you are not assigned to.");
        }

        var ppmp = new PPMP
        {
            PPMPReference = $"PPMP-{planningYear.Year}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            PPMPType = string.Equals(ppmpType, PPMPTypes.Initial, StringComparison.OrdinalIgnoreCase)
                ? PPMPTypes.Initial
                : PPMPTypes.Supplemental,
            PlanType = planType,
            IsAddendum = request.IsAddendum,
            DepartmentId = request.DepartmentId,
            PlanningYearId = request.PlanningYearId,
            CreatedBy = command.CreatedBy,
            Status = "Draft",
            CreatedAt = DateTime.UtcNow,
            EstimatedBudget = 0
        };

        for (var index = 0; index < request.Items.Count; index++)
        {
            var ppmpItem = BuildPPMPItem(
                request.Items[index],
                teamAllocationsByItem[index],
                catalogueItems);
            ppmp.Items.Add(ppmpItem);
            ppmp.EstimatedBudget += ppmpItem.EstimatedBudget;
        }

        await ppmpRepository.SaveNewAsync(ppmp, cancellationToken);

        var createdPPMP = await readRepository.GetByIdForSectionAsync(
            ppmp.PPMPId,
            command.DepartmentId,
            command.SectionId,
            cancellationToken);
        if (createdPPMP == null)
        {
            throw new InvalidOperationException(
                "The PPMP was saved, but its details could not be retrieved.");
        }

        return createdPPMP;
    }

    private static PPMPItem BuildPPMPItem(
        CreatePPMPItemRequest itemRequest,
        IReadOnlyCollection<PPMPItemTeamAllocationRequest> teamAllocations,
        IReadOnlyDictionary<int, Item> catalogueItems)
    {
        if (decimal.Truncate(itemRequest.Quantity) != itemRequest.Quantity)
        {
            throw new InvalidOperationException(
                "Per DRMC HOP-GL-PRO-004, PPMP item quantities must be whole numbers.");
        }

        if (decimal.Round(itemRequest.UnitPrice, 2) != itemRequest.UnitPrice)
        {
            throw new InvalidOperationException(
                "Unit price must have no more than two decimal places.");
        }

        var itemId = itemRequest.ItemId;
        string itemCode;
        string itemDescription;
        string? itemType;
        string unit;
        string? specifications;

        if (itemId.HasValue)
        {
            var catalogueItem = catalogueItems[itemId.Value];
            if (catalogueItem.CategoryId != itemRequest.CategoryId)
            {
                throw new InvalidOperationException(
                    "The selected catalogue item does not belong to the selected category.");
            }

            itemCode = catalogueItem.ItemCode;
            itemDescription = catalogueItem.ItemName;
            itemType = catalogueItem.ItemType;
            unit = catalogueItem.Unit;
            specifications = catalogueItem.Specifications;
        }
        else
        {
            itemCode = itemRequest.ItemCode?.Trim() ?? string.Empty;
            itemDescription = itemRequest.ItemDescription.Trim();
            itemType = itemRequest.ItemType?.Trim();
            unit = itemRequest.Unit.Trim();
            specifications = itemRequest.Specifications?.Trim();
        }

        var generalDescriptionAndObjective = itemRequest.GeneralDescriptionAndObjective.Trim();
        var projectType = PPMPProjectTypes.Normalize(itemRequest.ProjectType);
        var sectionAllocations = itemRequest.SectionAllocations ??
                                 new List<CreatePPMPSectionAllocationRequest>();

        if (string.IsNullOrWhiteSpace(generalDescriptionAndObjective))
        {
            throw new InvalidOperationException(
                "General description and objective are required.");
        }

        if (string.IsNullOrWhiteSpace(itemRequest.RecommendedModeOfProcurement))
        {
            throw new InvalidOperationException(
                "Recommended mode of procurement is required.");
        }

        var startOfProcurementActivity =
            itemRequest.StartOfProcurementActivity?.Trim() ?? string.Empty;
        var endOfProcurementActivity =
            itemRequest.EndOfProcurementActivity?.Trim() ?? string.Empty;

        if (!IsValidProcurementMonth(startOfProcurementActivity))
        {
            throw new InvalidOperationException(
                "A valid start month for procurement activity is required.");
        }

        if (!IsValidProcurementMonth(endOfProcurementActivity))
        {
            throw new InvalidOperationException(
                "A valid end month for procurement activity is required.");
        }

        var startMonth = DateTime.ParseExact(
            startOfProcurementActivity,
            "yyyy-MM",
            CultureInfo.InvariantCulture);
        var endMonth = DateTime.ParseExact(
            endOfProcurementActivity,
            "yyyy-MM",
            CultureInfo.InvariantCulture);
        if (endMonth < startMonth)
        {
            throw new InvalidOperationException(
                "Procurement activity cannot end before it starts.");
        }

        if (string.IsNullOrWhiteSpace(itemRequest.ExpectedDeliveryImplementationPeriod))
        {
            throw new InvalidOperationException(
                "Expected delivery or implementation period is required.");
        }

        if (string.IsNullOrWhiteSpace(itemRequest.SourceOfFunds))
        {
            throw new InvalidOperationException(
                "Source of funds is required.");
        }

        if (string.IsNullOrWhiteSpace(itemDescription) ||
            string.IsNullOrWhiteSpace(unit))
        {
            throw new InvalidOperationException(
                "Item description and unit are required.");
        }

        if (sectionAllocations.Count == 0)
        {
            throw new InvalidOperationException(
                $"Item '{itemDescription}' must have at least one sub-unit allocation.");
        }

        if (sectionAllocations
            .GroupBy(allocation => allocation.SectionId)
            .Any(group => group.Count() > 1))
        {
            throw new InvalidOperationException(
                $"Item '{itemDescription}' contains duplicate sub-unit allocations.");
        }

        var allocationTotal = sectionAllocations.Sum(allocation => allocation.Quantity);
        if (allocationTotal != itemRequest.Quantity)
        {
            throw new InvalidOperationException(
                $"Section allocation quantities for '{itemDescription}' must equal its total quantity.");
        }

        foreach (var allocation in sectionAllocations)
        {
            if (allocation.Quantity <= 0)
            {
                throw new InvalidOperationException(
                    "Section allocation quantities must be greater than zero.");
            }

            if (decimal.Truncate(allocation.Quantity) != allocation.Quantity)
            {
                throw new InvalidOperationException(
                    "Per DRMC HOP-GL-PRO-004, section allocation quantities must be whole numbers.");
            }
        }

        var itemBudget = itemRequest.Quantity * itemRequest.UnitPrice;
        var ppmpItem = new PPMPItem
        {
            ItemId = itemId,
            CategoryId = itemRequest.CategoryId,
            TeamId = teamAllocations.FirstOrDefault()?.TeamId ?? itemRequest.TeamId,
            ItemCode = itemCode,
            ItemDescription = itemDescription,
            ItemType = itemType,
            Unit = unit,
            Specifications = specifications,
            GeneralDescriptionAndObjective = generalDescriptionAndObjective,
            ProjectType = projectType,
            PreProcurementConference = itemRequest.PreProcurementConference,
            RecommendedModeOfProcurement = itemRequest.RecommendedModeOfProcurement?.Trim() ?? string.Empty,
            StartOfProcurementActivity = startOfProcurementActivity,
            EndOfProcurementActivity = endOfProcurementActivity,
            ExpectedDeliveryImplementationPeriod =
                itemRequest.ExpectedDeliveryImplementationPeriod?.Trim() ?? string.Empty,
            SourceOfFunds = itemRequest.SourceOfFunds?.Trim() ?? string.Empty,
            AttachedSupportingDocuments = itemRequest.AttachedSupportingDocuments?.Trim() ?? string.Empty,
            Quantity = itemRequest.Quantity,
            UnitPrice = itemRequest.UnitPrice,
            EstimatedBudget = itemBudget
        };

        foreach (var allocation in sectionAllocations)
        {
            ppmpItem.SectionAllocations.Add(new PPMPSectionAllocation
            {
                SectionId = allocation.SectionId,
                Quantity = allocation.Quantity
            });
        }

        foreach (var allocation in teamAllocations)
        {
            ppmpItem.TeamAllocations.Add(new PPMPItemTeamAllocation
            {
                TeamId = allocation.TeamId,
                Quantity = allocation.Quantity
            });
        }

        return ppmpItem;
    }

    private static IReadOnlyCollection<PPMPItemTeamAllocationRequest> GetTeamAllocations(
        CreatePPMPItemRequest request) =>
        request.TeamAllocations.Count > 0
            ? request.TeamAllocations
            : request.TeamId.HasValue
                ? [new PPMPItemTeamAllocationRequest
                {
                    TeamId = request.TeamId.Value,
                    Quantity = request.Quantity
                }]
                : [];

    private static bool IsValidProcurementMonth(string? value)
    {
        return DateTime.TryParseExact(
            value,
            "yyyy-MM",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out _);
    }
}
