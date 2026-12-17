using System.Security.Claims;
using Drmc.Procurement.Application.Features.ProcurementExecution.DTO;
using Drmc.Procurement.Application.Features.ProcurementExecution.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Drmc.Procurement.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class ProcurementExecutionsController(IProcurementExecutionService service) : ControllerBase
{
    private const string ReadRoles =
        "Procurement Staff,Bids and Awards Committee Secretariat,Bids and Awards Committee Chairperson,BAC,Chief Administrative Officer,PBDC,Head of the Procuring Entity,Medical Center Chief,System Administrator";

    private const string StaffAndBacRoles =
        "Procurement Staff,Bids and Awards Committee Secretariat,Bids and Awards Committee Chairperson,BAC,System Administrator";

    private const string BacChairRoles =
        "Bids and Awards Committee Chairperson,BAC,System Administrator";

    private const string HopeRoles =
        "Head of the Procuring Entity,Medical Center Chief,System Administrator";

    [HttpGet("ready-projects")]
    [Authorize(Roles = StaffAndBacRoles)]
    public async Task<IActionResult> GetReadyProjects()
    {
        return Ok(await service.GetReadyProjectsAsync(HttpContext.RequestAborted));
    }

    [HttpGet]
    [Authorize(Roles = ReadRoles)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? status = null,
        [FromQuery] string? executionTrack = null)
    {
        return Ok(await service.GetAllAsync(status, executionTrack, HttpContext.RequestAborted));
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = ReadRoles)]
    public async Task<IActionResult> GetById(int id)
    {
        var detail = await service.GetByIdAsync(id, HttpContext.RequestAborted);
        return detail == null ? NotFound() : Ok(detail);
    }

    [HttpPost]
    [Authorize(Roles = StaffAndBacRoles)]
    public async Task<IActionResult> StartExecution([FromBody] StartProcurementExecutionRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            var created = await service.StartExecutionAsync(request, userId.Value, HttpContext.RequestAborted);
            return CreatedAtAction(nameof(GetById), new { id = created.ProcurementExecutionId }, created);
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPost("{id:int}/bids")]
    [Authorize(Roles = StaffAndBacRoles)]
    public async Task<IActionResult> AddSupplierBid(int id, [FromBody] AddSupplierBidRequest request)
    {
        try
        {
            return Ok(await service.AddSupplierBidAsync(id, request, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpDelete("{id:int}/bids/{bidId:int}")]
    [Authorize(Roles = StaffAndBacRoles)]
    public async Task<IActionResult> DeleteSupplierBid(int id, int bidId)
    {
        try
        {
            return Ok(await service.DeleteSupplierBidAsync(id, bidId, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/open-evaluation")]
    [Authorize(Roles = StaffAndBacRoles)]
    public async Task<IActionResult> OpenEvaluation(int id)
    {
        try
        {
            return Ok(await service.AdvanceToOpeningAndEvaluationAsync(id, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/post-qualify")]
    [Authorize(Roles = StaffAndBacRoles)]
    public async Task<IActionResult> RecordPostQualification(int id, [FromBody] RecordPostQualificationRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await service.RecordPostQualificationAsync(id, userId.Value, request, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/bac-resolution")]
    [Authorize(Roles = BacChairRoles)]
    public async Task<IActionResult> ApproveBACResolution(int id, [FromBody] ApproveBACResolutionRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await service.ApproveBACResolutionAsync(id, userId.Value, request, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/issue-noa")]
    [Authorize(Roles = HopeRoles)]
    public async Task<IActionResult> IssueNOA(int id, [FromBody] IssueNOARequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await service.IssueNOAAsync(id, userId.Value, request, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/declare-failed")]
    [Authorize(Roles = StaffAndBacRoles)]
    public async Task<IActionResult> DeclareFailed(int id, [FromBody] DeclareExecutionFailedRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await service.DeclareFailedAsync(id, userId.Value, request, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    private int? GetUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(claim, out var id) ? id : null;
    }
}
