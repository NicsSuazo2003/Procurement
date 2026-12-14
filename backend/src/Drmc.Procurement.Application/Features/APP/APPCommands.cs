using Drmc.Procurement.Application.Common.Messaging;
using Drmc.Procurement.Application.Features.APP.DTO;
using Drmc.Procurement.Application.Features.APP.Interfaces;

namespace Drmc.Procurement.Application.Features.APP.Commands;

public sealed record GenerateAPPCommand(
    int PlanningYearId,
    int CreatedBy,
    string APPType = "Indicative") : ICommand<GenerateAPPResultDto>;
public sealed record AddReviewedPPMPsCommand(int AppId, int AddedBy) : ICommand<GenerateAPPResultDto>;
public sealed record PrepareAPPCommand(int AppId, int PreparedBy) : ICommand<APPDetailDto>;
public sealed record RecommendAPPByCAOCommand(int AppId, int RecommendedBy) : ICommand<APPDetailDto>;
public sealed record RecommendAPPCommand(int AppId, int RecommendedBy) : ICommand<APPDetailDto>;
public sealed record ApproveAPPCommand(int AppId, int ApprovedBy) : ICommand<APPDetailDto>;
public sealed record ReviseAPPCommand(int AppId, int RevisedBy, string Reason) : ICommand<APPDetailDto>;
public sealed record DistributeAPPCommand(
    int AppId,
    int DistributedBy,
    string RecipientUnit,
    string? Remarks) : ICommand<APPDetailDto>;
public sealed record AcknowledgeAPPDistributionCommand(
    int DistributionId,
    int AcknowledgedBy) : ICommand<APPDetailDto>;
public sealed record RecordAPPPostingCommand(
    int AppId,
    int RecordedBy,
    RecordAPPPostingRequest Request) : ICommand<APPDetailDto>;
public sealed record UpdateAPPItemCommand(
    int AppId,
    int AppItemId,
    int UpdatedBy,
    UpdateAPPItemRequest Request) : ICommand<APPDetailDto>;

public sealed class GenerateAPPHandler(IAPPService service) : IRequestHandler<GenerateAPPCommand, GenerateAPPResultDto>
{
    public Task<GenerateAPPResultDto> Handle(GenerateAPPCommand request, CancellationToken cancellationToken = default) =>
        service.GenerateAsync(request.PlanningYearId, request.CreatedBy, request.APPType);
}

public sealed class AddReviewedPPMPsHandler(IAPPService service) : IRequestHandler<AddReviewedPPMPsCommand, GenerateAPPResultDto>
{
    public Task<GenerateAPPResultDto> Handle(AddReviewedPPMPsCommand request, CancellationToken cancellationToken = default) =>
        service.AddReviewedPPMPsAsync(request.AppId, request.AddedBy);
}

public sealed class PrepareAPPHandler(IAPPService service) : IRequestHandler<PrepareAPPCommand, APPDetailDto>
{
    public Task<APPDetailDto> Handle(PrepareAPPCommand request, CancellationToken cancellationToken = default) =>
        service.MarkPreparedAsync(request.AppId, request.PreparedBy);
}

public sealed class RecommendAPPHandler(IAPPService service) : IRequestHandler<RecommendAPPCommand, APPDetailDto>
{
    public Task<APPDetailDto> Handle(RecommendAPPCommand request, CancellationToken cancellationToken = default) =>
        service.MarkRecommendedAsync(request.AppId, request.RecommendedBy);
}

public sealed class RecommendAPPByCAOHandler(IAPPService service)
    : IRequestHandler<RecommendAPPByCAOCommand, APPDetailDto>
{
    public Task<APPDetailDto> Handle(
        RecommendAPPByCAOCommand request,
        CancellationToken cancellationToken = default) =>
        service.MarkCAORecommendedAsync(request.AppId, request.RecommendedBy);
}

public sealed class ApproveAPPHandler(IAPPService service) : IRequestHandler<ApproveAPPCommand, APPDetailDto>
{
    public Task<APPDetailDto> Handle(ApproveAPPCommand request, CancellationToken cancellationToken = default) =>
        service.MarkApprovedAsync(request.AppId, request.ApprovedBy);
}

public sealed class ReviseAPPHandler(IAPPService service) : IRequestHandler<ReviseAPPCommand, APPDetailDto>
{
    public Task<APPDetailDto> Handle(ReviseAPPCommand request, CancellationToken cancellationToken = default) =>
        service.ReviseAsync(request.AppId, request.RevisedBy, request.Reason);
}

public sealed class DistributeAPPHandler(IAPPService service) : IRequestHandler<DistributeAPPCommand, APPDetailDto>
{
    public Task<APPDetailDto> Handle(DistributeAPPCommand request, CancellationToken cancellationToken = default) =>
        service.DistributeAsync(
            request.AppId,
            request.DistributedBy,
            request.RecipientUnit,
            request.Remarks);
}

public sealed class UpdateAPPItemHandler(IAPPService service) : IRequestHandler<UpdateAPPItemCommand, APPDetailDto>
{
    public Task<APPDetailDto> Handle(UpdateAPPItemCommand request, CancellationToken cancellationToken = default) =>
        service.UpdateAPPItemAsync(
            request.AppId,
            request.AppItemId,
            request.UpdatedBy,
            request.Request);
}

public sealed class AcknowledgeAPPDistributionHandler(IAPPService service)
    : IRequestHandler<AcknowledgeAPPDistributionCommand, APPDetailDto>
{
    public Task<APPDetailDto> Handle(
        AcknowledgeAPPDistributionCommand request,
        CancellationToken cancellationToken = default) =>
        service.AcknowledgeDistributionAsync(
            request.DistributionId,
            request.AcknowledgedBy);
}

public sealed class RecordAPPPostingHandler(IAPPService service)
    : IRequestHandler<RecordAPPPostingCommand, APPDetailDto>
{
    public Task<APPDetailDto> Handle(
        RecordAPPPostingCommand request,
        CancellationToken cancellationToken = default) =>
        service.RecordPostingAsync(
            request.AppId,
            request.RecordedBy,
            request.Request);
}
