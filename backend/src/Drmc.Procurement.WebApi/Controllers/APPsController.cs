using Drmc.Procurement.Application.Common.Exports;
using Drmc.Procurement.Application.Common.Messaging;
using Drmc.Procurement.Application.Features.APP.Commands;
using Drmc.Procurement.Application.Features.APP.DTO;
using Drmc.Procurement.Application.Features.APP.Queries;
using Drmc.Procurement.Application.Features.PlanningYears.Queries;
using Drmc.Procurement.Application.Features.ProcurementCategories.Queries;
using Drmc.Procurement.Domain.Entities.APP;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Drmc.Procurement.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class APPsController(
    IDispatcher dispatcher,
    IProcurementExportService exportService) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Procurement Staff,System Administrator,PBDC,BAC,Medical Center Chief,End-user,Unit Head," +
                       APPApprovalRoles.PreparedBy + "," +
                       APPApprovalRoles.CAORecommendedBy + "," +
                       APPApprovalRoles.RecommendedBy + "," +
                       APPApprovalRoles.ApprovedBy)]
    public async Task<IActionResult> GetAll()
    {
        var result = await dispatcher.Send(new GetAllAPPsQuery(), HttpContext.RequestAborted);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Procurement Staff,System Administrator,PBDC,BAC,Medical Center Chief,End-user,Unit Head," +
                       APPApprovalRoles.PreparedBy + "," +
                       APPApprovalRoles.CAORecommendedBy + "," +
                       APPApprovalRoles.RecommendedBy + "," +
                       APPApprovalRoles.ApprovedBy)]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await dispatcher.Send(new GetAPPByIdQuery(id), HttpContext.RequestAborted);
        if (result == null) return NotFound(new { message = "APP not found." });
        return Ok(result);
    }

    [HttpGet("{id:int}/export")]
    [Authorize(Roles = "Procurement Staff,System Administrator,PBDC,BAC,Medical Center Chief,End-user,Unit Head," +
                       APPApprovalRoles.PreparedBy + "," +
                       APPApprovalRoles.CAORecommendedBy + "," +
                       APPApprovalRoles.RecommendedBy + "," +
                       APPApprovalRoles.ApprovedBy)]
    public async Task<IActionResult> Export(int id, [FromQuery] string format = "drmc")
    {
        var app = await dispatcher.Send(new GetAPPByIdQuery(id), HttpContext.RequestAborted);
        if (app == null) return NotFound(new { message = "APP not found." });

        var years = await dispatcher.Send(new GetAllPlanningYearsQuery(), HttpContext.RequestAborted);
        var categories = await dispatcher.Send(new GetAllProcurementCategoriesQuery(), HttpContext.RequestAborted);

        var planningYear = years.FirstOrDefault(y => y.PlanningYearId == app.PlanningYearId)?.Year
            ?? app.PlanningYearId;
        var categoryMap = categories.ToDictionary(c => c.CategoryId, c => c.CategoryName);

        var exportFormat = string.Equals(format, "ngpa", StringComparison.OrdinalIgnoreCase)
            ? APPExportFormat.GppbNgpa24Col
            : APPExportFormat.DrmcOfficial;

        var bytes = exportService.ExportAPPWorkbook(
            app,
            new APPExportContext(planningYear, categoryMap),
            exportFormat);

        var suffix = exportFormat == APPExportFormat.GppbNgpa24Col
            ? "NGPA-24Col"
            : "HOP-QR-PRO-002";
        var fileName = $"{app.APPReference}-{suffix}.xlsx";

        return File(
            bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }

    [HttpPost("generate/{planningYearId:int}")]
    [Authorize(Roles = "Procurement Staff")]
    public async Task<IActionResult> Generate(
        int planningYearId,
        [FromQuery] string appType = "Indicative")
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            var result = await dispatcher.Send(
                new GenerateAPPCommand(planningYearId, userId.Value, appType),
                HttpContext.RequestAborted);
            return CreatedAtAction(nameof(GetById), new { id = result.APPId }, result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/add-reviewed-ppmp")]
    [Authorize(Roles = "Procurement Staff")]
    public async Task<IActionResult> AddReviewedPPMPs(int id)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            var result = await dispatcher.Send(new AddReviewedPPMPsCommand(id, userId.Value), HttpContext.RequestAborted);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/prepare")]
    [Authorize(Roles = APPApprovalRoles.PreparedBy + ",Procurement Staff")]
    public async Task<IActionResult> Prepare(int id)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await dispatcher.Send(
                new PrepareAPPCommand(id, userId.Value),
                HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/cao-recommend")]
    [Authorize(Roles = APPApprovalRoles.CAORecommendedBy)]
    public async Task<IActionResult> RecommendByCAO(int id)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await dispatcher.Send(
                new RecommendAPPByCAOCommand(id, userId.Value),
                HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/recommend")]
    [Authorize(Roles = APPApprovalRoles.RecommendedBy + ",BAC")]
    public async Task<IActionResult> Recommend(int id)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await dispatcher.Send(
                new RecommendAPPCommand(id, userId.Value),
                HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = APPApprovalRoles.ApprovedBy + ",Medical Center Chief")]
    public async Task<IActionResult> Approve(int id)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await dispatcher.Send(
                new ApproveAPPCommand(id, userId.Value),
                HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPatch("{id:int}/revise")]
    [Authorize(Roles = "Procurement Staff")]
    public async Task<IActionResult> Revise(int id, [FromBody] APPRevisionRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await dispatcher.Send(
                new ReviseAPPCommand(id, userId.Value, request.Reason),
                HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/distribute")]
    [Authorize(Roles = "Procurement Staff")]
    public async Task<IActionResult> Distribute(
        int id,
        [FromBody] APPDistributionRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await dispatcher.Send(
                new DistributeAPPCommand(
                    id,
                    userId.Value,
                    request.RecipientUnit,
                    request.Remarks),
                HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPatch("distributions/{distributionId:int}/acknowledge")]
    [Authorize]
    public async Task<IActionResult> AcknowledgeDistribution(int distributionId)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await dispatcher.Send(
                new AcknowledgeAPPDistributionCommand(distributionId, userId.Value),
                HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPatch("{id:int}/posting")]
    [Authorize(Roles = APPApprovalRoles.PreparedBy + ",Procurement Staff,System Administrator")]
    public async Task<IActionResult> RecordPosting(
        int id,
        [FromBody] RecordAPPPostingRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await dispatcher.Send(
                new RecordAPPPostingCommand(id, userId.Value, request),
                HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{appId:int}/items/{appItemId:int}")]
    [Authorize(Roles = APPApprovalRoles.PreparedBy + ",Procurement Staff,System Administrator")]
    public async Task<IActionResult> UpdateItem(
        int appId,
        int appItemId,
        [FromBody] UpdateAPPItemRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await dispatcher.Send(
                new UpdateAPPItemCommand(appId, appItemId, userId.Value, request),
                HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    private int? GetUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(claim, out var userId) ? userId : null;
    }
}
