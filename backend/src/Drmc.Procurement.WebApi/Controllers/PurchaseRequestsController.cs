using System.Security.Claims;
using Drmc.Procurement.Application.Features.PurchaseRequests.DTO;
using Drmc.Procurement.Application.Features.PurchaseRequests.Interfaces;
using Drmc.Procurement.Domain.Entities.APP;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Drmc.Procurement.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class PurchaseRequestsController(IPurchaseRequestService service) : ControllerBase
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

    [HttpGet("approved-app/{appId:int}/items")]
    public async Task<IActionResult> GetApprovedAPPItems(int appId)
    {
        try
        {
            return Ok(await service.GetApprovedAPPItemsWithBalanceAsync(appId, HttpContext.RequestAborted));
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

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status = null, [FromQuery] int? planningYearId = null)
    {
        var departmentId = CanViewAllDepartments() ? null : GetDepartmentId();
        if (!CanViewAllDepartments() && !departmentId.HasValue) return Forbid();
        var sectionId = CanViewAllDepartments() ? null : GetSectionId();
        return Ok(await service.GetAllAsync(departmentId, sectionId, status, planningYearId, HttpContext.RequestAborted));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var departmentId = CanViewAllDepartments() ? null : GetDepartmentId();
        if (!CanViewAllDepartments() && !departmentId.HasValue) return Forbid();
        var sectionId = CanViewAllDepartments() ? null : GetSectionId();
        var result = await service.GetByIdAsync(id, departmentId, sectionId, HttpContext.RequestAborted);
        return result is null ? NotFound(new { message = $"Purchase Request #{id} was not found." }) : Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "End-user,Unit Head,Procurement Staff,System Administrator")]
    public async Task<IActionResult> Create([FromBody] CreatePurchaseRequestRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        var canAny = User.IsInRole("Procurement Staff") || User.IsInRole("System Administrator");
        var isUnitHead = User.IsInRole("Unit Head");
        try
        {
            var created = await service.CreateAsync(
                request,
                userId.Value,
                GetDepartmentId(),
                GetSectionId(),
                canAny,
                isUnitHead,
                HttpContext.RequestAborted);
            return CreatedAtAction(nameof(GetById), new { id = created.PurchaseRequestId }, created);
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

    [HttpPut("{id:int}")]
    [Authorize(Roles = "End-user,Unit Head,Procurement Staff,System Administrator")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdatePurchaseRequestRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        var departmentId = CanViewAllDepartments() ? null : GetDepartmentId();
        try
        {
            return Ok(await service.UpdateAsync(id, request, userId.Value, departmentId, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/submit")]
    [Authorize(Roles = "End-user,Unit Head,Procurement Staff,System Administrator")]
    public async Task<IActionResult> Submit(int id)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        var departmentId = CanViewAllDepartments() ? null : GetDepartmentId();
        var isUnitHead = User.IsInRole("Unit Head");
        try
        {
            return Ok(await service.SubmitAsync(id, userId.Value, departmentId, isUnitHead, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/unit-head-approve")]
    [Authorize(Roles = "Unit Head,System Administrator")]
    public async Task<IActionResult> ApproveByUnitHead(int id)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        var departmentId = User.IsInRole("System Administrator") ? null : GetDepartmentId();
        try
        {
            return Ok(await service.ApproveByUnitHeadAsync(id, userId.Value, departmentId, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/unit-head-return")]
    [Authorize(Roles = "Unit Head,System Administrator")]
    public async Task<IActionResult> ReturnByUnitHead(int id, [FromBody] ReturnPurchaseRequestRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        var departmentId = User.IsInRole("System Administrator") ? null : GetDepartmentId();
        try
        {
            return Ok(await service.ReturnByUnitHeadAsync(id, userId.Value, departmentId, request.Reason, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpGet("next-alobs-number")]
    [Authorize(Roles = "PBDC,Chief Administrative Officer,System Administrator")]
    public async Task<IActionResult> GetNextALOBSNumber([FromQuery] int planningYearId)
    {
        var nextNumber = await service.GetNextALOBSNumberAsync(
            planningYearId,
            HttpContext.RequestAborted);
        return Ok(new { alobsNumber = nextNumber });
    }

    [HttpPatch("{id:int}/certify-alobs")]
    [Authorize(Roles = "PBDC,Chief Administrative Officer,System Administrator")]
    public async Task<IActionResult> CertifyALOBS(int id, [FromBody] CertifyALOBSRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await service.CertifyALOBSAsync(id, userId.Value, request, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/budget-return")]
    [Authorize(Roles = "PBDC,Chief Administrative Officer,System Administrator")]
    public async Task<IActionResult> ReturnByBudget(int id, [FromBody] ReturnPurchaseRequestRequest request)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await service.ReturnByBudgetAsync(id, userId.Value, request.Reason, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/hope-approve")]
    [Authorize(Roles = APPApprovalRoles.ApprovedBy + ",Medical Center Chief,System Administrator")]
    public async Task<IActionResult> ApproveByHope(int id)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        try
        {
            return Ok(await service.ApproveByHopeAsync(id, userId.Value, HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/cancel")]
    [Authorize(Roles = "End-user,Procurement Staff,System Administrator")]
    public async Task<IActionResult> Cancel(int id, [FromBody] ReturnPurchaseRequestRequest? request = null)
    {
        var userId = GetUserId();
        if (!userId.HasValue) return Forbid();
        var isProcurementOrAdmin = User.IsInRole("Procurement Staff") || User.IsInRole("System Administrator");
        try
        {
            return Ok(await service.CancelAsync(
                id,
                userId.Value,
                GetDepartmentId(),
                isProcurementOrAdmin,
                request?.Reason,
                HttpContext.RequestAborted));
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }
}
