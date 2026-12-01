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
        var isProcurementStaff = await referenceRepository.IsActiveProcurementStaffAsync(
            command.ReconciledBy,
            cancellationToken);
        if (!isPbdc && !isProcurementStaff)
        {
            throw new InvalidOperationException(
                "Only PBDC or Procurement Staff can reconcile a PPMP with the WFP.");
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

        ppmp.PPMPNumber = request.PPMPNumber?.Trim();
        ppmp.PlanType = request.PlanType;
        ppmp.PBDCRecordNumber = request.PBDCRecordNumber?.Trim();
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
}
