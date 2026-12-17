using Drmc.Procurement.Application.Common.Exports;
using Drmc.Procurement.Application.Common.Messaging;
using Drmc.Procurement.Application.Features.APP.Interfaces;
using Drmc.Procurement.Application.Features.Auth.Interfaces;
using Drmc.Procurement.Application.Features.Departments.Interfaces;
using Drmc.Procurement.Application.Features.DepartmentSections.Interfaces;
using Drmc.Procurement.Application.Features.Items.Interfaces;
using Drmc.Procurement.Application.Features.PlanningOptions.Interfaces;
using Drmc.Procurement.Application.Features.PlanningYearCategories.Interfaces;
using Drmc.Procurement.Application.Features.PlanningYearItems.Interfaces;
using Drmc.Procurement.Application.Features.PlanningYears.Interfaces;
using Drmc.Procurement.Application.Features.PPMPs.Interfaces;
using Drmc.Procurement.Application.Features.ProcurementCategories.Interfaces;
using Drmc.Procurement.Application.Features.ProcurementExecution.Interfaces;
using Drmc.Procurement.Application.Features.ProcurementProjects.Interfaces;
using Drmc.Procurement.Application.Features.PurchaseRequests.Interfaces;
using Drmc.Procurement.Application.Features.Roles.Interfaces;
using Drmc.Procurement.Application.Features.UserCategoryPreferences.Interfaces;
using Drmc.Procurement.Application.Features.UserRoles.Interfaces;
using Drmc.Procurement.Application.Features.Users.Interfaces;
using Drmc.Procurement.Domain.Entities.Identity;
using Drmc.Procurement.Infrastructure.Messaging;
using Drmc.Procurement.Infrastructure.Persistence;
using Drmc.Procurement.Infrastructure.Repositories.PPMPs;
using Drmc.Procurement.Infrastructure.Services.APP;
using Drmc.Procurement.Infrastructure.Services.Auth;
using Drmc.Procurement.Infrastructure.Services.Departments;
using Drmc.Procurement.Infrastructure.Services.Exports;
using Drmc.Procurement.Infrastructure.Services.PlanningOptions;
using Drmc.Procurement.Infrastructure.Services.PPMPs;
using Drmc.Procurement.Infrastructure.Services.ProcurementExecution;
using Drmc.Procurement.Infrastructure.Services.ProcurementProjects;
using Drmc.Procurement.Infrastructure.Services.PurchaseRequests;
using Drmc.Procurement.Infrastructure.Services.DepartmentSections;
using Drmc.Procurement.Infrastructure.Services.Items;
using Drmc.Procurement.Infrastructure.Services.PlanningYearCategories;
using Drmc.Procurement.Infrastructure.Services.PlanningYearItems;
using Drmc.Procurement.Infrastructure.Services.PlanningYears;
using Drmc.Procurement.Infrastructure.Services.ProcurementCategories;
using Drmc.Procurement.Infrastructure.Services.Roles;
using Drmc.Procurement.Infrastructure.Services.UserCategoryPreferences;
using Drmc.Procurement.Infrastructure.Services.UserRoles;
using Drmc.Procurement.Infrastructure.Services.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Drmc.Procurement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection is not configured.");

#if DEBUG
        var csb = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString);
        Console.WriteLine($"[DI] Env      = {Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")}");
        Console.WriteLine($"[DI] Server   = {csb.DataSource}");
        Console.WriteLine($"[DI] Database = {csb.InitialCatalog}");
        Console.WriteLine($"[DI] WinUser  = {System.Security.Principal.WindowsIdentity.GetCurrent().Name}");
#endif

        services.AddDbContextPool<ApplicationDbContext>(options => options.UseSqlServer(
            connectionString,
            sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null);
                sqlOptions.CommandTimeout(60);
            }), poolSize: 128);

        services.AddScoped<IDepartmentService, DepartmentService>();
        services.AddScoped<IDepartmentSectionService, DepartmentSectionService>();
        services.AddScoped<IPlanningYearService, PlanningYearService>();
        services.AddScoped<IPlanningOptionService, PlanningOptionService>();
        services.AddScoped<IPlanningYearCategoryService, PlanningYearCategoryService>();
        services.AddScoped<IPlanningYearItemService, PlanningYearItemService>();
        services.AddScoped<IProcurementCategoryService, ProcurementCategoryService>();
        services.AddScoped<IItemService, ItemService>();
        services.AddScoped<IPPMPRepository, PPMPRepository>();
        services.AddScoped<IPPMPReferenceRepository, PPMPReferenceRepository>();
        services.AddScoped<IPPMPReadRepository, PPMPReadRepository>();
        services.AddScoped<IPPMPAttachmentsService, PPMPAttachmentsService>();
        services.AddScoped<IPurchaseRequestService, PurchaseRequestService>();
        services.AddScoped<IProcurementProjectService, ProcurementProjectService>();
        services.AddScoped<IProcurementExecutionService, ProcurementExecutionService>();
        services.AddScoped<IAPPService, APPService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IUserRoleService, UserRoleService>();
        services.AddScoped<IUserCategoryPreferenceService, UserCategoryPreferenceService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

        services.Configure<AgencyProfileOptions>(
            configuration.GetSection(AgencyProfileOptions.SectionName));
        services.AddScoped<IProcurementExportService, ProcurementExportService>();
        services.AddScoped<IDispatcher, ServiceProviderDispatcher>();
        services.AddFeatureHandlers();
        return services;
    }
}
