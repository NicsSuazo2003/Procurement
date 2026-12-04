using Drmc.Procurement.Application.Common.Messaging;
using Drmc.Procurement.Application.Features.PPMPs.DTO;
using Drmc.Procurement.Application.Features.PPMPs.Interfaces;
using Drmc.Procurement.Domain.Entities.Procurement;

namespace Drmc.Procurement.Application.Features.PPMPs.Commands;

public sealed class ReturnPPMPForRevisionHandler(
    IPPMPRepository ppmpRepository,
    IPPMPReferenceRepository referenceRepository,
    IPPMPReadRepository readRepository)
    : IRequestHandler<ReturnPPMPForRevisionCommand, PPMPDetailDto>
{
    public async Task<PPMPDetailDto> Handle(
        ReturnPPMPForRevisionCommand command,
        CancellationToken cancellationToken = default)
    {
        var ppmp = await ppmpRepository.GetForApprovalAsync(
            command.Id,
            command.DepartmentId,
            command.SectionId,
            cancellationToken);

        if (ppmp == null)
        {
            throw new InvalidOperationException($"PPMP with ID {command.Id} was not found.");
        }

        if (ppmp.Status != "For Unit Head Approval")
        {
            throw new InvalidOperationException(
                "Only PPMPs awaiting Unit Head approval can be returned for revision.");
        }

        var approver = await referenceRepository.GetActiveUserAsync(
            command.ReturnedBy,
            cancellationToken);
        if (approver == null)
        {
            throw new InvalidOperationException(
                "The selected approver does not exist or is inactive.");
        }

        if (!await referenceRepository.HasActiveRoleAsync(
                command.ReturnedBy,
                "Unit Head",
                cancellationToken))
        {
            throw new InvalidOperationException("Only a Unit Head can return a PPMP for revision.");
        }

        if (approver.DepartmentId != ppmp.DepartmentId ||
            (command.SectionId.HasValue && approver.SectionId != command.SectionId.Value))
        {
            throw new InvalidOperationException("The approver does not belong to the PPMP unit.");
        }

        var reason = command.Request.Remarks?.Trim();
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new InvalidOperationException("A reason is required when returning a PPMP for revision.");
        }

        if (reason.Length > 1000)
        {
            throw new InvalidOperationException("The return reason cannot exceed 1000 characters.");
        }

        ppmpRepository.AddApproval(new PPMPApproval
        {
            PPMPId = ppmp.PPMPId,
            ApprovedBy = command.ReturnedBy,
            ApprovalType = "Unit Head Return",
            ApprovedAt = DateTime.UtcNow,
            Remarks = reason
        });

        ppmp.Status = "Returned by Unit Head";
        ppmp.UpdatedAt = DateTime.UtcNow;

        await ppmpRepository.SaveChangesAsync(cancellationToken);

        var returnedPPMP = await readRepository.GetByIdForSectionAsync(
            command.Id,
            command.DepartmentId,
            command.SectionId,
            cancellationToken);
        if (returnedPPMP == null)
        {
            throw new InvalidOperationException(
                "PPMP was returned for revision, but its details could not be retrieved.");
        }

        return returnedPPMP;
    }
}
