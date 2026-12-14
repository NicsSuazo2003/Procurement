using Drmc.Procurement.Application.Features.PlanningOptions.DTO;
using Drmc.Procurement.Application.Features.PlanningOptions.Interfaces;
using Drmc.Procurement.Domain.Entities.Planning;
using Drmc.Procurement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Drmc.Procurement.Infrastructure.Services.PlanningOptions;

public sealed class PlanningOptionService(ApplicationDbContext context) : IPlanningOptionService
{
    public const string ProcurementModeType = "ProcurementMode";
    public const string FundSourceType = "FundSource";

    private static readonly HashSet<string> AllowedTypes = new(StringComparer.Ordinal)
    {
        ProcurementModeType,
        FundSourceType
    };

    private static readonly string[] DefaultProcurementModes =
    [
        "Public Bidding",
        "Competitive Bidding",
        "Limited Source Bidding",
        "Direct Contracting",
        "Direct Acquisition",
        "Repeat Order",
        "Shopping (Sec. 52.1.a)",
        "Shopping (Sec. 52.1.b)",
        "NP - Two Failed Biddings (Sec. 53.1)",
        "NP - Emergency Cases (Sec. 53.2)",
        "NP - Take-Over of Contracts (Sec. 53.3)",
        "NP - Adjacent or Contiguous (Sec. 53.4)",
        "NP - Agency-to-Agency (Sec. 53.5)",
        "NP - Scientific, Scholarly or Artistic Work (Sec. 53.6)",
        "NP - Highly Technical Consultants (Sec. 53.7)",
        "NP - Defense Cooperation Agreement (Sec. 53.8)",
        "NP - Small Value Procurement (Sec. 53.9)",
        "NP - Lease of Real Property and Venue (Sec. 53.10)",
        "NP - NGO Participation (Sec. 53.11)",
        "NP - Community Participation (Sec. 53.12)",
        "NP - UN Agencies, Int'l Organizations (Sec. 53.13)",
        "Direct Retail Purchase of POL and Airline Tickets (Sec. 53.14)",
        "Negotiated Procurement - Sagip Saka"
    ];

    private static readonly string[] DefaultFundSources =
    [
        "GAA",
        "Hospital Income / Retained Earnings",
        "Trust Fund",
        "Special Purpose Fund",
        "SAA / Sub-Allotment",
        "Others"
    ];

    public async Task<List<PlanningOptionDto>> GetAllAsync(
        string? optionType = null,
        CancellationToken cancellationToken = default)
    {
        await EnsureSeededAsync(cancellationToken);

        var query = context.PlanningOptions.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(optionType))
        {
            var normalizedType = NormalizeOptionType(optionType);
            query = query.Where(o => o.OptionType == normalizedType);
        }

        return await query
            .OrderBy(o => o.OptionType)
            .ThenBy(o => o.SortOrder)
            .ThenBy(o => o.Value)
            .Select(o => new PlanningOptionDto
            {
                PlanningOptionId = o.PlanningOptionId,
                OptionType = o.OptionType,
                Value = o.Value,
                IsActive = o.IsActive,
                SortOrder = o.SortOrder
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<PlanningOptionDto> CreateAsync(
        CreatePlanningOptionRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureSeededAsync(cancellationToken);

        var optionType = NormalizeOptionType(request.OptionType);
        var value = request.Value?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException("Choice value is required.");
        if (value.Length > 150)
            throw new InvalidOperationException("Choice value must not exceed 150 characters.");

        var exists = await context.PlanningOptions
            .AnyAsync(o => o.OptionType == optionType && o.Value == value, cancellationToken);
        if (exists)
            throw new InvalidOperationException($"'{value}' already exists in this list.");

        var nextOrder = (await context.PlanningOptions
            .Where(o => o.OptionType == optionType)
            .Select(o => (int?)o.SortOrder)
            .MaxAsync(cancellationToken) ?? 0) + 1;

        var entity = new PlanningOption
        {
            OptionType = optionType,
            Value = value,
            IsActive = true,
            SortOrder = nextOrder
        };

        context.PlanningOptions.Add(entity);
        await context.SaveChangesAsync(cancellationToken);

        return new PlanningOptionDto
        {
            PlanningOptionId = entity.PlanningOptionId,
            OptionType = entity.OptionType,
            Value = entity.Value,
            IsActive = entity.IsActive,
            SortOrder = entity.SortOrder
        };
    }

    public async Task<PlanningOptionDto?> UpdateAsync(
        int id,
        UpdatePlanningOptionRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await context.PlanningOptions
            .FirstOrDefaultAsync(o => o.PlanningOptionId == id, cancellationToken);
        if (entity is null) return null;

        var value = request.Value?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException("Choice value is required.");
        if (value.Length > 150)
            throw new InvalidOperationException("Choice value must not exceed 150 characters.");

        var duplicate = await context.PlanningOptions
            .AnyAsync(
                o => o.OptionType == entity.OptionType && o.Value == value && o.PlanningOptionId != id,
                cancellationToken);
        if (duplicate)
            throw new InvalidOperationException($"'{value}' already exists in this list.");

        entity.Value = value;
        await context.SaveChangesAsync(cancellationToken);

        return new PlanningOptionDto
        {
            PlanningOptionId = entity.PlanningOptionId,
            OptionType = entity.OptionType,
            Value = entity.Value,
            IsActive = entity.IsActive,
            SortOrder = entity.SortOrder
        };
    }

    public async Task<bool> SetActiveStatusAsync(
        int id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var entity = await context.PlanningOptions
            .FirstOrDefaultAsync(o => o.PlanningOptionId == id, cancellationToken);
        if (entity is null) return false;

        entity.IsActive = isActive;
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task EnsureSeededAsync(CancellationToken cancellationToken)
    {
        if (await context.PlanningOptions.AnyAsync(cancellationToken))
            return;

        var seedRows = new List<PlanningOption>();
        for (var i = 0; i < DefaultProcurementModes.Length; i++)
        {
            seedRows.Add(new PlanningOption
            {
                OptionType = ProcurementModeType,
                Value = DefaultProcurementModes[i],
                IsActive = true,
                SortOrder = i + 1
            });
        }

        for (var i = 0; i < DefaultFundSources.Length; i++)
        {
            seedRows.Add(new PlanningOption
            {
                OptionType = FundSourceType,
                Value = DefaultFundSources[i],
                IsActive = true,
                SortOrder = i + 1
            });
        }

        context.PlanningOptions.AddRange(seedRows);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static string NormalizeOptionType(string optionType)
    {
        var trimmed = optionType?.Trim() ?? string.Empty;
        if (!AllowedTypes.Contains(trimmed))
            throw new InvalidOperationException("OptionType must be 'ProcurementMode' or 'FundSource'.");
        return trimmed;
    }
}
