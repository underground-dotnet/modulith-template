using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using ModulithTemplate.SharedKernel.Domain.Entities;
using ModulithTemplate.SharedKernel.Infrastructure;

using Underground.Outbox.Data;

namespace ModulithTemplate.TemplateTests;

/// <summary>
/// <c>FeatureRepository</c> loads whole aggregates and only stages changes, and a feature context
/// refuses a query that multiplies two child collections without saying how to load them.
/// </summary>
/// <remarks>
/// An aggregate of its own, because the shipped samples have no children: the multiple-collection
/// guard and the include hook only show with two collections, against real Postgres.
/// </remarks>
public class RepositoryTests
{
    [Fact]
    public async Task FindByIdAsync_loads_the_aggregate_with_every_child()
    {
        // Arrange
        await using var solution = StartWithShelves();
        var cancellationToken = TestContext.Current.CancellationToken;
        var id = await AddShelfAsync(solution, "a shelf", cancellationToken);
        using var scope = solution.CreateScope();

        // Act
        var shelf = await CreateRepository(scope).FindByIdAsync(id, cancellationToken);

        // Assert
        Assert.NotNull(shelf);
        Assert.Equal(2, shelf.Books.Count);
        Assert.Single(shelf.Labels);
    }

    [Fact]
    public async Task FindByIdAsync_for_an_unknown_id_returns_null()
    {
        // Arrange
        await using var solution = StartWithShelves();
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scope = solution.CreateScope();

        // Act
        var shelf = await CreateRepository(scope).FindByIdAsync(Guid.CreateVersion7(), cancellationToken);

        // Assert
        Assert.Null(shelf);
    }

    [Fact]
    public async Task FindByIdsAsync_returns_the_aggregates_found_and_leaves_out_unknown_ids()
    {
        // Arrange
        await using var solution = StartWithShelves();
        var cancellationToken = TestContext.Current.CancellationToken;
        var first = await AddShelfAsync(solution, "first", cancellationToken);
        var second = await AddShelfAsync(solution, "second", cancellationToken);
        await AddShelfAsync(solution, "not asked for", cancellationToken);
        using var scope = solution.CreateScope();

        // Act
        var shelves = await CreateRepository(scope).FindByIdsAsync([first, second, Guid.CreateVersion7()], cancellationToken);

        // Assert
        var names = shelves.Select(shelf => shelf.Name).Order(StringComparer.Ordinal);
        Assert.Equal(["first", "second"], names, StringComparer.Ordinal);
        Assert.All(shelves, shelf => Assert.Equal(2, shelf.Books.Count));
    }

    [Fact]
    public async Task Add_and_Remove_write_nothing_until_the_unit_of_work_saves()
    {
        // Arrange
        await using var solution = StartWithShelves();
        var cancellationToken = TestContext.Current.CancellationToken;
        var removed = await AddShelfAsync(solution, "removed", cancellationToken);
        using var scope = solution.CreateScope();
        var repository = CreateRepository(scope);

        // Act
        repository.Add(Shelf.Create("added"));
        repository.Remove((await repository.FindByIdAsync(removed, cancellationToken))!);
        var beforeSave = await ReadShelfNamesAsync(solution, cancellationToken);
        await CreateUnitOfWork(scope).SaveChangesAsync(cancellationToken);
        var afterSave = await ReadShelfNamesAsync(solution, cancellationToken);

        // Assert
        Assert.Equal(["removed"], beforeSave, StringComparer.Ordinal);
        Assert.Equal(["added"], afterSave, StringComparer.Ordinal);
    }

    [Fact]
    public async Task Including_two_collections_without_choosing_split_or_single_query_throws()
    {
        // Arrange
        await using var solution = StartWithShelves();
        var cancellationToken = TestContext.Current.CancellationToken;
        var id = await AddShelfAsync(solution, "a shelf", cancellationToken);
        using var scope = solution.CreateScope();
        var repository = new UnsplitShelfRepository(scope.ServiceProvider.GetRequiredService<ShelvesContext>());

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.FindByIdAsync(id, cancellationToken));
    }

    private static SolutionUnderTest StartWithShelves() =>
        SolutionUnderTest.Start(app => app.Services.AddModuleDbContext<ShelvesContext>(app.Configuration, schema: "shelves"));

    private static ShelfRepository CreateRepository(IServiceScope scope) =>
        new(scope.ServiceProvider.GetRequiredService<ShelvesContext>());

    private static ShelvesUnitOfWork CreateUnitOfWork(IServiceScope scope) =>
        new(scope.ServiceProvider.GetRequiredService<ShelvesContext>());

    /// <summary>What a command does: stage through the repository, save through the unit of work.</summary>
    private static async Task<Guid> AddShelfAsync(SolutionUnderTest solution, string name, CancellationToken cancellationToken)
    {
        using var scope = solution.CreateScope();
        var shelf = Shelf.Create(name);
        CreateRepository(scope).Add(shelf);
        await CreateUnitOfWork(scope).SaveChangesAsync(cancellationToken);
        return shelf.Id;
    }

    private static async Task<List<string>> ReadShelfNamesAsync(SolutionUnderTest solution, CancellationToken cancellationToken)
    {
        using var scope = solution.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ShelvesContext>()
            .Set<Shelf>().AsNoTracking().Select(shelf => shelf.Name).ToListAsync(cancellationToken);
    }

    /// <summary>An aggregate with two child collections.</summary>
    public sealed class Shelf : AggregateRoot<Guid>
    {
        private readonly List<Book> _books = [];
        private readonly List<Label> _labels = [];

        private Shelf()
        {
        }

        public string Name { get; private set; } = "";

        public IReadOnlyList<Book> Books => _books;

        public IReadOnlyList<Label> Labels => _labels;

        /// <summary>Creates a shelf holding two books and one label.</summary>
        public static Shelf Create(string name)
        {
            var shelf = new Shelf { Id = Guid.CreateVersion7(), Name = name };
            shelf._books.AddRange([new Book("one"), new Book("two")]);
            shelf._labels.Add(new Label("fiction"));
            return shelf;
        }
    }

    /// <summary>A child of <see cref="Shelf"/>.</summary>
    /// <param name="title">The book's title.</param>
    public sealed class Book(string title)
    {
        public Guid Id { get; private set; } = Guid.CreateVersion7();

        public string Title { get; private set; } = title;
    }

    /// <summary>A second child collection of <see cref="Shelf"/>.</summary>
    /// <param name="text">The label's text.</param>
    public sealed class Label(string text)
    {
        public Guid Id { get; private set; } = Guid.CreateVersion7();

        public string Text { get; private set; } = text;
    }

    /// <summary>A feature-shaped context, registered through <c>AddModuleDbContext</c>.</summary>
    /// <param name="options">The context options.</param>
    public sealed class ShelvesContext(DbContextOptions<ShelvesContext> options) : DbContext(options), IOutboxDbContext
    {
        public DbSet<OutboxMessage> OutboxMessages { get; set; } = null!;

        /// <inheritdoc />
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.HasDefaultSchema("shelves");
            modelBuilder.Entity<Shelf>(shelf =>
            {
                shelf.HasMany(s => s.Books).WithOne();
                shelf.HasMany(s => s.Labels).WithOne();
            });
            modelBuilder.ApplySharedModel();
        }
    }

    /// <summary>A repository as a feature writes one for an aggregate with children.</summary>
    /// <param name="dbContext">The feature's context.</param>
    private sealed class ShelfRepository(ShelvesContext dbContext) : FeatureRepository<ShelvesContext, Shelf, Guid>(dbContext)
    {
        /// <inheritdoc />
        protected override IQueryable<Shelf> IncludeChildren(IQueryable<Shelf> aggregates) =>
            aggregates.Include(shelf => shelf.Books).Include(shelf => shelf.Labels).AsSplitQuery();
    }

    /// <summary>The same repository, missing its choice of split or single query.</summary>
    /// <param name="dbContext">The feature's context.</param>
    private sealed class UnsplitShelfRepository(ShelvesContext dbContext) : FeatureRepository<ShelvesContext, Shelf, Guid>(dbContext)
    {
        /// <inheritdoc />
        protected override IQueryable<Shelf> IncludeChildren(IQueryable<Shelf> aggregates) =>
            aggregates.Include(shelf => shelf.Books).Include(shelf => shelf.Labels);
    }

    /// <summary>The unit of work a feature declares over its context.</summary>
    /// <param name="dbContext">The feature's context.</param>
    private sealed class ShelvesUnitOfWork(ShelvesContext dbContext) : UnitOfWorkBase<ShelvesContext>(dbContext);
}
