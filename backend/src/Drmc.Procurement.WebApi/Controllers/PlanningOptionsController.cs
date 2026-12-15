using Drmc.Procurement.Application.Features.PlanningOptions.DTO;
using Drmc.Procurement.Application.Features.PlanningOptions.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Drmc.Procurement.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class PlanningOptionsController(IPlanningOptionService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? optionType = null)
    {
        try
        {
            return Ok(await service.GetAllAsync(optionType, HttpContext.RequestAborted));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost]
    [Authorize(Roles = "Procurement Staff,System Administrator")]
    public async Task<IActionResult> Create([FromBody] CreatePlanningOptionRequest request)
    {
        try
        {
            var created = await service.CreateAsync(request, HttpContext.RequestAborted);
            return Ok(created);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Procurement Staff,System Administrator")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdatePlanningOptionRequest request)
    {
        try
        {
            var updated = await service.UpdateAsync(id, request, HttpContext.RequestAborted);
            if (updated is null) return NotFound();
            return Ok(updated);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPatch("{id:int}/active-status")]
    [Authorize(Roles = "Procurement Staff,System Administrator")]
    public async Task<IActionResult> SetActiveStatus(int id, [FromBody] bool isActive)
    {
        var updated = await service.SetActiveStatusAsync(id, isActive, HttpContext.RequestAborted);
        if (!updated) return NotFound();
        return NoContent();
    }
}
