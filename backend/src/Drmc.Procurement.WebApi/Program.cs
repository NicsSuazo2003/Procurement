
using System.Security.Claims;
using Microsoft.OpenApi;
using Drmc.Procurement.Infrastructure;
using Drmc.Procurement.Infrastructure.Persistence;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Drmc.Procurement.Domain.Entities.Identity;
using Drmc.Procurement.Domain.Entities.Organization;
using Microsoft.AspNetCore.Identity;
var builder = WebApplication.CreateBuilder(args);

// =========================================================
// CONTROLLERS
// =========================================================

builder.Services.AddControllers();

// =========================================================
// SWAGGER
// =========================================================

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT access token."
    });

    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
});
// =========================================================
// INFRASTRUCTURE AND DATABASE
// =========================================================

builder.Services.AddInfrastructure(builder.Configuration);


// =========================================================
// DEVELOPMENT-ONLY TEST ACCOUNTS
// =========================================================

var seedCaoTestUsers = args.Contains(
    "--seed-cao-test-users",
    StringComparer.OrdinalIgnoreCase);
var seedAPPApprovalTestUsers = args.Contains(
    "--seed-app-approval-test-users",
    StringComparer.OrdinalIgnoreCase);
var seedPbdcTestUser = args.Contains(
    "--seed-pbdc-test-user",
    StringComparer.OrdinalIgnoreCase);
var resetDevelopmentTestUserPasswords = args.Contains(
    "--reset-development-test-user-passwords",
    StringComparer.OrdinalIgnoreCase);

if (seedCaoTestUsers ||
    seedAPPApprovalTestUsers ||
    seedPbdcTestUser ||
    resetDevelopmentTestUserPasswords)
{
    if (!builder.Environment.IsDevelopment())
    {
        Console.WriteLine(
            "Test account seeding is only allowed in Development.");

        return;
    }

    await using var seedingApp = builder.Build();

    await using var scope =
        seedingApp.Services.CreateAsyncScope();

    var db = scope.ServiceProvider
        .GetRequiredService<ApplicationDbContext>();

    var passwordHasher = scope.ServiceProvider
        .GetRequiredService<IPasswordHasher<User>>();

    if (!await db.Database.CanConnectAsync())
    {
        Console.WriteLine("Cannot connect to the database.");
        return;
    }

    var pendingMigrations = await db.Database.GetPendingMigrationsAsync();
    if (pendingMigrations.Any())
    {
        Console.WriteLine(
            "Apply pending database migrations before seeding test accounts.");

        return;
    }

    var password = Environment.GetEnvironmentVariable(
        "DRMC_TEST_USER_PASSWORD");
    if (string.IsNullOrWhiteSpace(password))
    {
        password = ReadPassword(
            "Enter a shared password for the test accounts (minimum 12 characters): ");
    }

    if (password.Length < 12)
    {
        Console.WriteLine("Password must contain at least 12 characters.");
        return;
    }

    if (string.IsNullOrWhiteSpace(
            Environment.GetEnvironmentVariable("DRMC_TEST_USER_PASSWORD")))
    {
        var confirmation = ReadPassword("Confirm password: ");
        if (password != confirmation)
        {
            Console.WriteLine("Passwords do not match.");
            return;
        }
    }

    if (seedCaoTestUsers)
    {
        await SeedCaoTestAccountsAsync(db, passwordHasher, password);
    }

    if (seedAPPApprovalTestUsers)
    {
        await SeedAPPApprovalTestAccountsAsync(db, passwordHasher, password);
    }

    if (seedPbdcTestUser)
    {
        await SeedPbdcTestAccountAsync(db, passwordHasher, password);
    }

    if (resetDevelopmentTestUserPasswords)
    {
        await ResetDevelopmentTestUserPasswordsAsync(
            db,
            passwordHasher,
            password);
    }

    return;
}

// =========================================================
// DEVELOPMENT-ONLY TEST USER PASSWORD PROVISIONING
// =========================================================

if (args.Contains("--provision-user",
    StringComparer.OrdinalIgnoreCase))
{
    if (!builder.Environment.IsDevelopment())
    {
        Console.WriteLine(
            "Password provisioning is only allowed in Development.");

        return;
    }

    var argumentIndex = Array.FindIndex(
        args,
        arg => string.Equals(
            arg,
            "--provision-user",
            StringComparison.OrdinalIgnoreCase));

    if (argumentIndex + 1 >= args.Length ||
        !int.TryParse(args[argumentIndex + 1], out var userId))
    {
        Console.WriteLine(
            "Usage: dotnet run -- --provision-user <userId>");

        return;
    }

    await using var provisioningApp = builder.Build();

    await using var scope =
        provisioningApp.Services.CreateAsyncScope();

    var db = scope.ServiceProvider
        .GetRequiredService<ApplicationDbContext>();

    var passwordHasher = scope.ServiceProvider
        .GetRequiredService<IPasswordHasher<User>>();

    if (!await db.Database.CanConnectAsync())
    {
        Console.WriteLine("Cannot connect to the database.");
        return;
    }

    var user = await db.Users
        .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
        .SingleOrDefaultAsync(u => u.UserId == userId);

    if (user == null)
    {
        Console.WriteLine("User was not found.");
        return;
    }

    if (!user.IsActive)
    {
        Console.WriteLine("User account is inactive.");
        return;
    }

    if (!string.IsNullOrWhiteSpace(user.PasswordHash))
    {
        Console.WriteLine(
            "This user already has a password. Provisioning stopped.");

        return;
    }

    var assignedRoles = user.UserRoles
        .Select(ur => ur.Role.RoleName)
        .ToList();

    if (!assignedRoles.Contains("End-user") &&
        !assignedRoles.Contains("Team Contributor"))
    {
        Console.WriteLine(
            "The user must have the End-user or Team Contributor role.");

        Console.WriteLine(
            "User role assignment does not match. Provisioning stopped.");

        return;
    }

    Console.WriteLine();
    Console.WriteLine("TEST USER PASSWORD SETUP");
    Console.WriteLine($"User ID: {user.UserId}");
    Console.WriteLine($"Name: {user.FullName}");
    Console.WriteLine($"Email: {user.Email}");
    Console.WriteLine($"Roles: {string.Join(", ", assignedRoles)}");
    Console.WriteLine();

    var password = ReadPassword("Enter new password: ");

    if (password.Length < 12)
    {
        Console.WriteLine(
            "Password must contain at least 12 characters.");

        return;
    }

    var confirmation = ReadPassword("Confirm new password: ");

    if (password != confirmation)
    {
        Console.WriteLine("Passwords do not match.");
        return;
    }

    user.PasswordHash =
        passwordHasher.HashPassword(user, password);

    await db.SaveChangesAsync();

    Console.WriteLine();
    Console.WriteLine(
        "Test user password successfully configured.");

    return;
}

// =========================================================
// JWT CONFIGURATION
// =========================================================

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException(
        "JWT signing key is not configured.");

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException(
        "JWT issuer is not configured.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException(
        "JWT audience is not configured.");

var keyBytes = Convert.FromBase64String(jwtKey);

if (keyBytes.Length < 32)
{
    throw new InvalidOperationException(
        "JWT signing key must contain at least 32 bytes.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,

                IssuerSigningKey =
                    new SymmetricSecurityKey(keyBytes),

                ValidateIssuer = true,
                ValidIssuer = jwtIssuer,

                ValidateAudience = true,
                ValidAudience = jwtAudience,

                ValidateLifetime = true,

                ClockSkew = TimeSpan.FromSeconds(30),

                NameClaimType = ClaimTypes.Name,
                RoleClaimType = ClaimTypes.Role
            };
    });

// =========================================================
// AUTHORIZATION
// =========================================================

builder.Services.AddAuthorization(options =>
{
    // All endpoints require authentication by default.
    // Endpoints such as login must explicitly use [AllowAnonymous].
    options.FallbackPolicy =
        new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();
});

// =========================================================
// BUILD APPLICATION
// =========================================================

var app = builder.Build();

// =========================================================
// DEVELOPMENT TOOLS
// =========================================================

if (app.Environment.IsDevelopment())
{
    await using (var scope = app.Services.CreateAsyncScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var pendingMigrations = (await db.Database.GetPendingMigrationsAsync()).ToList();
        if (pendingMigrations.Count > 0)
        {
            Console.WriteLine($"[DB] Applying {pendingMigrations.Count} pending migration(s): {string.Join(", ", pendingMigrations)}");
            await db.Database.MigrateAsync();
            Console.WriteLine("[DB] Pending migrations applied successfully.");
        }
    }

    app.UseSwagger();
    app.UseSwaggerUI();

    // Database connection test
    app.MapGet("/api/health/database", async (
        ApplicationDbContext db) =>
    {
        try
        {
            var connected =
                await db.Database.CanConnectAsync();

            return connected
                ? Results.Ok(new
                {
                    status = "Connected",
                    database = "PROCUREMENT"
                })
                : Results.Problem(
                    title: "Database connection failed");
        }
        catch (Exception)
        {
            return Results.Problem(
                title: "Database connection failed",
                detail: "Check SQL Server, connection settings, and Windows permissions.");
        }
    })
    .WithTags("Database")
    .WithName("TestDatabaseConnection");
}

// =========================================================
// MIDDLEWARE
// =========================================================

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();

static string ReadPassword(string prompt)
{
    Console.Write(prompt);

    var password = new System.Text.StringBuilder();

    while (true)
    {
        var key = Console.ReadKey(intercept: true);

        if (key.Key == ConsoleKey.Enter)
        {
            Console.WriteLine();
            break;
        }

        if (key.Key == ConsoleKey.Backspace)
        {
            if (password.Length > 0)
            {
                password.Length--;
                Console.Write("\b \b");
            }

            continue;
        }

        if (!char.IsControl(key.KeyChar))
        {
            password.Append(key.KeyChar);
            Console.Write("*");
        }
    }

    return password.ToString();
}

static async Task SeedCaoTestAccountsAsync(
    ApplicationDbContext db,
    IPasswordHasher<User> passwordHasher,
    string password)
{
    var executionStrategy = db.Database.CreateExecutionStrategy();
    await executionStrategy.ExecuteAsync(
        () => SeedCaoTestAccountsTransactionAsync(db, passwordHasher, password));
}

static async Task SeedCaoTestAccountsTransactionAsync(
    ApplicationDbContext db,
    IPasswordHasher<User> passwordHasher,
    string password)
{
    const string departmentCode = "CAO";
    const string departmentName = "Office of the Chief Administrative Officer";

    var units = new (string Code, string Name, string Slug)[]
    {
        ("CAO-PROC", "Procurement Section", "procurement-section"),
        ("CAO-MMS", "Materials Management Section", "materials-management-section"),
        ("CAO-GRDPO", "General Records and Data Protection Office", "general-records-data-protection-office"),
        ("CAO-PACD", "Public Assistance & Complaints Desk", "public-assistance-complaints-desk"),
        ("CAO-HRMS", "Human Resource Management Section", "human-resource-management-section"),
        ("CAO-IMIS", "Integrated Management Information System Section / ICT", "integrated-management-information-system-ict"),
        ("CAO-ICO", "Internal Control Office", "internal-control-office"),
        ("CAO-EFMS", "Engineering and Facilities Management Section", "engineering-facilities-management-section"),
        ("CAO-HLL", "Housekeeping, Linen, and Laundry Unit", "housekeeping-linen-laundry-unit"),
    };

    await using var transaction = await db.Database.BeginTransactionAsync();

    var department = await db.Departments
        .SingleOrDefaultAsync(item => item.DepartmentCode == departmentCode);
    if (department is null)
    {
        if (await db.Departments.AnyAsync(item => item.DepartmentName == departmentName))
        {
            throw new InvalidOperationException(
                "The CAO department name already exists under a different department code.");
        }

        department = new Department
        {
            DepartmentCode = departmentCode,
            DepartmentName = departmentName,
            IsActive = true,
        };
        db.Departments.Add(department);
        await db.SaveChangesAsync();
    }
    else if (department.DepartmentName != departmentName)
    {
        throw new InvalidOperationException(
            $"Department code {departmentCode} is already assigned to another department.");
    }

    department.IsActive = true;

    var endUserRole = await db.Roles
        .SingleOrDefaultAsync(role => role.RoleName == "End-user")
        ?? throw new InvalidOperationException("The End-user role is not configured.");
    var unitHeadRole = await db.Roles
        .SingleOrDefaultAsync(role => role.RoleName == "Unit Head")
        ?? throw new InvalidOperationException("The Unit Head role is not configured.");

    for (var index = 0; index < units.Length; index++)
    {
        var unit = units[index];
        var section = await db.DepartmentSections
            .SingleOrDefaultAsync(item =>
                item.DepartmentId == department.DepartmentId &&
                item.SectionCode == unit.Code);

        if (section is null)
        {
            if (await db.DepartmentSections.AnyAsync(item =>
                    item.DepartmentId == department.DepartmentId &&
                    item.SectionName == unit.Name))
            {
                throw new InvalidOperationException(
                    $"Sub-unit '{unit.Name}' already exists under another section code.");
            }

            section = new DepartmentSection
            {
                DepartmentId = department.DepartmentId,
                SectionCode = unit.Code,
                SectionName = unit.Name,
                IsActive = true,
            };
            db.DepartmentSections.Add(section);
            await db.SaveChangesAsync();
        }
        else if (section.SectionName != unit.Name)
        {
            throw new InvalidOperationException(
                $"Section code {unit.Code} is already assigned to another sub-unit.");
        }

        section.IsActive = true;

        await SeedCaoTestAccountAsync(
            db,
            passwordHasher,
            password,
            department.DepartmentId,
            section.SectionId,
            $"TEST-CAO-{index + 1:00}",
            $"Test End-User - {unit.Name}",
            "End-user test account",
            $"test.{unit.Slug}@drmc.local",
            endUserRole.RoleId);

        await SeedCaoTestAccountAsync(
            db,
            passwordHasher,
            password,
            department.DepartmentId,
            section.SectionId,
            $"TEST-CAO-UH-{index + 1:00}",
            $"Test Unit Head - {unit.Name}",
            "Unit Head test account",
            $"test.unit-head.{unit.Slug}@drmc.local",
            unitHeadRole.RoleId);
    }

    await transaction.CommitAsync();
    Console.WriteLine("CAO sub-unit test accounts are ready.");
}

static async Task SeedCaoTestAccountAsync(
    ApplicationDbContext db,
    IPasswordHasher<User> passwordHasher,
    string password,
    int departmentId,
    int sectionId,
    string employeeNumber,
    string fullName,
    string position,
    string email,
    int roleId)
{
    var matchingUsers = await db.Users
        .Include(user => user.UserRoles)
        .Where(user =>
            user.EmployeeNumber == employeeNumber ||
            user.Email == email)
        .ToListAsync();

    if (matchingUsers.Count > 1)
    {
        throw new InvalidOperationException(
            $"Employee number or email for {email} is assigned to multiple users.");
    }

    var user = matchingUsers.SingleOrDefault();
    var isNewUser = user is null;
    if (user is null)
    {
        user = new User
        {
            DepartmentId = departmentId,
            SectionId = sectionId,
            EmployeeNumber = employeeNumber,
            FullName = fullName,
            Position = position,
            Email = email,
            IsActive = true,
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
    }
    else if (user.EmployeeNumber != employeeNumber ||
             user.Email != email ||
             user.DepartmentId != departmentId ||
             user.SectionId != sectionId)
    {
        throw new InvalidOperationException(
            $"Existing account {email} does not match the expected test account assignment.");
    }

    if (!user.IsActive)
    {
        throw new InvalidOperationException(
            $"Existing test account {email} is inactive.");
    }

    if (string.IsNullOrWhiteSpace(user.PasswordHash))
    {
        user.PasswordHash = passwordHasher.HashPassword(user, password);
    }

    if (!user.UserRoles.Any(userRole => userRole.RoleId == roleId))
    {
        db.UserRoles.Add(new UserRole
        {
            UserId = user.UserId,
            RoleId = roleId,
        });
    }

    await db.SaveChangesAsync();
    Console.WriteLine(
        $"{(isNewUser ? "Created" : "Verified")} {email} ({employeeNumber})");
}

static async Task SeedAPPApprovalTestAccountsAsync(
    ApplicationDbContext db,
    IPasswordHasher<User> passwordHasher,
    string password)
{
    var executionStrategy = db.Database.CreateExecutionStrategy();
    await executionStrategy.ExecuteAsync(
        () => SeedAPPApprovalTestAccountsTransactionAsync(
            db,
            passwordHasher,
            password));
}

static async Task SeedAPPApprovalTestAccountsTransactionAsync(
    ApplicationDbContext db,
    IPasswordHasher<User> passwordHasher,
    string password)
{
    var accounts = new (string EmployeeNumber, string FullName, string Position, string Email, string RoleName)[]
    {
        (
            "TEST-APP-BAC-SEC-01",
            "Test BAC Secretariat",
            "BAC Secretariat test account",
            "test.bac-secretariat@drmc.local",
            "Bids and Awards Committee Secretariat"),
        (
            "TEST-APP-CAO-01",
            "Test Chief Administrative Officer",
            "Chief Administrative Officer",
            "test.cao@drmc.local",
            "Chief Administrative Officer"),
        (
            "TEST-APP-BAC-CHAIR-01",
            "Test BAC Chairperson",
            "Bids and Awards Committee Chairperson",
            "test.bac-chairperson@drmc.local",
            "Bids and Awards Committee Chairperson"),
        (
            "TEST-APP-MCC-01",
            "Test Medical Center Chief",
            "Medical Center Chief test account",
            "test.medical-center-chief@drmc.local",
            "Medical Center Chief"),
    };

    await using var transaction = await db.Database.BeginTransactionAsync();

    foreach (var account in accounts)
    {
        var role = await db.Roles
            .SingleOrDefaultAsync(item => item.RoleName == account.RoleName)
            ?? throw new InvalidOperationException(
                $"The {account.RoleName} role is not configured. Apply pending migrations first.");

        await SeedAPPApprovalTestAccountAsync(
            db,
            passwordHasher,
            password,
            account.EmployeeNumber,
            account.FullName,
            account.Position,
            account.Email,
            role.RoleId);
    }

    await transaction.CommitAsync();
    Console.WriteLine("APP approval test accounts are ready.");
}

static async Task SeedAPPApprovalTestAccountAsync(
    ApplicationDbContext db,
    IPasswordHasher<User> passwordHasher,
    string password,
    string employeeNumber,
    string fullName,
    string position,
    string email,
    int roleId)
{
    var matchingUsers = await db.Users
        .Include(user => user.UserRoles)
        .Where(user =>
            user.EmployeeNumber == employeeNumber ||
            user.Email == email)
        .ToListAsync();

    if (matchingUsers.Count > 1)
    {
        throw new InvalidOperationException(
            $"Employee number or email for {email} is assigned to multiple users.");
    }

    var user = matchingUsers.SingleOrDefault();
    var isNewUser = user is null;
    if (user is null)
    {
        user = new User
        {
            EmployeeNumber = employeeNumber,
            FullName = fullName,
            Position = position,
            Email = email,
            IsActive = true,
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
    }
    else if (user.EmployeeNumber != employeeNumber ||
             user.Email != email)
    {
        throw new InvalidOperationException(
            $"Existing account {email} does not match the expected test account.");
    }

    if (!user.IsActive)
    {
        throw new InvalidOperationException(
            $"Existing test account {email} is inactive.");
    }

    if (string.IsNullOrWhiteSpace(user.PasswordHash))
    {
        user.PasswordHash = passwordHasher.HashPassword(user, password);
    }

    if (!user.UserRoles.Any(userRole => userRole.RoleId == roleId))
    {
        db.UserRoles.Add(new UserRole
        {
            UserId = user.UserId,
            RoleId = roleId,
        });
    }

    await db.SaveChangesAsync();
    Console.WriteLine(
        $"{(isNewUser ? "Created" : "Verified")} {email} ({employeeNumber})");
}

static async Task SeedPbdcTestAccountAsync(
    ApplicationDbContext db,
    IPasswordHasher<User> passwordHasher,
    string password)
{
    var executionStrategy = db.Database.CreateExecutionStrategy();
    await executionStrategy.ExecuteAsync(async () =>
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var role = await db.Roles
            .SingleOrDefaultAsync(item => item.RoleName == "PBDC")
            ?? throw new InvalidOperationException(
                "The PBDC role is not configured. Apply pending migrations first.");

        await SeedAPPApprovalTestAccountAsync(
            db,
            passwordHasher,
            password,
            "TEST-PBDC-01",
            "Test PBDC Officer",
            "PBDC test account",
            "test.pbdc@drmc.local",
            role.RoleId);

        await transaction.CommitAsync();
    });

    Console.WriteLine("PBDC test account is ready.");
}

static async Task ResetDevelopmentTestUserPasswordsAsync(
    ApplicationDbContext db,
    IPasswordHasher<User> passwordHasher,
    string password)
{
    var executionStrategy = db.Database.CreateExecutionStrategy();
    await executionStrategy.ExecuteAsync(async () =>
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var users = await db.Users
            .Where(user =>
                user.EmployeeNumber.StartsWith("TEST-") &&
                user.Email.StartsWith("test.") &&
                user.Email.EndsWith("@drmc.local"))
            .ToListAsync();

        if (users.Count == 0)
        {
            throw new InvalidOperationException(
                "No Development test accounts matched the expected account markers.");
        }

        foreach (var user in users)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, password);
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        foreach (var user in users)
        {
            Console.WriteLine($"Updated password for {user.Email}");
        }

        Console.WriteLine(
            $"Updated passwords for {users.Count} Development test accounts.");
    });
}
