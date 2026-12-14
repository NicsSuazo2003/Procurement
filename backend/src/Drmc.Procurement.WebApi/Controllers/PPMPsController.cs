using System.Security.Claims;
using Drmc.Procurement.Application.Common.Exports;
using Drmc.Procurement.Application.Common.Messaging;
using Drmc.Procurement.Application.Features.PPMPs.Commands;
using Drmc.Procurement.Application.Features.PPMPs.DTO;
using Drmc.Procurement.Application.Features.PPMPs.Interfaces;
using Drmc.Procurement.Application.Features.PPMPs.Queries;
using Drmc.Procurement.Domain.Entities.APP;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Drmc.Procurement.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class PPMPsController(
    IDispatcher dispatcher,
    IProcurementExportService exportService,
    IPPMPAttachmentsService attachmentsService,
    IWebHostEnvironment environment) : ControllerBase
{
    private int? GetUserId() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    private int? GetDepartmentId() => int.TryParse(User.FindFirstValue("department_id"), out var id) ? id : null;
    private int? GetSectionId() => int.TryParse(User.FindFirstValue("section_id"), out var id) ? id : null;
    private bool CanViewAllDepartments() =>
        User.IsInRole("Procurement Staff") ||
        User.IsInRole("System Administrator") ||
        User.IsInRole("PBDC") ||
        User.IsInRole("BAC") ||
        User.IsInRole(APPApprovalRoles.PreparedBy) ||
        User.IsInRole(APPApprovalRoles.CAORecommendedBy) ||
        User.IsInRole(APPApprovalRoles.RecommendedBy) ||
        User.IsInRole(APPApprovalRoles.ApprovedBy) ||
        User.IsInRole("Medical Center Chief");

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 25, [FromQuery] string[]? status = null, [FromQuery] int? planningYear = null)
    {
        var departmentId = CanViewAllDepartments() ? null : GetDepartmentId();
        if (!CanViewAllDepartments() && !departmentId.HasValue) return Forbid();
        var sectionId = CanViewAllDepartments() ? null : GetSectionId();
        return Ok(await dispatcher.Send(new GetPagedPPMPsQuery(departmentId, page, pageSize, status, planningYear, sectionId), HttpContext.RequestAborted));
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        var departmentId = CanViewAllDepartments() ? null : GetDepartmentId();
        if (!CanViewAllDepartments() && !departmentId.HasValue) return Forbid();
        var sectionId = CanViewAllDepartments() ? null : GetSectionId();
        return Ok(await dispatcher.Send(new GetPPPMSummaryQuery(departmentId, sectionId), HttpContext.RequestAborted));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var departmentId = CanViewAllDepartments() ? null : GetDepartmentId();
        if (!CanViewAllDepartments() && !departmentId.HasValue) return Forbid();
        var sectionId = CanViewAllDepartments() ? null : GetSectionId();
        var ppmp = await dispatcher.Send(new GetPPMPByIdQuery(id, departmentId, sectionId), HttpContext.RequestAborted);
        return ppmp == null ? NotFound(new { message = $"PPMP with ID {id} was not found." }) : Ok(ppmp);
    }

    [HttpGet("{id:int}/export")]
    public async Task<IActionResult> Export(int id)
    {
        var departmentId = CanViewAllDepartments() ? null : GetDepartmentId();
        if (!CanViewAllDepartments() && !departmentId.HasValue) return Forbid();
        var sectionId = CanViewAllDepartments() ? null : GetSectionId();
        var ppmp = await dispatcher.Send(new GetPPMPByIdQuery(id, departmentId, sectionId), HttpContext.RequestAborted);
        if (ppmp == null) return NotFound(new { message = $"PPMP with ID {id} was not found." });

        var bytes = exportService.ExportPPMPWorkbook(
            ppmp,
            new PPMPExportSignatoryInfo(ppmp.UnitHeadApprovedByName, ppmp.UnitHeadApprovedByPosition));

        var fileName = $"{ppmp.PPMPReference}-HOP-QR-PRO-001.xlsx";
        return File(
            bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }

    [HttpGet("{id:int}/change-history")]
    public async Task<IActionResult> GetChangeHistory(int id)
    {
        var departmentId = CanViewAllDepartments() ? null : GetDepartmentId();
        if (!CanViewAllDepartments() && !departmentId.HasValue) return Forbid();
        var sectionId = CanViewAllDepartments() ? null : GetSectionId();
        var ppmp = await dispatcher.Send(new GetPPMPByIdQuery(id, departmentId, sectionId), HttpContext.RequestAborted);
        if (ppmp == null) return NotFound(new { message = $"PPMP with ID {id} was not found." });
        return Ok(await dispatcher.Send(new GetPPMPChangeHistoryQuery(id, departmentId, sectionId), HttpContext.RequestAborted));
    }

    [HttpPost]
    [Authorize(Roles = "End-user")]
    public async Task<IActionResult> Create([FromBody] CreatePPMPRequest request)
    {
        var userId = GetUserId();
        var departmentId = GetDepartmentId();
        if (!userId.HasValue || !departmentId.HasValue) return Forbid();
        try
        {
            var created = await dispatcher.Send(new CreatePPMPCommand(request, userId.Value, departmentId.Value, GetSectionId()), HttpContext.RequestAborted);
            return CreatedAtAction(nameof(GetById), new { id = created.PPMPId }, created);
        }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/submit")]
    [Authorize(Roles = "End-user")]
    public async Task<IActionResult> Submit(int id)
    {
        var userId = GetUserId();
        var departmentId = GetDepartmentId();
        if (!userId.HasValue || !departmentId.HasValue) return Forbid();
        try { return Ok(await dispatcher.Send(new SubmitPPMPCommand(id, userId.Value, departmentId.Value, GetSectionId()), HttpContext.RequestAborted)); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/approve")]
    [Authorize(Roles = "Unit Head")]
    [Consumes("application/json")]
    public async Task<IActionResult> Approve(int id, [FromBody] ApprovePPMPRequest? request)
    {
        var userId = GetUserId();
        var departmentId = GetDepartmentId();
        if (!userId.HasValue || !departmentId.HasValue) return Forbid();
        try { return Ok(await dispatcher.Send(new ApprovePPMPCommand(id, request ?? new ApprovePPMPRequest(), userId.Value, departmentId.Value, GetSectionId()), HttpContext.RequestAborted)); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/return-for-revision")]
    [Authorize(Roles = "Unit Head")]
    public async Task<IActionResult> ReturnForRevision(int id, [FromBody] ApprovePPMPRequest request)
    {
        var userId = GetUserId();
        var departmentId = GetDepartmentId();
        if (!userId.HasValue || !departmentId.HasValue) return Forbid();
        try
        {
            return Ok(await dispatcher.Send(
                new ReturnPPMPForRevisionCommand(
                    id,
                    request,
                    userId.Value,
                    departmentId.Value,
                    GetSectionId()),
                HttpContext.RequestAborted));
        }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/start-review")]
    [Authorize(Roles = "Procurement Staff")]
    public async Task<IActionResult> StartReview(int id)
    {
        try { return Ok(await dispatcher.Send(new StartPPMPReviewCommand(id), HttpContext.RequestAborted)); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/complete-review")]
    [Authorize(Roles = "Procurement Staff")]
    public async Task<IActionResult> CompleteReview(int id)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try { return Ok(await dispatcher.Send(new CompletePPMPReviewCommand(id, userId.Value), HttpContext.RequestAborted)); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Procurement Staff")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdatePPMPRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await dispatcher.Send(
                new UpdatePPMPCommand(id, request, userId.Value),
                HttpContext.RequestAborted));
        }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPut("{id:int}/revise")]
    [Authorize(Roles = "End-user")]
    public async Task<IActionResult> ReviseReturned(int id, [FromBody] UpdatePPMPRequest request)
    {
        var userId = GetUserId();
        var departmentId = GetDepartmentId();
        var sectionId = GetSectionId();
        if (!userId.HasValue || !departmentId.HasValue || !sectionId.HasValue) return Forbid();
        try
        {
            return Ok(await dispatcher.Send(
                new UpdatePPMPCommand(id, request, userId.Value, departmentId, sectionId),
                HttpContext.RequestAborted));
        }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPut("{id:int}/draft")]
    [Authorize(Roles = "End-user")]
    public async Task<IActionResult> UpdateDraft(int id, [FromBody] UpdatePPMPRequest request)
    {
        var userId = GetUserId();
        var departmentId = GetDepartmentId();
        var sectionId = GetSectionId();
        if (!userId.HasValue || !departmentId.HasValue || !sectionId.HasValue) return Forbid();
        try
        {
            return Ok(await dispatcher.Send(
                new UpdatePPMPCommand(id, request, userId.Value, departmentId, sectionId, IsDraftSave: true),
                HttpContext.RequestAborted));
        }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/pbdc-reconciliation")]
    [Authorize(Roles = "PBDC")]
    public async Task<IActionResult> ReconcileWithPBDC(
        int id,
        [FromBody] ReconcilePPMPWithPBDCRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await dispatcher.Send(
                new ReconcilePPMPWithPBDCCommand(id, request, userId.Value),
                HttpContext.RequestAborted));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}/market-scoping")]
    [Authorize(Roles = "End-user,Unit Head,Procurement Staff")]
    public async Task<IActionResult> UpsertMarketScoping(
        int id,
        [FromBody] UpsertPPMPMarketScopingRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        var canAll = CanViewAllDepartments();
        var departmentId = canAll ? null : GetDepartmentId();
        var sectionId = canAll ? null : GetSectionId();
        if (!canAll && !departmentId.HasValue) return Forbid();

        try
        {
            return Ok(await attachmentsService.UpsertMarketScopingAsync(
                id,
                request,
                userId.Value,
                User.IsInRole("Procurement Staff"),
                User.IsInRole("Unit Head"),
                departmentId,
                sectionId,
                HttpContext.RequestAborted));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/documents")]
    [Authorize(Roles = "End-user,Procurement Staff")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> UploadDocument(
        int id,
        IFormFile? file,
        [FromForm] string documentType,
        [FromForm] int? ppmpItemId = null,
        [FromForm] string? remarks = null)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        if (file is null) return BadRequest(new { message = "Please select a file to upload." });

        var canAll = CanViewAllDepartments();
        var departmentId = canAll ? null : GetDepartmentId();
        var sectionId = canAll ? null : GetSectionId();
        if (!canAll && !departmentId.HasValue) return Forbid();

        var storageRoot = Path.Combine(environment.ContentRootPath, "App_Data");
        try
        {
            await using var stream = file.OpenReadStream();
            return Ok(await attachmentsService.UploadDocumentAsync(
                id,
                ppmpItemId,
                documentType,
                remarks,
                stream,
                file.FileName,
                file.ContentType,
                file.Length,
                storageRoot,
                userId.Value,
                User.IsInRole("Procurement Staff"),
                departmentId,
                sectionId,
                HttpContext.RequestAborted));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}/documents/{documentId:int}")]
    public async Task<IActionResult> DownloadDocument(int id, int documentId)
    {
        var canAll = CanViewAllDepartments();
        var departmentId = canAll ? null : GetDepartmentId();
        var sectionId = canAll ? null : GetSectionId();
        if (!canAll && !departmentId.HasValue) return Forbid();

        var storageRoot = Path.Combine(environment.ContentRootPath, "App_Data");
        var result = await attachmentsService.DownloadDocumentAsync(
            id,
            documentId,
            storageRoot,
            departmentId,
            sectionId,
            HttpContext.RequestAborted);

        if (result is null)
        {
            return NotFound(new { message = "Supporting document was not found." });
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(result.Content, result.ContentType, result.FileName);
    }

    [HttpDelete("{id:int}/documents/{documentId:int}")]
    [Authorize(Roles = "End-user,Procurement Staff")]
    public async Task<IActionResult> DeleteDocument(int id, int documentId)
    {
        var canAll = CanViewAllDepartments();
        var departmentId = canAll ? null : GetDepartmentId();
        var sectionId = canAll ? null : GetSectionId();
        if (!canAll && !departmentId.HasValue) return Forbid();

        var storageRoot = Path.Combine(environment.ContentRootPath, "App_Data");
        try
        {
            await attachmentsService.DeleteDocumentAsync(
                id,
                documentId,
                storageRoot,
                User.IsInRole("Procurement Staff"),
                departmentId,
                sectionId,
                HttpContext.RequestAborted);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
