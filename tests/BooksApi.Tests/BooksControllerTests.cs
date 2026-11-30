using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BooksApi.Models;
using Microsoft.AspNetCore.Mvc;

namespace BooksApi.Tests;

public class BooksControllerTests : IClassFixture<TestAppFactory>, IAsyncLifetime
{
    private const string MissingId = "5bfd996f7b8e48dc15ff215d";
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TestAppFactory _factory;
    private readonly HttpClient _client;

    public BooksControllerTests(TestAppFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async ValueTask InitializeAsync() => await _factory.Books.RemoveAllAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static Book NewBook(string name = "Design Patterns") => new()
    {
        BookName = name,
        Author = "Ralph Johnson",
        Category = "Computers",
        Price = 54.93m,
    };

    [Fact]
    public async Task GetAll_ReturnsEmptyList_WhenNoBooks()
    {
        var books = await _client.GetFromJsonAsync<List<Book>>("/api/Books", Ct);
        Assert.NotNull(books);
        Assert.Empty(books);
    }

    [Fact]
    public async Task GetAll_ReturnsSeededBooks()
    {
        _factory.Books.Seed("Clean Code");
        _factory.Books.Seed("Refactoring");

        var books = await _client.GetFromJsonAsync<List<Book>>("/api/Books", Ct);

        Assert.NotNull(books);
        Assert.Equal(2, books.Count);
    }

    [Fact]
    public async Task GetAll_ReturnsTotalCountHeader()
    {
        _factory.Books.Seed("A");
        _factory.Books.Seed("B");
        _factory.Books.Seed("C");

        var response = await _client.GetAsync("/api/Books?pageSize=2", Ct);

        response.EnsureSuccessStatusCode();
        Assert.Equal("3", response.Headers.GetValues("X-Total-Count").Single());
    }

    [Fact]
    public async Task GetAll_PaginatesWithoutOverlap()
    {
        for (var i = 0; i < 5; i++)
        {
            _factory.Books.Seed($"Book {i}");
        }

        var page1 = await _client.GetFromJsonAsync<List<Book>>("/api/Books?page=1&pageSize=2", Ct);
        var page2 = await _client.GetFromJsonAsync<List<Book>>("/api/Books?page=2&pageSize=2", Ct);
        var page3 = await _client.GetFromJsonAsync<List<Book>>("/api/Books?page=3&pageSize=2", Ct);

        Assert.Equal(2, page1!.Count);
        Assert.Equal(2, page2!.Count);
        Assert.Single(page3!);
        var ids = page1.Concat(page2).Concat(page3!).Select(b => b.Id).ToList();
        Assert.Equal(5, ids.Distinct().Count());
    }

    [Fact]
    public async Task GetAll_DefaultsToPageSize50()
    {
        for (var i = 0; i < 60; i++)
        {
            _factory.Books.Seed($"Book {i}");
        }

        var books = await _client.GetFromJsonAsync<List<Book>>("/api/Books", Ct);

        Assert.Equal(50, books!.Count);
    }

    [Theory]
    [InlineData("page=0", "page")]
    [InlineData("pageSize=0", "pageSize")]
    [InlineData("pageSize=101", "pageSize")]
    public async Task GetAll_Returns400_ForInvalidPaging(string query, string invalidField)
    {
        var response = await _client.GetAsync($"/api/Books?{query}", Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.Contains(invalidField, problem!.Errors.Keys);
    }

    [Fact]
    public async Task GetAll_SerializesWithPascalCase()
    {
        _factory.Books.Seed();

        var json = await _client.GetStringAsync("/api/Books", Ct);
        using var doc = JsonDocument.Parse(json);
        var first = doc.RootElement[0];

        Assert.True(first.TryGetProperty("BookName", out _));
        Assert.True(first.TryGetProperty("Author", out _));
        Assert.False(first.TryGetProperty("bookName", out _));
    }

    [Fact]
    public async Task GetById_ReturnsBook_WhenExists()
    {
        var seeded = _factory.Books.Seed();

        var book = await _client.GetFromJsonAsync<Book>($"/api/Books/{seeded.Id}", Ct);

        Assert.NotNull(book);
        Assert.Equal(seeded.Id, book.Id);
        Assert.Equal(seeded.BookName, book.BookName);
    }

    [Fact]
    public async Task GetById_Returns404_WhenMissing()
    {
        var response = await _client.GetAsync($"/api/Books/{MissingId}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetById_Returns404_WhenIdHasWrongLength()
    {
        // Route constraint {id:length(24)} does not match, so no endpoint is selected.
        var response = await _client.GetAsync("/api/Books/123", Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_Returns201_WithLocationAndGeneratedId()
    {
        var response = await _client.PostAsJsonAsync("/api/Books", NewBook(), Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<Book>(Ct);
        Assert.NotNull(created);
        Assert.False(string.IsNullOrEmpty(created.Id));
        Assert.Equal(24, created.Id!.Length);
        Assert.EndsWith($"/api/Books/{created.Id}", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Create_IgnoresClientSuppliedId()
    {
        var book = NewBook();
        book.Id = MissingId;

        var response = await _client.PostAsJsonAsync("/api/Books", book, Ct);
        var created = await response.Content.ReadFromJsonAsync<Book>(Ct);

        Assert.NotEqual(MissingId, created!.Id);
    }

    [Theory]
    [MemberData(nameof(InvalidBooks))]
    public async Task Create_Returns400_WhenBookIsInvalid(Book book, string invalidField)
    {
        var response = await _client.PostAsJsonAsync("/api/Books", book, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.NotNull(problem);
        Assert.Contains(invalidField, problem.Errors.Keys);
    }

    public static TheoryData<Book, string> InvalidBooks() => new()
    {
        { new Book { BookName = "", Author = "A", Category = "C", Price = 1 }, nameof(Book.BookName) },
        { new Book { BookName = new string('x', 201), Author = "A", Category = "C", Price = 1 }, nameof(Book.BookName) },
        { new Book { BookName = "B", Author = "", Category = "C", Price = 1 }, nameof(Book.Author) },
        { new Book { BookName = "B", Author = "A", Category = "", Price = 1 }, nameof(Book.Category) },
        { new Book { BookName = "B", Author = "A", Category = "C", Price = -1 }, nameof(Book.Price) },
        { new Book { BookName = "B", Author = "A", Category = "C", Price = 1_000_001 }, nameof(Book.Price) },
    };

    [Fact]
    public async Task Update_Returns204_AndPersistsChanges()
    {
        var seeded = _factory.Books.Seed();
        var changed = NewBook("Clean Architecture");

        var response = await _client.PutAsJsonAsync($"/api/Books/{seeded.Id}", changed, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var stored = await _factory.Books.GetAsync(seeded.Id!, Ct);
        Assert.Equal("Clean Architecture", stored!.BookName);
        Assert.Equal(seeded.Id, stored.Id);
    }

    [Fact]
    public async Task Update_Returns404_WhenMissing()
    {
        var response = await _client.PutAsJsonAsync($"/api/Books/{MissingId}", NewBook(), Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_Returns400_WhenBookIsInvalid()
    {
        var seeded = _factory.Books.Seed();
        var invalid = NewBook();
        invalid.BookName = "";

        var response = await _client.PutAsJsonAsync($"/api/Books/{seeded.Id}", invalid, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Delete_Returns204_AndRemovesBook()
    {
        var seeded = _factory.Books.Seed();

        var response = await _client.DeleteAsync($"/api/Books/{seeded.Id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null(await _factory.Books.GetAsync(seeded.Id!, Ct));
    }

    [Fact]
    public async Task Delete_Returns404_WhenMissing()
    {
        var response = await _client.DeleteAsync($"/api/Books/{MissingId}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteAll_Returns204_AndRemovesEverything()
    {
        _factory.Books.Seed("A");
        _factory.Books.Seed("B");

        var response = await _client.DeleteAsync("/api/Books", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await _factory.Books.GetAllAsync());
    }
}
