using System.Text.RegularExpressions;
using Drmc.Procurement.Application.Features.PlanningYearCategories.DTO;
using Drmc.Procurement.Application.Features.PlanningYearCategories.Interfaces;
using Drmc.Procurement.Domain.Entities.Planning;
using Drmc.Procurement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Drmc.Procurement.Infrastructure.Services.PlanningYearCategories;

public class PlanningYearCategoryService : IPlanningYearCategoryService
{
    private readonly ApplicationDbContext _context;

    public PlanningYearCategoryService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<PlanningYearCategoryDto>> GetAllAsync()
    {
        return await BuildQuery().ToListAsync();
    }

    public async Task<List<PlanningYearCategoryDto>> GetByPlanningYearIdAsync(
        int planningYearId)
    {
        return await BuildQuery()
            .Where(x => x.PlanningYearId == planningYearId)
            .ToListAsync();
    }

    public async Task<PlanningYearCategoryDto?> GetByIdAsync(int id)
    {
        return await BuildQuery()
            .FirstOrDefaultAsync(x => x.PlanningYearCategoryId == id);
    }

    public async Task<PlanningYearCategoryDto> AssignAsync(
        AssignPlanningYearCategoryRequest request)
    {
        var planningYearExists = await _context.PlanningYears
            .AnyAsync(x => x.PlanningYearId == request.PlanningYearId);

        if (!planningYearExists)
            throw new KeyNotFoundException("Planning year not found.");

        var categoryExists = await _context.ProcurementCategories
            .AnyAsync(x => x.CategoryId == request.CategoryId);

        if (!categoryExists)
            throw new KeyNotFoundException("Procurement category not found.");

        var alreadyAssigned = await _context.PlanningYearCategories
            .AnyAsync(x =>
                x.PlanningYearId == request.PlanningYearId &&
                x.CategoryId == request.CategoryId);

        if (alreadyAssigned)
            throw new InvalidOperationException(
                "This category is already assigned to the planning year.");

        var assignment = new PlanningYearCategory
        {
            PlanningYearId = request.PlanningYearId,
            CategoryId = request.CategoryId,
            IsActive = true
        };

        _context.PlanningYearCategories.Add(assignment);
        await _context.SaveChangesAsync();

        return (await GetByIdAsync(assignment.PlanningYearCategoryId))!;
    }

    public async Task<PlanningYearCategoryDto?> UpdateDefaultsAsync(
        int id,
        UpdatePlanningYearCategoryDefaultsRequest request)
    {
        var assignment = await _context.PlanningYearCategories
            .FirstOrDefaultAsync(x => x.PlanningYearCategoryId == id);

        if (assignment is null)
            return null;

        static string? Normalize(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        var startMonth = Normalize(request.DefaultStartOfProcurementActivity);
        var endMonth = Normalize(request.DefaultEndOfProcurementActivity);

        if (startMonth is not null && !Regex.IsMatch(startMonth, @"^\d{4}-(0[1-9]|1[0-2])$"))
            throw new InvalidOperationException("Start of procurement activity must be in YYYY-MM format.");

        if (endMonth is not null && !Regex.IsMatch(endMonth, @"^\d{4}-(0[1-9]|1[0-2])$"))
            throw new InvalidOperationException("End of procurement activity must be in YYYY-MM format.");

        if (startMonth is not null && endMonth is not null && string.CompareOrdinal(endMonth, startMonth) < 0)
            throw new InvalidOperationException("End of procurement activity cannot be earlier than start of procurement activity.");

        assignment.DefaultModeOfProcurement = Normalize(request.DefaultModeOfProcurement);
        assignment.DefaultStartOfProcurementActivity = startMonth;
        assignment.DefaultEndOfProcurementActivity = endMonth;
        assignment.DefaultExpectedDeliveryImplementationPeriod = Normalize(request.DefaultExpectedDeliveryImplementationPeriod);
        assignment.DefaultSourceOfFunds = Normalize(request.DefaultSourceOfFunds);

        await _context.SaveChangesAsync();

        return await GetByIdAsync(id);
    }

    public async Task<bool> SetActiveStatusAsync(int id, bool isActive)
    {
        var assignment = await _context.PlanningYearCategories
            .FirstOrDefaultAsync(x => x.PlanningYearCategoryId == id);

        if (assignment is null)
            return false;

        assignment.IsActive = isActive;

        await _context.SaveChangesAsync();

        return true;
    }

    private IQueryable<PlanningYearCategoryDto> BuildQuery()
    {
        return _context.PlanningYearCategories
            .AsNoTracking()
            .Select(x => new PlanningYearCategoryDto
            {
                PlanningYearCategoryId = x.PlanningYearCategoryId,
                PlanningYearId = x.PlanningYearId,
                Year = x.PlanningYear.Year,
                CategoryId = x.CategoryId,
                CategoryCode = x.Category.CategoryCode,
                CategoryName = x.Category.CategoryName,
                IsActive = x.IsActive,
                DefaultModeOfProcurement = x.DefaultModeOfProcurement,
                DefaultStartOfProcurementActivity = x.DefaultStartOfProcurementActivity,
                DefaultEndOfProcurementActivity = x.DefaultEndOfProcurementActivity,
                DefaultExpectedDeliveryImplementationPeriod = x.DefaultExpectedDeliveryImplementationPeriod,
                DefaultSourceOfFunds = x.DefaultSourceOfFunds
            });
    }
}
