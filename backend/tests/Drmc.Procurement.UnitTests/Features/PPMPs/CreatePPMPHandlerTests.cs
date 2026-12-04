using Drmc.Procurement.Application.Features.PPMPs.Commands;
using Drmc.Procurement.Application.Features.PPMPs.DTO;
using Drmc.Procurement.Application.Features.PPMPs.Interfaces;
using Drmc.Procurement.Domain.Entities.Identity;
using Drmc.Procurement.Domain.Entities.Organization;
using Drmc.Procurement.Domain.Entities.Planning;
using Drmc.Procurement.Domain.Entities.Procurement;

namespace Drmc.Procurement.UnitTests.Features.PPMPs;

public sealed class CreatePPMPHandlerTests
{
    [Fact]
    public async Task Handle_ValidCatalogueItem_PersistsAggregateAndReturnsDetails()
    {
        var references = new FakeReferenceRepository
        {
            CatalogueItems = new Dictionary<int, Item>
            {
                [7] = new()
                {
                    ItemId = 7,
                    CategoryId = 3,
                    ItemCode = "CAT-7",
                    ItemName = "Monitor",
                    ItemType = "Equipment",
                    Unit = "piece",
                    Specifications = "24 inch"
                }
            }
        };
        var writer = new FakePPMPRepository();
        var reader = new FakeReadRepository
        {
            Details = new PPMPDetailDto { PPMPId = 42, Status = "Draft" }
        };
        var handler = new CreatePPMPHandler(writer, references, reader);
        using var cancellationSource = new CancellationTokenSource();

        var result = await handler.Handle(
            new CreatePPMPCommand(CreateRequest(), CreatedBy: 99, DepartmentId: 10),
            cancellationSource.Token);

        var saved = Assert.IsType<PPMP>(writer.SavedPPMP);
        var item = Assert.Single(saved.Items);
        var allocation = Assert.Single(item.SectionAllocations);

        Assert.Equal(42, result.PPMPId);
        Assert.Matches(@"^PPMP-2028-[0-9A-F]{8}$", saved.PPMPReference);
        Assert.Equal(10, saved.DepartmentId);
        Assert.Equal(2028, saved.PlanningYearId);
        Assert.Equal(PPMPTypes.Initial, saved.PPMPType);
        Assert.Equal(99, saved.CreatedBy);
        Assert.Equal("Draft", saved.Status);
        Assert.Equal(25, item.EstimatedBudget);
        Assert.Equal(25, saved.EstimatedBudget);
        Assert.Equal("CAT-7", item.ItemCode);
        Assert.Equal("Monitor", item.ItemDescription);
        Assert.Equal("Equipment", item.ItemType);
        Assert.Equal("piece", item.Unit);
        Assert.Equal("24 inch", item.Specifications);
        Assert.Equal("For clinical workstations", item.GeneralDescriptionAndObjective);
        Assert.Equal("Goods", item.ProjectType);
        Assert.Equal("Public Bidding", item.RecommendedModeOfProcurement);
        Assert.Equal("2026-10", item.StartOfProcurementActivity);
        Assert.Equal("2027-01", item.EndOfProcurementActivity);
        Assert.Equal("April 2027", item.ExpectedDeliveryImplementationPeriod);
        Assert.Equal("GAA", item.SourceOfFunds);
        Assert.Equal("Purchase Request, Market Scoping", item.AttachedSupportingDocuments);
        Assert.Equal(2, allocation.Quantity);
        Assert.Equal(20, allocation.SectionId);
        Assert.Equal(cancellationSource.Token, writer.CancellationToken);
        Assert.Equal(cancellationSource.Token, reader.CancellationToken);
        Assert.Equal(42, reader.RequestedId);
        Assert.Equal(10, reader.RequestedDepartmentId);
    }

    [Fact]
    public async Task Handle_InitialPPMPAlreadyExists_RejectsWithoutSaving()
    {
        var references = new FakeReferenceRepository { HasInitialPPMP = true };
        var writer = new FakePPMPRepository();
        var handler = new CreatePPMPHandler(writer, references, new FakeReadRepository());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new CreatePPMPCommand(CreateRequest(), CreatedBy: 99, DepartmentId: 10)));

        Assert.Contains("initial PPMP already exists", exception.Message);
        Assert.Null(writer.SavedPPMP);
    }

    [Fact]
    public async Task Handle_SupplementalPPMPWithInitial_UsesSupplementalType()
    {
        var request = CreateRequest();
        request.PPMPType = PPMPTypes.Supplemental;
        var writer = new FakePPMPRepository();
        var handler = new CreatePPMPHandler(
            writer,
            new FakeReferenceRepository { HasInitialPPMP = true },
            new FakeReadRepository
            {
                Details = new PPMPDetailDto { PPMPId = 42, Status = "Draft" }
            });

        await handler.Handle(
            new CreatePPMPCommand(request, CreatedBy: 99, DepartmentId: 10));

        Assert.Equal(PPMPTypes.Supplemental, writer.SavedPPMP?.PPMPType);
    }

    [Fact]
    public async Task Handle_SupplementalWithoutInitial_RejectsWithoutSaving()
    {
        var request = CreateRequest();
        request.PPMPType = PPMPTypes.Supplemental;
        var writer = new FakePPMPRepository();
        var handler = new CreatePPMPHandler(
            writer,
            new FakeReferenceRepository(),
            new FakeReadRepository());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new CreatePPMPCommand(request, CreatedBy: 99, DepartmentId: 10)));

        Assert.Contains("Initial PPMP must be created", exception.Message);
        Assert.Null(writer.SavedPPMP);
    }

    [Fact]
    public async Task Handle_DepartmentScopeMismatch_RejectsBeforeLoadingReferences()
    {
        var references = new FakeReferenceRepository();
        var writer = new FakePPMPRepository();
        var handler = new CreatePPMPHandler(writer, references, new FakeReadRepository());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new CreatePPMPCommand(CreateRequest(), CreatedBy: 99, DepartmentId: 11)));

        Assert.Equal("You can only create a PPMP for your own unit.", exception.Message);
        Assert.Equal(0, references.LookupCount);
        Assert.Null(writer.SavedPPMP);
    }

    [Fact]
    public async Task Handle_CategoryNotAssignedToPlanningYear_RejectsWithoutSaving()
    {
        var references = new FakeReferenceRepository { ActiveCategoryIds = Array.Empty<int>() };
        var writer = new FakePPMPRepository();
        var handler = new CreatePPMPHandler(writer, references, new FakeReadRepository());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new CreatePPMPCommand(CreateRequest(), CreatedBy: 99, DepartmentId: 10)));

        Assert.Equal(
            "Category ID 3 is inactive or not assigned to the selected planning year.",
            exception.Message);
        Assert.Null(writer.SavedPPMP);
    }

    [Fact]
    public async Task Handle_AllocationDoesNotMatchItemQuantity_RejectsWithoutSaving()
    {
        var request = CreateRequest();
        request.Items[0].SectionAllocations[0].Quantity = 1;
        var writer = new FakePPMPRepository();
        var handler = new CreatePPMPHandler(writer, new FakeReferenceRepository(), new FakeReadRepository());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new CreatePPMPCommand(request, CreatedBy: 99, DepartmentId: 10)));

        Assert.Equal(
            "Section allocation quantities for 'Monitor' must equal its total quantity.",
            exception.Message);
        Assert.Null(writer.SavedPPMP);
    }

    [Fact]
    public async Task Handle_SectionScopedUserCannotAllocateAnotherSubUnit()
    {
        var writer = new FakePPMPRepository();
        var handler = new CreatePPMPHandler(
            writer,
            new FakeReferenceRepository(),
            new FakeReadRepository());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(
                new CreatePPMPCommand(
                    CreateRequest(),
                    CreatedBy: 99,
                    DepartmentId: 10,
                    SectionId: 21)));

        Assert.Equal("Items must be allocated only to your assigned sub-unit.", exception.Message);
        Assert.Null(writer.SavedPPMP);
    }

    [Fact]
    public async Task Handle_SectionScopedUserMustAssignItemsToATeam()
    {
        var writer = new FakePPMPRepository();
        var handler = new CreatePPMPHandler(
            writer,
            new FakeReferenceRepository(),
            new FakeReadRepository());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(
                new CreatePPMPCommand(
                    CreateRequest(),
                    CreatedBy: 99,
                    DepartmentId: 10,
                    SectionId: 20)));

        Assert.Equal("Each item must be assigned to at least one of your unit's teams.", exception.Message);
        Assert.Null(writer.SavedPPMP);
    }

    [Fact]
    public async Task Handle_SectionScopedUserCanSelectAnyTeamInTheirUnit()
    {
        var request = CreateRequest();
        request.Items[0].TeamId = 1002;
        var writer = new FakePPMPRepository();
        var handler = new CreatePPMPHandler(
            writer,
            new FakeReferenceRepository { ActiveTeamIds = [1002] },
            new FakeReadRepository
            {
                Details = new PPMPDetailDto { PPMPId = 42, Status = "Draft" }
            });

        await handler.Handle(
            new CreatePPMPCommand(
                request,
                CreatedBy: 99,
                DepartmentId: 10,
                SectionId: 20));

        Assert.Equal(1002, Assert.Single(writer.SavedPPMP!.Items).TeamId);
    }

    [Fact]
    public async Task Handle_SectionScopedUserCanAllocateOneItemAcrossMultipleTeams()
    {
        var request = CreateRequest();
        request.Items[0].TeamId = 1002;
        request.Items[0].TeamAllocations =
        [
            new PPMPItemTeamAllocationRequest { TeamId = 1002, Quantity = 1 },
            new PPMPItemTeamAllocationRequest { TeamId = 1003, Quantity = 1 }
        ];
        var writer = new FakePPMPRepository();
        var handler = new CreatePPMPHandler(
            writer,
            new FakeReferenceRepository { ActiveTeamIds = [1002, 1003] },
            new FakeReadRepository
            {
                Details = new PPMPDetailDto { PPMPId = 42, Status = "Draft" }
            });

        await handler.Handle(
            new CreatePPMPCommand(
                request,
                CreatedBy: 99,
                DepartmentId: 10,
                SectionId: 20));

        var item = Assert.Single(writer.SavedPPMP!.Items);
        Assert.Equal(1002, item.TeamId);
        Assert.Collection(
            item.TeamAllocations.OrderBy(allocation => allocation.TeamId),
            allocation =>
            {
                Assert.Equal(1002, allocation.TeamId);
                Assert.Equal(1, allocation.Quantity);
            },
            allocation =>
            {
                Assert.Equal(1003, allocation.TeamId);
                Assert.Equal(1, allocation.Quantity);
            });
    }

    private static CreatePPMPRequest CreateRequest() =>
        new()
        {
            DepartmentId = 10,
            PlanningYearId = 2028,
            Items =
            [
                new CreatePPMPItemRequest
                {
                    ItemId = 7,
                    CategoryId = 3,
                    ItemDescription = "Request description is replaced by the catalogue value",
                    Unit = "request unit",
                    GeneralDescriptionAndObjective = " For clinical workstations ",
                    ProjectType = " Goods ",
                    RecommendedModeOfProcurement = " Public Bidding ",
                    StartOfProcurementActivity = " 2026-10 ",
                    EndOfProcurementActivity = " 2027-01 ",
                    ExpectedDeliveryImplementationPeriod = " April 2027 ",
                    SourceOfFunds = " GAA ",
                    AttachedSupportingDocuments = " Purchase Request, Market Scoping ",
                    Quantity = 2,
                    UnitPrice = 12.5m,
                    SectionAllocations =
                    [
                        new CreatePPMPSectionAllocationRequest
                        {
                            SectionId = 20,
                            Quantity = 2
                        }
                    ]
                }
            ]
        };

    private sealed class FakePPMPRepository : IPPMPRepository
    {
        public PPMP? SavedPPMP { get; private set; }
        public CancellationToken CancellationToken { get; private set; }

        public Task<PPMP?> GetForSubmissionAsync(
            int ppmpId,
            int userId,
            int departmentId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<PPMP?>(null);

        public Task<PPMP?> GetForApprovalAsync(
            int ppmpId,
            int departmentId,
            int? sectionId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<PPMP?>(null);

        public Task<PPMP?> GetForReviewAsync(
            int ppmpId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<PPMP?>(null);

        public Task<PPMP?> GetForUpdateAsync(
            int ppmpId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<PPMP?>(null);

        public void AddApproval(PPMPApproval approval)
        {
        }

        public Task SaveUpdateAsync(
            PPMP ppmp,
            IReadOnlyCollection<PPMPSectionAllocation> removedAllocations,
            IReadOnlyCollection<PPMPItem> removedItems,
            Drmc.Procurement.Domain.Entities.Audit.PPMPChangeHistory history,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task SaveNewAsync(PPMP ppmp, CancellationToken cancellationToken = default)
        {
            SavedPPMP = ppmp;
            SavedPPMP.PPMPId = 42;
            CancellationToken = cancellationToken;
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class FakeReadRepository : IPPMPReadRepository
    {
        public PPMPDetailDto? Details { get; init; }
        public int RequestedId { get; private set; }
        public int? RequestedDepartmentId { get; private set; }
        public CancellationToken CancellationToken { get; private set; }

        public Task<PagedResult<PPMPDto>> GetPagedAsync(int? departmentId, int page, int pageSize, string[]? statuses, int? planningYear, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResult<PPMPDto>());
        public Task<PPPMSummaryDto> GetSummaryAsync(int? departmentId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PPPMSummaryDto());
        public Task<List<PPMPChangeHistoryDto>> GetChangeHistoryAsync(int id, int? departmentId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<PPMPChangeHistoryDto>());

        public Task<PPMPDetailDto?> GetByIdAsync(
            int id,
            int? departmentId,
            CancellationToken cancellationToken = default)
        {
            RequestedId = id;
            RequestedDepartmentId = departmentId;
            CancellationToken = cancellationToken;
            return Task.FromResult(Details);
        }

        public Task<PPMPDetailDto?> GetByIdForSectionAsync(
            int id,
            int? departmentId,
            int? sectionId,
            CancellationToken cancellationToken = default)
        {
            RequestedId = id;
            RequestedDepartmentId = departmentId;
            CancellationToken = cancellationToken;
            return Task.FromResult(Details);
        }
    }

    private sealed class FakeReferenceRepository : IPPMPReferenceRepository
    {
        public Department? Department { get; init; } = new() { DepartmentId = 10, IsActive = true };
        public PlanningYear? PlanningYear { get; init; } = new() { PlanningYearId = 2028, Year = 2028, Status = "Open" };
        public User? Creator { get; init; } = new() { UserId = 99, DepartmentId = 10, IsActive = true };
        public bool HasInitialPPMP { get; init; }
        public IReadOnlyCollection<int> ActiveCategoryIds { get; init; } = [3];
        public IReadOnlyDictionary<int, Item> CatalogueItems { get; init; } =
            new Dictionary<int, Item>
            {
                [7] = new()
                {
                    ItemId = 7,
                    CategoryId = 3,
                    ItemCode = "CAT-7",
                    ItemName = "Monitor",
                    ItemType = "Equipment",
                    Unit = "piece",
                    Specifications = "24 inch"
                }
            };
        public IReadOnlyCollection<int> ActiveSectionIds { get; init; } = [20];
        public IReadOnlyCollection<int> ActiveTeamIds { get; init; } = [];
        public int LookupCount { get; private set; }

        public Task<Department?> GetActiveDepartmentAsync(
            int departmentId,
            CancellationToken cancellationToken = default)
        {
            LookupCount++;
            return Task.FromResult(Department);
        }

        public Task<PlanningYear?> GetPlanningYearAsync(
            int planningYearId,
            CancellationToken cancellationToken = default)
        {
            LookupCount++;
            return Task.FromResult(PlanningYear);
        }

        public Task<bool> HasInitialPPMPAsync(
            int departmentId,
            int planningYearId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(HasInitialPPMP);

        public Task<User?> GetActiveUserAsync(
            int userId,
            CancellationToken cancellationToken = default)
        {
            LookupCount++;
            return Task.FromResult(Creator);
        }

        public Task<bool> IsActiveProcurementStaffAsync(
            int userId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public Task<bool> HasActiveRoleAsync(
            int userId,
            string roleName,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public Task<IReadOnlyCollection<int>> GetActiveCategoryIdsAsync(
            int planningYearId,
            IReadOnlyCollection<int> categoryIds,
            CancellationToken cancellationToken = default)
        {
            LookupCount++;
            IReadOnlyCollection<int> ids = ActiveCategoryIds.Intersect(categoryIds).ToArray();
            return Task.FromResult(ids);
        }

        public Task<IReadOnlyDictionary<int, Item>> GetActiveItemsByIdsAsync(
            IReadOnlyCollection<int> itemIds,
            CancellationToken cancellationToken = default)
        {
            LookupCount++;
            IReadOnlyDictionary<int, Item> items = CatalogueItems
                .Where(entry => itemIds.Contains(entry.Key))
                .ToDictionary(entry => entry.Key, entry => entry.Value);
            return Task.FromResult(items);
        }

        public Task<IReadOnlyCollection<int>> GetActiveDepartmentSectionIdsAsync(
            int departmentId,
            IReadOnlyCollection<int> sectionIds,
            CancellationToken cancellationToken = default)
        {
            LookupCount++;
            IReadOnlyCollection<int> ids = ActiveSectionIds.Intersect(sectionIds).ToArray();
            return Task.FromResult(ids);
        }

        public Task<IReadOnlyDictionary<int, Drmc.Procurement.Domain.Entities.Organization.DepartmentSection>>
            GetActiveDepartmentSectionsAsync(
                int departmentId,
                IReadOnlyCollection<int> sectionIds,
                CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<int, Drmc.Procurement.Domain.Entities.Organization.DepartmentSection>>(
                new Dictionary<int, Drmc.Procurement.Domain.Entities.Organization.DepartmentSection>());

        public Task<IReadOnlyCollection<int>> GetActiveTeamIdsForUserAsync(
            int userId,
            int departmentId,
            IReadOnlyCollection<int> teamIds,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyCollection<int>>([]);

        public Task<IReadOnlyCollection<int>> GetActiveTeamIdsForSectionAsync(
            int departmentId,
            int sectionId,
            IReadOnlyCollection<int> teamIds,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyCollection<int>>(ActiveTeamIds.Intersect(teamIds).ToArray());
    }
}
