using Drmc.Procurement.Application.Common.Messaging;
using Drmc.Procurement.Application.Features.PPMPs.DTO;
using Drmc.Procurement.Application.Features.PPMPs.Interfaces;

namespace Drmc.Procurement.Application.Features.PPMPs.Commands;

public sealed class ReconcilePPMPWithPBDCHandler(
    IPPMPRepository ppmpRepository,
    IPPMPReferenceRepository referenceRepository,
    IPPMPReadRepository readRepository)
    : IRequestHandler<ReconcilePPMPWithPBDCCommand, PPMPDetailDto>
{
    public async Task<PPMPDetailDto> Handle(
        ReconcilePPMPWithPBDCCommand command,
        CancellationToken cancellationToken = default)
    {
        var ppmp = await ppmpRepository.GetForReviewAsync(
            command.Id,
            cancellationToken);
        if (ppmp is null)
        {
            throw new InvalidOperationException(
                $"PPMP with ID {command.Id} was not found.");
        }

        if (ppmp.Status is not ("Reviewed" or "Approved by PBDC" or "Returned by PBDC"))
        {
            throw new InvalidOperationException(
                "Only a PPMP reviewed by Procurement can be reconciled with the WFP.");
        }

        var isPbdc = await referenceRepository.HasActiveRoleAsync(
            command.ReconciledBy,
            "PBDC",
            cancellationToken);
        if (!isPbdc)
        {
            throw new InvalidOperationException(
                "Only PBDC can reconcile a PPMP with the WFP.");
        }

        var request = command.Request;
        if (request.PBDCStatus == "Approved" && request.ApprovedWFPBudget <= 0)
        {
            throw new InvalidOperationException(
                "The approved WFP budget is required when PBDC status is Approved.");
        }

        if (request.PBDCStatus == "Approved" &&
            request.ApprovedWFPBudget != ppmp.EstimatedBudget)
        {
            throw new InvalidOperationException(
                "The approved WFP budget must match the PPMP estimated budget.");
        }

        var referenceYear = ExtractReferenceYear(ppmp.PPMPReference);
        var trimmedPPMPNumber = request.PPMPNumber?.Trim();
        var trimmedPBDCRecordNumber = request.PBDCRecordNumber?.Trim();

        if (request.PBDCStatus == "Approved")
        {
            ppmp.PPMPNumber = !string.IsNullOrWhiteSpace(trimmedPPMPNumber)
                ? trimmedPPMPNumber
                : !string.IsNullOrWhiteSpace(ppmp.PPMPNumber)
                    ? ppmp.PPMPNumber
                    : $"PPMP-{referenceYear}-{ppmp.PPMPId:D4}";

            ppmp.PBDCRecordNumber = !string.IsNullOrWhiteSpace(trimmedPBDCRecordNumber)
                ? trimmedPBDCRecordNumber
                : !string.IsNullOrWhiteSpace(ppmp.PBDCRecordNumber)
                    ? ppmp.PBDCRecordNumber
                    : $"PBDC-{referenceYear}-{ppmp.PPMPId:D4}";
        }
        else
        {
            ppmp.PPMPNumber = trimmedPPMPNumber;
            ppmp.PBDCRecordNumber = trimmedPBDCRecordNumber;
        }

        ppmp.IsAddendum = request.IsAddendum;
        ppmp.PlanType = request.PlanType;
        ppmp.ApprovedWFPBudget = request.ApprovedWFPBudget;
        ppmp.PBDCStatus = request.PBDCStatus;
        ppmp.PBDCRemarks = request.Remarks?.Trim();
        ppmp.UpdatedAt = DateTime.UtcNow;

        if (request.PBDCStatus is "Reviewed" or "Approved")
        {
            ppmp.PBDCReviewedAt ??= ppmp.UpdatedAt;
        }

        if (request.PBDCStatus == "Approved")
        {
            ppmp.PBDCApprovedAt = ppmp.UpdatedAt;
            ppmp.Status = "Approved by PBDC";
        }
        else if (request.PBDCStatus == "Returned")
        {
            ppmp.Status = "Returned by PBDC";
        }
        else if (ppmp.Status is "Approved by PBDC" or "Returned by PBDC")
        {
            ppmp.Status = "Reviewed";
        }

        await ppmpRepository.SaveChangesAsync(cancellationToken);

        return await readRepository.GetByIdAsync(
                   command.Id,
                   null,
                   cancellationToken)
               ?? throw new InvalidOperationException(
                   "The PPMP was reconciled, but its details could not be retrieved.");
    }

    private static int ExtractReferenceYear(string? ppmpReference)
    {
        if (!string.IsNullOrWhiteSpace(ppmpReference))
        {
            var parts = ppmpReference.Split('-');
            if (parts.Length >= 2 && int.TryParse(parts[1], out var year) && year is >= 2000 and <= 2100)
            {
                return year;
            }
        }

        return DateTime.UtcNow.Year;
    }
}
