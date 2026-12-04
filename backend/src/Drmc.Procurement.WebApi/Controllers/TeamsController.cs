using System.Security.Claims;
using Drmc.Procurement.Domain.Entities.Organization;
using Drmc.Procurement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Drmc.Procurement.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class TeamsController(ApplicationDbContext db) : ControllerBase
{
    private int? CurrentUserId => int.TryParse(
        User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private bool IsSystemAdministrator => User.IsInRole("System Administrator");
    private bool IsUnitPPMPCoordinator => User.IsInRole("Unit PPMP Coordinator");
    private bool IsEndUser => User.IsInRole("End-user");

    [HttpGet("mine")]
    public async Task<ActionResult<List<TeamDto>>> GetMine()
    {
        if (!CurrentUserId.HasValue) return Forbid();

        int? currentSectionId = int.TryParse(User.FindFirstValue("section_id"), out var sectionId)
            ? sectionId
            : null;
        var teams = await db.TeamMemberships
            .AsNoTracking()
            .Where(membership =>
                membership.UserId == CurrentUserId.Value &&
                membership.IsActive &&
                membership.Team.IsActive &&
                (!currentSectionId.HasValue || membership.Team.SectionId == currentSectionId.Value))
            .OrderBy(membership => membership.Team.TeamName)
            .Select(membership => new TeamDto(
                membership.Team.TeamId,
                membership.Team.DepartmentId,
                membership.Team.SectionId,
                membership.Team.TeamCode,
                membership.Team.TeamName))
            .ToListAsync(HttpContext.RequestAborted);

        return Ok(teams);
    }

    [HttpGet("department/{departmentId:int}")]
    [Authorize(Roles = "System Administrator,Unit PPMP Coordinator")]
    public async Task<ActionResult<List<TeamDto>>> GetByDepartment(int departmentId)
    {
        if (!IsSystemAdministrator && (!IsUnitPPMPCoordinator || !IsCurrentUserDepartment(departmentId))) return Forbid();

        var teams = await db.Teams
            .AsNoTracking()
            .Where(team => team.DepartmentId == departmentId && team.IsActive)
            .OrderBy(team => team.TeamName)
            .Select(team => new TeamDto(
                team.TeamId,
                team.DepartmentId,
                team.SectionId,
                team.TeamCode,
                team.TeamName))
            .ToListAsync(HttpContext.RequestAborted);

        return Ok(teams);
    }

    [HttpGet("section/{sectionId:int}")]
    [Authorize(Roles = "System Administrator,Unit PPMP Coordinator,End-user")]
    public async Task<ActionResult<List<TeamDto>>> GetBySection(int sectionId)
    {
        var section = await db.DepartmentSections
            .AsNoTracking()
            .Where(value => value.SectionId == sectionId && value.IsActive)
            .Select(value => new { value.DepartmentId })
            .FirstOrDefaultAsync(HttpContext.RequestAborted);
        if (section == null) return NotFound(new { message = "The section was not found or is inactive." });
        if (!CanManageSection(section.DepartmentId, sectionId)) return Forbid();

        var teams = await db.Teams
            .AsNoTracking()
            .Where(team => team.SectionId == sectionId && team.IsActive)
            .OrderBy(team => team.TeamName)
            .Select(team => new TeamDto(
                team.TeamId,
                team.DepartmentId,
                team.SectionId,
                team.TeamCode,
                team.TeamName))
            .ToListAsync(HttpContext.RequestAborted);

        return Ok(teams);
    }

    [HttpPost]
    [Authorize(Roles = "System Administrator,Unit PPMP Coordinator,End-user")]
    public async Task<ActionResult<TeamDto>> Create(CreateTeamRequest request)
    {
        if (request.SectionId.HasValue)
        {
            var section = await db.DepartmentSections
                .AsNoTracking()
                .Where(value =>
                    value.SectionId == request.SectionId.Value &&
                    value.DepartmentId == request.DepartmentId &&
                    value.IsActive)
                .Select(value => new { value.SectionId, value.DepartmentId })
                .FirstOrDefaultAsync(HttpContext.RequestAborted);
            if (section == null)
                return BadRequest(new { message = "The section does not exist, is inactive, or is not in the selected department." });
            if (!CanManageSection(section.DepartmentId, section.SectionId)) return Forbid();
        }
        else if (!IsSystemAdministrator &&
                 (!IsUnitPPMPCoordinator || !IsCurrentUserDepartment(request.DepartmentId)))
        {
            return Forbid();
        }

        var departmentExists = await db.Departments.AnyAsync(
            department => department.DepartmentId == request.DepartmentId && department.IsActive,
            HttpContext.RequestAborted);
        if (!departmentExists) return BadRequest(new { message = "The department does not exist or is inactive." });

        var teamCode = request.TeamCode.Trim();
        var teamName = request.TeamName.Trim();
        if (string.IsNullOrWhiteSpace(teamCode) || string.IsNullOrWhiteSpace(teamName))
            return BadRequest(new { message = "Team code and team name are required." });

        var exists = await db.Teams.AnyAsync(team =>
            team.DepartmentId == request.DepartmentId &&
            team.SectionId == request.SectionId &&
            team.TeamCode == teamCode,
            HttpContext.RequestAborted);
        if (exists) return Conflict(new { message = "A team with this code already exists in this unit." });

        var team = new Team
        {
            DepartmentId = request.DepartmentId,
            SectionId = request.SectionId,
            TeamCode = teamCode,
            TeamName = teamName
        };
        db.Teams.Add(team);
        await db.SaveChangesAsync(HttpContext.RequestAborted);

        var response = new TeamDto(
            team.TeamId,
            team.DepartmentId,
            team.SectionId,
            team.TeamCode,
            team.TeamName);
        if (team.SectionId.HasValue)
            return CreatedAtAction(nameof(GetBySection), new { sectionId = team.SectionId.Value }, response);

        return CreatedAtAction(nameof(GetByDepartment), new { departmentId = team.DepartmentId }, response);
    }

    [HttpPost("{teamId:int}/members/{userId:int}")]
    [Authorize(Roles = "System Administrator,Unit PPMP Coordinator")]
    public async Task<IActionResult> AddMember(int teamId, int userId)
    {
        var team = await db.Teams.FirstOrDefaultAsync(
            value => value.TeamId == teamId && value.IsActive,
            HttpContext.RequestAborted);
        var user = await db.Users.FirstOrDefaultAsync(
            value => value.UserId == userId && value.IsActive,
            HttpContext.RequestAborted);

        if (team == null || user == null) return NotFound(new { message = "The team or user was not found." });
        if (!CanManageTeam(team)) return Forbid();
        if (team.SectionId.HasValue
                ? user.SectionId != team.SectionId
                : user.DepartmentId != team.DepartmentId)
        {
            return BadRequest(new { message = "A user can only join a team in their own unit." });
        }

        var membership = await db.TeamMemberships.FirstOrDefaultAsync(
            value => value.TeamId == teamId && value.UserId == userId,
            HttpContext.RequestAborted);
        if (membership == null)
        {
            db.TeamMemberships.Add(new TeamMembership { TeamId = teamId, UserId = userId });
        }
        else
        {
            membership.IsActive = true;
        }

        await db.SaveChangesAsync(HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpGet("department/{departmentId:int}/users")]
    [Authorize(Roles = "System Administrator,Unit PPMP Coordinator")]
    public async Task<ActionResult<List<TeamUserDto>>> GetDepartmentUsers(int departmentId)
    {
        if (!IsSystemAdministrator && (!IsUnitPPMPCoordinator || !IsCurrentUserDepartment(departmentId))) return Forbid();

        var users = await db.Users
            .AsNoTracking()
            .Where(user => user.DepartmentId == departmentId && user.IsActive)
            .OrderBy(user => user.FullName)
            .Select(user => new TeamUserDto(user.UserId, user.FullName, user.Email))
            .ToListAsync(HttpContext.RequestAborted);

        return Ok(users);
    }

    private bool IsCurrentUserDepartment(int departmentId) =>
        int.TryParse(User.FindFirstValue("department_id"), out var currentDepartmentId) &&
        currentDepartmentId == departmentId;

    private bool IsCurrentUserSection(int sectionId) =>
        int.TryParse(User.FindFirstValue("section_id"), out var currentSectionId) &&
        currentSectionId == sectionId;

    private bool CanManageSection(int departmentId, int sectionId) =>
        IsSystemAdministrator ||
        (IsUnitPPMPCoordinator && IsCurrentUserDepartment(departmentId)) ||
        (IsEndUser &&
         IsCurrentUserDepartment(departmentId) &&
         IsCurrentUserSection(sectionId));

    private bool CanManageTeam(Team team) =>
        IsSystemAdministrator ||
        (IsUnitPPMPCoordinator && IsCurrentUserDepartment(team.DepartmentId));
}

public sealed record TeamDto(int TeamId, int DepartmentId, int? SectionId, string TeamCode, string TeamName);
public sealed record TeamUserDto(int UserId, string FullName, string Email);

public sealed class CreateTeamRequest
{
    public int DepartmentId { get; set; }
    public int? SectionId { get; set; }
    public string TeamCode { get; set; } = string.Empty;
    public string TeamName { get; set; } = string.Empty;
}