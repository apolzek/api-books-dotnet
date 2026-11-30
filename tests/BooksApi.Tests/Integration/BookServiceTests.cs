using BooksApi.Models;
using BooksApi.Services;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using DotNet.Testcontainers.Builders;
using Testcontainers.MongoDb;

namespace BooksApi.Tests.Integration;

/// <summary>
/// Runs <see cref="BookService"/> against a real MongoDB started by Testcontainers.
/// Requires a running Docker daemon; tests are skipped (not failed) when Docker is unavailable.
/// </summary>
public sealed class MongoFixture : IAsyncLifetime
{
    private MongoDbContainer? _container;

    public IMongoClient? Client { get; private set; }
    public string? UnavailableReason { get; private set; }

    public async ValueTask InitializeAsync()
    {
        try
        {
            _container = new MongoDbBuilder("mongo:7.0").Build();
            await _container.StartAsync();
            Client = new MongoClient(_container.GetConnectionString());
        }
        catch (DockerUnavailableException ex)
        {
            UnavailableReason = $"Docker unavailable, skipping MongoDB integration tests: {ex.Message}";
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}

[Trait("Category", "Integration")]
public class BookServiceTests : IClassFixture<MongoFixture>, IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly MongoFixture _fixture;
    private readonly BookService _service = null!;

    public BookServiceTests(MongoFixture fixture)
    {
        _fixture = fixture;
        if (fixture.Client is null)
        {
            return;
        }

        var settings = Options.Create(new BookstoreDatabaseSettings
        {
            DatabaseName = "BookstoreDbTest",
            BooksCollectionName = "Books",
        });
        _service = new BookService(fixture.Client, settings);
    }

    public async ValueTask InitializeAsync()
    {
        Assert.SkipWhen(_fixture.Client is null, _fixture.UnavailableReason ?? "Docker unavailable");
        await _service.RemoveAllAsync();
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static Book NewBook(string name = "Clean Code") => new()
    {
        BookName = name,
        Author = "Robert C. Martin",
        Category = "Computers",
        Price = 43.15m,
    };

    [Fact]
    public async Task Create_GeneratesObjectId_AndCanBeReadBack()
    {
        var created = await _service.CreateAsync(NewBook(), Ct);

        Assert.True(MongoDB.Bson.ObjectId.TryParse(created.Id, out _));
        var stored = await _service.GetAsync(created.Id!, Ct);
        Assert.NotNull(stored);
        Assert.Equal("Clean Code", stored.BookName);
        Assert.Equal(43.15m, stored.Price);
    }

    [Fact]
    public async Task Get_ReturnsAllBooks()
    {
        await _service.CreateAsync(NewBook("A"), Ct);
        await _service.CreateAsync(NewBook("B"), Ct);

        var books = await _service.GetAsync(0, 100, Ct);

        Assert.Equal(["A", "B"], books.Select(b => b.BookName).Order());
        Assert.Equal(2, await _service.CountAsync(Ct));
    }

    [Fact]
    public async Task Get_PaginatesInStableOrder()
    {
        for (var i = 0; i < 5; i++)
        {
            await _service.CreateAsync(NewBook($"Book {i}"), Ct);
        }

        var first = await _service.GetAsync(0, 2, Ct);
        var second = await _service.GetAsync(2, 2, Ct);
        var last = await _service.GetAsync(4, 2, Ct);

        Assert.Equal(["Book 0", "Book 1"], first.Select(b => b.BookName));
        Assert.Equal(["Book 2", "Book 3"], second.Select(b => b.BookName));
        Assert.Equal(["Book 4"], last.Select(b => b.BookName));
    }

    [Fact]
    public async Task Get_ReturnsNull_WhenMissing()
    {
        Assert.Null(await _service.GetAsync("5bfd996f7b8e48dc15ff215d", Ct));
    }

    [Fact]
    public async Task Update_ReplacesDocument()
    {
        var created = await _service.CreateAsync(NewBook(), Ct);

        var updated = await _service.UpdateAsync(created.Id!, NewBook("Clean Architecture"), Ct);

        Assert.True(updated);
        Assert.Equal("Clean Architecture", (await _service.GetAsync(created.Id!, Ct))!.BookName);
    }

    [Fact]
    public async Task Update_ReturnsFalse_WhenMissing()
    {
        Assert.False(await _service.UpdateAsync("5bfd996f7b8e48dc15ff215d", NewBook(), Ct));
    }

    [Fact]
    public async Task Remove_DeletesSingleDocument()
    {
        var keep = await _service.CreateAsync(NewBook("keep"), Ct);
        var drop = await _service.CreateAsync(NewBook("drop"), Ct);

        Assert.True(await _service.RemoveAsync(drop.Id!, Ct));
        Assert.False(await _service.RemoveAsync(drop.Id!, Ct));

        var remaining = await _service.GetAsync(0, 100, Ct);
        Assert.Single(remaining);
        Assert.Equal(keep.Id, remaining[0].Id);
    }

    [Fact]
    public async Task RemoveAll_EmptiesCollection()
    {
        await _service.CreateAsync(NewBook("A"), Ct);
        await _service.CreateAsync(NewBook("B"), Ct);

        await _service.RemoveAllAsync(Ct);

        Assert.Empty(await _service.GetAsync(0, 100, Ct));
    }

    [Fact]
    public async Task MongoHealthCheck_IsHealthy_AgainstRealServer()
    {
        var check = new BooksApi.Infrastructure.MongoHealthCheck(
            _fixture.Client!, Options.Create(new BookstoreDatabaseSettings { DatabaseName = "BookstoreDbTest" }));
        var context = new Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckContext
        {
            Registration = new(
                "mongodb", check, Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Unhealthy, ["ready"]),
        };

        var result = await check.CheckHealthAsync(context, Ct);

        Assert.Equal(Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Healthy, result.Status);
    }
}
