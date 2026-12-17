using System.Globalization;
using Drmc.Procurement.Application.Common.Messaging;
using Drmc.Procurement.Application.Features.PPMPs;
using Drmc.Procurement.Application.Features.PPMPs.DTO;
using Drmc.Procurement.Application.Features.PPMPs.Interfaces;
using Drmc.Procurement.Domain.Entities.Audit;
using Drmc.Procurement.Domain.Entities.Procurement;

namespace Drmc.Procurement.Application.Features.PPMPs.Commands;

public sealed class UpdatePPMPHandler(
    IPPMPRepository ppmpRepository,
    IPPMPReferenceRepository referenceRepository,
    IPPMPReadRepository readRepository)
    : IRequestHandler<UpdatePPMPCommand, PPMPDetailDto>
{
    public async Task<PPMPDetailDto> Handle(
        UpdatePPMPCommand command,
        CancellationToken cancellationToken = default)
    {
        var request = command.Request;
        var isEndUserRevision = command.DepartmentId.HasValue || command.SectionId.HasValue;
        if (isEndUserRevision &&
            (!command.DepartmentId.HasValue || !command.SectionId.HasValue))
        {
            throw new InvalidOperationException(
                "Your department and assigned sub-unit are required to revise this PPMP.");
        }

        if (isEndUserRevision &&
            !await referenceRepository.HasActiveRoleAsync(
                command.ChangedBy,
                "End-user",
                cancellationToken))
        {
            throw new InvalidOperationException("Only the submitting End-user can revise this PPMP.");
        }

        var ppmp = isEndUserRevision
            ? await ppmpRepository.GetForSubmissionAsync(
                command.Id,
                command.ChangedBy,
                command.DepartmentId!.Value,
                cancellationToken)
            : await ppmpRepository.GetForUpdateAsync(command.Id, cancellationToken);
        if (ppmp == null)
        {
            throw new InvalidOperationException($"PPMP with ID {command.Id} was not found.");
        }

        if (command.IsDraftSave)
        {
            if (ppmp.Status != "Draft")
            {
                throw new InvalidOperationException("Only Draft PPMPs can be updated in place.");
            }
        }
        else if (isEndUserRevision &&
            ppmp.Status is not ("Returned by Unit Head" or "Returned by PBDC"))
        {
            throw new InvalidOperationException(
                "Only PPMPs returned by the Unit Head or PBDC can be revised by the submitting End-user.");
        }

        if (!command.IsDraftSave &&
            !isEndUserRevision &&
            ppmp.Status is not ("Under Review" or "Returned by PBDC"))
        {
            throw new InvalidOperationException(
                "Only PPMPs under Procurement review or returned by PBDC can be updated.");
        }

        if (request.Items == null || request.Items.Count == 0)
        {
            throw new InvalidOperationException("A PPMP must contain at least one item.");
        }

        var user = await referenceRepository.GetActiveUserAsync(command.ChangedBy, cancellationToken);
        if (user == null)
        {
            throw new InvalidOperationException("The selected user does not exist or is inactive.");
        }

        if (isEndUserRevision &&
            (user.DepartmentId != command.DepartmentId || user.SectionId != command.SectionId))
        {
            throw new InvalidOperationException(
                "You can only revise PPMPs for your assigned unit and sub-unit.");
        }

        if (!command.IsDraftSave && string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new InvalidOperationException("A reason for the changes is required.");
        }

        var reason = string.IsNullOrWhiteSpace(request.Reason)
            ? "Draft updated"
            : request.Reason.Trim();
        if (reason.Length > 1000)
        {
            throw new InvalidOperationException("The change reason cannot exceed 1000 characters.");
        }

        if (request.Items
            .Where(item => item.PPMPItemId.HasValue)
            .GroupBy(item => item.PPMPItemId)
            .Any(group => group.Count() > 1))
        {
            throw new InvalidOperationException("The update contains duplicate PPMP item IDs.");
        }

        var originalItems = ppmp.Items.ToList();
        var existingItemIds = originalItems.Select(item => item.PPMPItemId).ToHashSet();
        if (request.Items.Any(item =>
                item.PPMPItemId.HasValue && !existingItemIds.Contains(item.PPMPItemId.Value)))
        {
            throw new InvalidOperationException("One or more PPMP item IDs do not belong to this PPMP.");
        }

        var submittedCategoryIds = request.Items.Select(item => item.CategoryId).Distinct().ToHashSet();
        var validCategoryIds = await referenceRepository.GetActiveCategoryIdsAsync(
            ppmp.PlanningYearId,
            submittedCategoryIds,
            cancellationToken);
        var invalidCategories = submittedCategoryIds.Except(validCategoryIds).ToList();
        if (invalidCategories.Count > 0)
        {
            throw new InvalidOperationException(
                $"Category ID {invalidCategories[0]} is inactive or not assigned to this planning year.");
        }

        var submittedItemIds = request.Items
            .Where(item => item.ItemId.HasValue)
            .Select(item => item.ItemId!.Value)
            .Distinct()
            .ToHashSet();
        var catalogueItems = submittedItemIds.Count == 0
            ? new Dictionary<int, Domain.Entities.Procurement.Item>()
            : await referenceRepository.GetActiveItemsByIdsAsync(submittedItemIds, cancellationToken);
        var missingItemIds = submittedItemIds.Except(catalogueItems.Keys).ToList();
        if (missingItemIds.Count > 0)
        {
            throw new InvalidOperationException(
                $"Catalogue item ID {missingItemIds[0]} does not exist or is inactive.");
        }

        var submittedSectionIds = request.Items
            .SelectMany(item => item.SectionAllocations ?? [])
            .Select(allocation => allocation.SectionId)
            .Distinct()
            .ToHashSet();
        if (isEndUserRevision &&
            request.Items
                .SelectMany(item => item.SectionAllocations ?? [])
                .Any(allocation => allocation.SectionId != command.SectionId!.Value))
        {
            throw new InvalidOperationException(
                "This PPMP must remain allocated exclusively to your assigned sub-unit.");
        }

        var validSectionIds = await referenceRepository.GetActiveDepartmentSectionIdsAsync(
            ppmp.DepartmentId,
            submittedSectionIds,
            cancellationToken);
        var invalidSections = submittedSectionIds.Except(validSectionIds).ToList();
        if (invalidSections.Count > 0)
        {
            throw new InvalidOperationException($"Sub-Unit ID {invalidSections[0]} is invalid or inactive.");
        }

        var sectionLookup = await referenceRepository.GetActiveDepartmentSectionsAsync(
            ppmp.DepartmentId,
            validSectionIds,
            cancellationToken);

        var teamAllocationsByItem = request.Items
            .Select(GetTeamAllocations)
            .ToArray();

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
        if (isEndUserRevision)
        {
            var validTeamIds = await referenceRepository.GetActiveTeamIdsForSectionAsync(
                ppmp.DepartmentId,
                command.SectionId!.Value,
                submittedTeamIds,
                cancellationToken);
            if (submittedTeamIds.Except(validTeamIds).Any())
            {
                throw new InvalidOperationException(
                    "One or more selected teams do not belong to your assigned unit.");
            }
        }

        var oldBudget = ppmp.EstimatedBudget;
        decimal newBudget = 0;
        var history = new PPMPChangeHistory
        {
            PPMPId = ppmp.PPMPId,
            ChangedBy = command.ChangedBy,
            Reason = reason,
            PreviousBudget = oldBudget,
            ChangedAt = DateTime.UtcNow
        };
        var changedItemCount = 0;
        var removedAllocations = new List<PPMPSectionAllocation>();

        for (var index = 0; index < request.Items.Count; index++)
        {
            var itemRequest = request.Items[index];
            var updatedItem = BuildUpdatedItem(
                itemRequest,
                teamAllocationsByItem[index],
                catalogueItems);
            newBudget += updatedItem.EstimatedBudget;

            var existingItem = itemRequest.PPMPItemId.HasValue
                ? originalItems.Single(item => item.PPMPItemId == itemRequest.PPMPItemId.Value)
                : null;
            var previousAllocations = existingItem?.SectionAllocations.ToDictionary(
                allocation => allocation.SectionId,
                allocation => (
                    allocation.Quantity,
                    allocation.Section.SectionCode,
                    allocation.Section.SectionName))
                ?? new Dictionary<int, (decimal Quantity, string SectionCode, string SectionName)>();

            var itemChanged = existingItem == null ||
                HasItemChanged(existingItem, updatedItem) ||
                HasTeamAllocationsChanged(existingItem, updatedItem);
            var allocationChanged = existingItem != null &&
                (existingItem.SectionAllocations.Count != itemRequest.SectionAllocations.Count ||
                 itemRequest.SectionAllocations.Any(allocation =>
                     !previousAllocations.TryGetValue(allocation.SectionId, out var previous) ||
                     previous.Quantity != allocation.Quantity));

            if (!itemChanged && !allocationChanged)
            {
                continue;
            }

            changedItemCount++;
            var historyItem = CreateHistoryItem(existingItem, updatedItem);
            AddAllocationSnapshots(historyItem, previousAllocations, itemRequest.SectionAllocations, sectionLookup);
            history.Items.Add(historyItem);

            if (existingItem == null)
            {
                existingItem = new PPMPItem { PPMPId = ppmp.PPMPId };
                ppmp.Items.Add(existingItem);
            }
            else
            {
                removedAllocations.AddRange(existingItem.SectionAllocations);
            }

            CopyItemValues(updatedItem, existingItem);
            existingItem.SectionAllocations = itemRequest.SectionAllocations
                .Select(allocation => new PPMPSectionAllocation
                {
                    SectionId = allocation.SectionId,
                    Quantity = allocation.Quantity
                })
                .ToList();
            existingItem.TeamAllocations = updatedItem.TeamAllocations;
        }

        var requestedItemIds = request.Items
            .Where(item => item.PPMPItemId.HasValue)
            .Select(item => item.PPMPItemId!.Value)
            .ToHashSet();
        var removedItems = originalItems
            .Where(item => !requestedItemIds.Contains(item.PPMPItemId))
            .ToList();
        foreach (var removedItem in removedItems)
        {
            changedItemCount++;
            var historyItem = CreateHistoryItem(removedItem, null);
            foreach (var allocation in removedItem.SectionAllocations)
            {
                historyItem.SectionAllocations.Add(new PPMPChangeHistorySectionAllocation
                {
                    PreviousSectionId = allocation.SectionId,
                    PreviousSectionCode = allocation.Section.SectionCode,
                    PreviousSectionName = allocation.Section.SectionName,
                    PreviousQuantity = allocation.Quantity
                });
            }

            history.Items.Add(historyItem);
            removedAllocations.AddRange(removedItem.SectionAllocations);
        }

        if (changedItemCount == 0 && !command.IsDraftSave)
        {
            throw new InvalidOperationException("No changes were detected in the submitted PPMP.");
        }

        history.UpdatedBudget = newBudget;
        ppmp.EstimatedBudget = newBudget;
        if (command.IsDraftSave)
        {
            ppmp.Status = "Draft";
        }
        else if (isEndUserRevision)
        {
            ppmp.Status = "For Unit Head Approval";
            ppmp.SubmittedAt = DateTime.UtcNow;
        }
        else
        {
            ppmp.Status = "Updated";
        }
        if (string.Equals(ppmp.PBDCStatus, "Returned", StringComparison.OrdinalIgnoreCase))
        {
            ppmp.PBDCStatus = "Submitted";
        }
        ppmp.UpdatedAt = DateTime.UtcNow;

        await ppmpRepository.SaveUpdateAsync(
            ppmp,
            removedAllocations,
            removedItems,
            history,
            cancellationToken);

        var result = isEndUserRevision
            ? await readRepository.GetByIdForSectionAsync(
                command.Id,
                command.DepartmentId,
                command.SectionId,
                cancellationToken)
            : await readRepository.GetByIdAsync(command.Id, null, cancellationToken);
        if (result == null)
        {
            throw new InvalidOperationException("PPMP was updated, but its details could not be retrieved.");
        }

        return result;
    }

    private static PPMPItem BuildUpdatedItem(
        UpdatePPMPItemRequest request,
        IReadOnlyCollection<PPMPItemTeamAllocationRequest> teamAllocations,
        IReadOnlyDictionary<int, Domain.Entities.Procurement.Item> catalogueItems)
    {
        if (request.Quantity <= 0 || request.UnitPrice < 0)
        {
            throw new InvalidOperationException("Quantity must be greater than zero and unit price cannot be negative.");
        }

        if (decimal.Truncate(request.Quantity) != request.Quantity)
        {
            throw new InvalidOperationException(
                "Per DRMC HOP-GL-PRO-004, PPMP item quantities must be whole numbers.");
        }

        if (decimal.Round(request.UnitPrice, 2) != request.UnitPrice)
        {
            throw new InvalidOperationException("Unit price must have no more than two decimal places.");
        }

        string itemCode;
        string description;
        string? itemType;
        string unit;
        string? specifications;
        if (request.ItemId.HasValue)
        {
            var catalogueItem = catalogueItems[request.ItemId.Value];
            if (catalogueItem.CategoryId != request.CategoryId)
            {
                throw new InvalidOperationException("The catalogue item does not belong to the selected category.");
            }

            itemCode = catalogueItem.ItemCode;
            description = catalogueItem.ItemName;
            itemType = catalogueItem.ItemType;
            unit = catalogueItem.Unit;
            specifications = catalogueItem.Specifications;
        }
        else
        {
            itemCode = request.ItemCode?.Trim() ?? string.Empty;
            description = request.ItemDescription.Trim();
            itemType = request.ItemType?.Trim();
            unit = request.Unit.Trim();
            specifications = request.Specifications?.Trim();
        }

        var generalDescription = request.GeneralDescriptionAndObjective.Trim();
        var projectType = PPMPProjectTypes.Normalize(request.ProjectType);
        if (string.IsNullOrWhiteSpace(generalDescription))
        {
            throw new InvalidOperationException("General description and objective are required.");
        }

        if (string.IsNullOrWhiteSpace(request.RecommendedModeOfProcurement))
        {
            throw new InvalidOperationException("Recommended mode of procurement is required.");
        }

        if (!IsValidProcurementMonth(request.StartOfProcurementActivity))
        {
            throw new InvalidOperationException("A valid start month for procurement activity is required.");
        }

        if (!IsValidProcurementMonth(request.EndOfProcurementActivity))
        {
            throw new InvalidOperationException("A valid end month for procurement activity is required.");
        }

        var startMonth = DateTime.ParseExact(
            request.StartOfProcurementActivity,
            "yyyy-MM",
            CultureInfo.InvariantCulture);
        var endMonth = DateTime.ParseExact(
            request.EndOfProcurementActivity,
            "yyyy-MM",
            CultureInfo.InvariantCulture);
        if (endMonth < startMonth)
        {
            throw new InvalidOperationException(
                "Procurement activity cannot end before it starts.");
        }

        if (string.IsNullOrWhiteSpace(request.ExpectedDeliveryImplementationPeriod))
        {
            throw new InvalidOperationException(
                "Expected delivery or implementation period is required.");
        }

        if (string.IsNullOrWhiteSpace(request.SourceOfFunds))
        {
            throw new InvalidOperationException("Source of funds is required.");
        }

        if (string.IsNullOrWhiteSpace(description) || string.IsNullOrWhiteSpace(unit))
        {
            throw new InvalidOperationException("Item description and unit are required.");
        }

        if (request.SectionAllocations == null || request.SectionAllocations.Count == 0)
        {
            throw new InvalidOperationException($"Item '{description}' must have at least one sub-unit allocation.");
        }

        if (request.SectionAllocations.GroupBy(allocation => allocation.SectionId).Any(group => group.Count() > 1))
        {
            throw new InvalidOperationException($"Item '{description}' contains duplicate sub-unit allocations.");
        }

        if (request.SectionAllocations.Any(allocation => allocation.Quantity <= 0))
        {
            throw new InvalidOperationException("Section allocation quantities must be greater than zero.");
        }

        if (request.SectionAllocations.Any(allocation => decimal.Truncate(allocation.Quantity) != allocation.Quantity))
        {
            throw new InvalidOperationException(
                "Per DRMC HOP-GL-PRO-004, section allocation quantities must be whole numbers.");
        }

        if (request.SectionAllocations.Sum(allocation => allocation.Quantity) != request.Quantity)
        {
            throw new InvalidOperationException($"Section allocations for '{description}' must equal the total item quantity.");
        }

        var updatedItem = new PPMPItem
        {
            ItemId = request.ItemId,
            CategoryId = request.CategoryId,
            TeamId = teamAllocations.FirstOrDefault()?.TeamId ?? request.TeamId,
            ItemCode = itemCode,
            ItemDescription = description,
            ItemType = itemType,
            Unit = unit,
            Specifications = specifications,
            GeneralDescriptionAndObjective = generalDescription,
            ProjectType = projectType,
            PreProcurementConference = request.PreProcurementConference,
            RecommendedModeOfProcurement = request.RecommendedModeOfProcurement?.Trim() ?? string.Empty,
            StartOfProcurementActivity = request.StartOfProcurementActivity?.Trim() ?? string.Empty,
            EndOfProcurementActivity = request.EndOfProcurementActivity?.Trim() ?? string.Empty,
            ExpectedDeliveryImplementationPeriod =
                request.ExpectedDeliveryImplementationPeriod?.Trim() ?? string.Empty,
            SourceOfFunds = request.SourceOfFunds?.Trim() ?? string.Empty,
            AttachedSupportingDocuments = request.AttachedSupportingDocuments?.Trim() ?? string.Empty,
            Quantity = request.Quantity,
            UnitPrice = request.UnitPrice,
            EstimatedBudget = request.Quantity * request.UnitPrice
        };

        foreach (var allocation in teamAllocations)
        {
            updatedItem.TeamAllocations.Add(new PPMPItemTeamAllocation
            {
                TeamId = allocation.TeamId,
                Quantity = allocation.Quantity
            });
        }

        return updatedItem;
    }

    private static IReadOnlyCollection<PPMPItemTeamAllocationRequest> GetTeamAllocations(
        UpdatePPMPItemRequest request) =>
        request.TeamAllocations.Count > 0
            ? request.TeamAllocations
            : request.TeamId.HasValue
                ? [new PPMPItemTeamAllocationRequest
                {
                    TeamId = request.TeamId.Value,
                    Quantity = request.Quantity
                }]
                : [];

    private static bool HasTeamAllocationsChanged(PPMPItem current, PPMPItem updated)
    {
        var currentAllocations = current.TeamAllocations.Count > 0
            ? current.TeamAllocations
            : current.TeamId.HasValue
                ? [new PPMPItemTeamAllocation
                {
                    TeamId = current.TeamId.Value,
                    Quantity = current.Quantity
                }]
                : [];
        return currentAllocations.Count != updated.TeamAllocations.Count ||
            currentAllocations.Any(allocation =>
                !updated.TeamAllocations.Any(updatedAllocation =>
                    updatedAllocation.TeamId == allocation.TeamId &&
                    updatedAllocation.Quantity == allocation.Quantity));
    }

    private static bool IsValidProcurementMonth(string? value) =>
        DateTime.TryParseExact(
            value,
            "yyyy-MM",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out _);

    private static bool HasItemChanged(PPMPItem current, PPMPItem updated) =>
        current.ItemId != updated.ItemId ||
        current.CategoryId != updated.CategoryId ||
        current.ItemCode != updated.ItemCode ||
        current.ItemDescription != updated.ItemDescription ||
        current.ItemType != updated.ItemType ||
        current.Unit != updated.Unit ||
        current.Specifications != updated.Specifications ||
        current.GeneralDescriptionAndObjective != updated.GeneralDescriptionAndObjective ||
        current.ProjectType != updated.ProjectType ||
        current.PreProcurementConference != updated.PreProcurementConference ||
        current.RecommendedModeOfProcurement != updated.RecommendedModeOfProcurement ||
        current.StartOfProcurementActivity != updated.StartOfProcurementActivity ||
        current.EndOfProcurementActivity != updated.EndOfProcurementActivity ||
        current.ExpectedDeliveryImplementationPeriod != updated.ExpectedDeliveryImplementationPeriod ||
        current.SourceOfFunds != updated.SourceOfFunds ||
        current.AttachedSupportingDocuments != updated.AttachedSupportingDocuments ||
        current.Quantity != updated.Quantity ||
        current.UnitPrice != updated.UnitPrice ||
        current.EstimatedBudget != updated.EstimatedBudget;

    private static PPMPChangeHistoryItem CreateHistoryItem(PPMPItem? previous, PPMPItem? updated) =>
        new()
        {
            PreviousItemId = previous?.ItemId,
            PreviousItemCode = previous?.ItemCode,
            PreviousDescription = previous?.ItemDescription,
            PreviousUnit = previous?.Unit,
            PreviousQuantity = previous?.Quantity,
            PreviousUnitPrice = previous?.UnitPrice,
            PreviousEstimatedBudget = previous?.EstimatedBudget,
            PreviousGeneralDescriptionAndObjective = previous?.GeneralDescriptionAndObjective,
            PreviousProjectType = previous?.ProjectType,
            PreviousPreProcurementConference = previous?.PreProcurementConference,
            PreviousRecommendedModeOfProcurement = previous?.RecommendedModeOfProcurement,
            PreviousStartOfProcurementActivity = previous?.StartOfProcurementActivity,
            PreviousEndOfProcurementActivity = previous?.EndOfProcurementActivity,
            PreviousExpectedDeliveryImplementationPeriod = previous?.ExpectedDeliveryImplementationPeriod,
            PreviousSourceOfFunds = previous?.SourceOfFunds,
            PreviousAttachedSupportingDocuments = previous?.AttachedSupportingDocuments,
            UpdatedItemId = updated?.ItemId,
            UpdatedItemCode = updated?.ItemCode,
            UpdatedDescription = updated?.ItemDescription,
            UpdatedUnit = updated?.Unit,
            UpdatedQuantity = updated?.Quantity,
            UpdatedUnitPrice = updated?.UnitPrice,
            UpdatedEstimatedBudget = updated?.EstimatedBudget,
            UpdatedGeneralDescriptionAndObjective = updated?.GeneralDescriptionAndObjective,
            UpdatedProjectType = updated?.ProjectType,
            UpdatedPreProcurementConference = updated?.PreProcurementConference,
            UpdatedRecommendedModeOfProcurement = updated?.RecommendedModeOfProcurement,
            UpdatedStartOfProcurementActivity = updated?.StartOfProcurementActivity,
            UpdatedEndOfProcurementActivity = updated?.EndOfProcurementActivity,
            UpdatedExpectedDeliveryImplementationPeriod = updated?.ExpectedDeliveryImplementationPeriod,
            UpdatedSourceOfFunds = updated?.SourceOfFunds,
            UpdatedAttachedSupportingDocuments = updated?.AttachedSupportingDocuments
        };

    private static void AddAllocationSnapshots(
        PPMPChangeHistoryItem historyItem,
        IReadOnlyDictionary<int, (decimal Quantity, string SectionCode, string SectionName)> previousAllocations,
        IReadOnlyCollection<UpdatePPMPSectionAllocationRequest> updatedAllocations,
        IReadOnlyDictionary<int, Drmc.Procurement.Domain.Entities.Organization.DepartmentSection> sections)
    {
        var updatedBySection = updatedAllocations.ToDictionary(allocation => allocation.SectionId);
        foreach (var sectionId in previousAllocations.Keys.Union(updatedBySection.Keys))
        {
            var hasPrevious = previousAllocations.TryGetValue(sectionId, out var previous);
            var hasUpdated = updatedBySection.TryGetValue(sectionId, out var updated);
            if (hasPrevious && hasUpdated && previous.Quantity == updated!.Quantity)
            {
                continue;
            }

            var section = hasUpdated ? sections[sectionId] : null;
            historyItem.SectionAllocations.Add(new PPMPChangeHistorySectionAllocation
            {
                PreviousSectionId = hasPrevious ? sectionId : null,
                PreviousSectionCode = hasPrevious ? previous.SectionCode : null,
                PreviousSectionName = hasPrevious ? previous.SectionName : null,
                PreviousQuantity = hasPrevious ? previous.Quantity : null,
                UpdatedSectionId = hasUpdated ? sectionId : null,
                UpdatedSectionCode = section?.SectionCode,
                UpdatedSectionName = section?.SectionName,
                UpdatedQuantity = updated?.Quantity
            });
        }
    }

    private static void CopyItemValues(PPMPItem source, PPMPItem target)
    {
        target.ItemId = source.ItemId;
        target.CategoryId = source.CategoryId;
        target.ItemCode = source.ItemCode;
        target.ItemDescription = source.ItemDescription;
        target.ItemType = source.ItemType;
        target.Unit = source.Unit;
        target.Specifications = source.Specifications;
        target.GeneralDescriptionAndObjective = source.GeneralDescriptionAndObjective;
        target.ProjectType = source.ProjectType;
        target.PreProcurementConference = source.PreProcurementConference;
        target.RecommendedModeOfProcurement = source.RecommendedModeOfProcurement;
        target.StartOfProcurementActivity = source.StartOfProcurementActivity;
        target.EndOfProcurementActivity = source.EndOfProcurementActivity;
        target.ExpectedDeliveryImplementationPeriod = source.ExpectedDeliveryImplementationPeriod;
        target.SourceOfFunds = source.SourceOfFunds;
        target.AttachedSupportingDocuments = source.AttachedSupportingDocuments;
        target.Quantity = source.Quantity;
        target.UnitPrice = source.UnitPrice;
        target.EstimatedBudget = source.EstimatedBudget;
    }
}
