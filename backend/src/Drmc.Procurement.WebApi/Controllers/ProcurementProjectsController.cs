using System.Security.Claims;
using Drmc.Procurement.Application.Features.ProcurementProjects.DTO;
using Drmc.Procurement.Application.Features.ProcurementProjects.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Drmc.Procurement.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class ProcurementProjectsController(IProcurementProjectService service) : ControllerBase
{
    private const string ReadRoles =
        "Procurement Staff,Bids and Awards Committee Secretariat,Bids and Awards Committee Chairperson,BAC,Chief Administrative Officer,PBDC,Head of the Procuring Entity,Medical Center Chief,System Administrator";

    private const string CreateRoles =
        "Procurement Staff,Bids and Awards Committee Secretariat,System Administrator";

    private const string BacActionRoles =
        "Procurement Staff,Bids and Awards Committee Secretariat,Bids and Awards Committee Chairperson,BAC,System Administrator";

    [HttpGet("eligible-prs")]
    [Authorize(Roles = CreateRoles)]
    public async Task<IActionResult> GetEligiblePurchaseRequests([FromQuery] int? planningYearId = null)
    {
        var items = await service.GetEligiblePurchaseRequestsAsync(planningYearId, HttpContext.RequestAborted);
        return Ok(items);
    }

    [HttpGet]
    [Authorize(Roles = ReadRoles)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? status = null,
        [FromQuery] int? planningYearId = null,
        [FromQuery] string? executionTrack = null)
    {
        var items = await service.GetAllAsync(status, planningYearId, executionTrack, HttpContext.RequestAborted);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = ReadRoles)]
    public async Task<IActionResult> GetById(int id)
    {
        var detail = await service.GetByIdAsync(id, HttpContext.RequestAborted);
        if (detail == null) return NotFound();
        return Ok(detail);
    }

    [HttpPost]
    [Authorize(Roles = CreateRoles)]
    public async Task<IActionResult> Create([FromBody] CreateProcurementProjectRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            var created = await service.CreateAsync(request, userId.Value, HttpContext.RequestAborted);
            return CreatedAtAction(nameof(GetById), new { id = created.ProcurementProjectId }, created);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPatch("{id:int}/pre-procurement")]
    [Authorize(Roles = BacActionRoles)]
    public async Task<IActionResult> RecordPreProcurement(int id, [FromBody] RecordPreProcurementRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await service.RecordPreProcurementAsync(id, userId.Value, request, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/waive-pre-procurement")]
    [Authorize(Roles = BacActionRoles)]
    public async Task<IActionResult> WaivePreProcurement(int id)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await service.WaivePreProcurementAsync(id, userId.Value, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/resubmit-pre-procurement")]
    [Authorize(Roles = BacActionRoles)]
    public async Task<IActionResult> ResubmitForPreProcurement(int id)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await service.ResubmitForPreProcurementAsync(id, userId.Value, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/record-failed-bidding")]
    [Authorize(Roles = BacActionRoles)]
    public async Task<IActionResult> RecordFailedBidding(int id, [FromBody] RecordFailedBiddingRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await service.RecordFailedBiddingAsync(id, userId.Value, request, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/rebid")]
    [Authorize(Roles = BacActionRoles)]
    public async Task<IActionResult> StartRebidding(int id)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await service.StartRebiddingAsync(id, userId.Value, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/complete-mandatory-review")]
    [Authorize(Roles = BacActionRoles)]
    public async Task<IActionResult> CompleteMandatoryReview(int id, [FromBody] CompleteMandatoryReviewRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await service.CompleteMandatoryReviewAsync(id, userId.Value, request, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/cancel")]
    [Authorize(Roles = CreateRoles)]
    public async Task<IActionResult> Cancel(int id, [FromBody] CancelProjectRequest? request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await service.CancelAsync(id, userId.Value, request?.Reason, HttpContext.RequestAborted));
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
